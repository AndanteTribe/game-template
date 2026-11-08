using System.Diagnostics;
using System.Formats.Tar;
using System.IO.Compression;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace GameTemplate.Unity.Initializer;

internal static class UnityProjectInitializer
{
    private const string SolutionName = "GameTemplate.Unity";
    private const string EditorVersion = "UNITY_EDITOR_VERSION_PLACEHOLDER";
    private const string PackageId = "com.unity.template.urp-blank";
    private const string CompanyName = "DefaultCompany";
    private const string ProjectName = SolutionName + ".Unity";

    public static async Task RunAsync()
    {
        var initializerPath = GetInitializerPath();
        var (projectPath, markerPath, fileLock, alreadyCreated) = await PrepareInitializationAsync(initializerPath);
        using var initializationLock = fileLock;
        if (alreadyCreated)
        {
            return;
        }

        using var client = new HttpClient();
        client.Timeout = TimeSpan.FromMinutes(10);
        var (templateVersion, checksum, downloadUri) = await SelectTemplateAsync(client);
        var archivePath = await GetTemplateArchiveAsync(client, templateVersion, checksum, downloadUri);

        var projectCreated = false;
        try
        {
            await CreateProjectAsync(archivePath, projectPath);
            await Task.WhenAll(
                UnityPackageInitializer.InitializeAsync(projectPath),
                ResourcesInitializer.InitializeAsync(projectPath));
            projectCreated = true;
        }
        finally
        {
            await FinishInitializationAsync(initializerPath, projectPath, markerPath, projectCreated);
        }

    }

    private static string GetInitializerPath([CallerFilePath] string sourcePath = "") => Path.GetDirectoryName(sourcePath)!;

    private static async ValueTask<(string ProjectPath, string MarkerPath, FileStream Lock, bool AlreadyCreated)> PrepareInitializationAsync(string initializerPath)
    {
        var (rootPath, lockPath) = GetInitializationPaths(initializerPath);
        // File locks also work across processes on macOS/Linux. Keep the lock file to avoid unlink races.
        var initializationLock = default(FileStream);
        var started = Stopwatch.GetTimestamp();
        while (initializationLock == null)
        {
            try
            {
                initializationLock = new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (Stopwatch.GetElapsedTime(started) < TimeSpan.FromMinutes(15))
            {
                await Task.Delay(250);
            }
        }

        try
        {
            var projectPath = Path.Join(rootPath.Span, "src", ProjectName);
            var markerPath = Path.Combine(initializerPath, "unity-project.created");
            if (File.Exists(markerPath))
            {
                Console.WriteLine("Unity project already created: " + projectPath);
                return (projectPath, markerPath, initializationLock, AlreadyCreated: true);
            }
            if (File.Exists(projectPath))
            {
                throw new IOException("Unity project directory already exists: " + projectPath);
            }
            return (projectPath, markerPath, initializationLock, AlreadyCreated: false);
        }
        catch
        {
            initializationLock.Dispose();
            throw;
        }

        static (ReadOnlyMemory<char> RootPath, string LockPath) GetInitializationPaths(string initializerPath)
        {
            var rootPath = Path.GetDirectoryName(Path.GetDirectoryName(initializerPath.AsSpan()));
            var rootPathMemory = initializerPath.AsMemory(0, rootPath.Length);

            if (OperatingSystem.IsWindows())
            {
                var buffer = (Span<char>)stackalloc char[rootPath.Length];
                var written = rootPath.ToUpperInvariant(buffer);
                var lockKey = buffer[..written];
                return (rootPathMemory, GetLockPath(lockKey));
            }

            return (rootPathMemory, GetLockPath(rootPath));

            static string GetLockPath(ReadOnlySpan<char> lockKey)
            {
                var keyBytes = (Span<byte>)stackalloc byte[Encoding.UTF8.GetByteCount(lockKey)];
                _ = Encoding.UTF8.GetBytes(lockKey, keyBytes);
                var hash = (Span<byte>)stackalloc byte[SHA256.HashSizeInBytes];
                _ = SHA256.HashData(keyBytes, hash);
                const string prefix = "unity-template-";
                const string suffix = ".lock";
                var fileName = (Span<char>)stackalloc char[prefix.Length + SHA256.HashSizeInBytes * 2 + suffix.Length];
                prefix.AsSpan().CopyTo(fileName);
                _ = Convert.TryToHexString(hash, fileName.Slice(prefix.Length, SHA256.HashSizeInBytes * 2), out _);
                suffix.AsSpan().CopyTo(fileName[^suffix.Length..]);
                return Path.Join(Path.GetTempPath().AsSpan(), fileName);
            }
        }
    }

    private static async Task<(string Version, string Checksum, Uri DownloadUri)> SelectTemplateAsync(HttpClient client)
    {
        var versionText = EditorVersion.AsSpan();
        var editorVersion = Version.Parse(versionText[..versionText.IndexOfAny("abfp")]);
        Console.WriteLine("Finding the latest Universal 3D template for Unity " + editorVersion + "...");

        var registryResponse = await client.GetFromJsonAsync<TemplateRegistryResponse>(
            $"https://packages.unity.com/{PackageId}", InitializerJsonContext.Default.Options)
                     ?? throw new InvalidDataException("Unity template registry returned a null response.");

        var (selectedVersion, selectedTemplate) = FindLatestTemplate(registryResponse.Versions, editorVersion);
        var distribution = selectedTemplate.Dist
            ?? throw new InvalidDataException($"Unity template {selectedVersion} is missing distribution metadata.");
        var checksum = distribution.Shasum;
        var downloadUri = distribution.Tarball;
        if (downloadUri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException("The template download URL must use HTTPS.");
        }
        Console.WriteLine("Using Universal 3D template " + selectedVersion + " for Unity " + EditorVersion + ".");
        return (selectedVersion, checksum, downloadUri);

        static (string Version, TemplateVersion Template) FindLatestTemplate(Dictionary<string, TemplateVersion> versions, Version editorVersion)
        {
            (string Version, TemplateVersion Template)? latest = null;
            foreach (var (version, template) in versions)
            {
                if (template.Unity is { } minimumUnity && minimumUnity > editorVersion)
                {
                    continue;
                }

                if (latest is null || TemplateVersionComparer.Compare(version, latest.Value.Version) > 0)
                {
                    latest = (version, template);
                }
            }

            return latest ?? throw new InvalidOperationException($"No compatible Universal 3D template found for Unity {editorVersion}.");
        }
    }

    private static async Task<string> GetTemplateArchiveAsync(HttpClient client, string templateVersion, string checksum, Uri downloadUri)
    {
        var cachePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GameTemplate.Unity", "UnityTemplates");
        _ = Directory.CreateDirectory(cachePath);
        var archiveName = PackageId + "-" + templateVersion + ".tgz";
        var archivePath = Path.Combine(cachePath, archiveName);
        if (!await HasChecksumAsync(archivePath, checksum))
        {
            var downloadPath = archivePath + "." + Guid.NewGuid().ToString("N") + ".download";
            try
            {
                Console.WriteLine("Downloading " + archiveName + "...");
                using (var response = await client.GetAsync(downloadUri, HttpCompletionOption.ResponseHeadersRead))
                {
                    _ = response.EnsureSuccessStatusCode();
                    await using var destination = File.Create(downloadPath);
                    await response.Content.CopyToAsync(destination);
                }
                if (!await HasChecksumAsync(downloadPath, checksum))
                {
                    throw new InvalidDataException("Unity template archive checksum mismatch.");
                }
                File.Move(downloadPath, archivePath, overwrite: true);
            }
            finally
            {
                File.Delete(downloadPath);
            }
        }
        return archivePath;
    }

    private static async Task CreateProjectAsync(string archivePath, string projectPath)
    {
        _ = Directory.CreateDirectory(projectPath);
        Console.WriteLine("Extracting project files (no Unity Editor startup)...");
        await ExtractProjectAsync(archivePath, projectPath);
        foreach (var requiredPath in (ReadOnlySpan<string>)["Assets", "Packages/manifest.json", "ProjectSettings/ProjectSettings.asset"])
        {
            var path = Path.Combine(projectPath, requiredPath);
            if (!File.Exists(path) && !Directory.Exists(path))
            {
                throw new InvalidDataException("Template is missing " + requiredPath);
            }
        }
        await Task.WhenAll(
            File.WriteAllTextAsync(
                Path.Combine(projectPath, "ProjectSettings", "ProjectVersion.txt"),
                "m_EditorVersion: " + EditorVersion + "\n"),
            UpdatePlayerSettingsAsync(projectPath),
            UpdateBuildSettingsAsync(projectPath));

        static async Task UpdatePlayerSettingsAsync(string projectPath)
        {
            var playerSettingsPath = Path.Combine(projectPath, "ProjectSettings", "ProjectSettings.asset");
            var yaml = await File.ReadAllBytesAsync(playerSettingsPath);

            var productRange = FindValueRange(yaml, "  productName: "u8);
            var companyRange = FindValueRange(yaml, "  companyName: "u8);
            var (first, firstValue, second, secondValue) = productRange.Start.Value < companyRange.Start.Value
                ? (productRange, ProjectName, companyRange, CompanyName)
                : (companyRange, CompanyName, productRange, ProjectName);
            await using var stream = File.Create(playerSettingsPath);
            await stream.WriteAsync(yaml.AsMemory(..first.Start));
            await JsonSerializer.SerializeAsync(stream, firstValue);
            await stream.WriteAsync(yaml.AsMemory(first.End..second.Start));
            await JsonSerializer.SerializeAsync(stream, secondValue);
            await stream.WriteAsync(yaml.AsMemory(second.End..));

        }

        static async Task ExtractProjectAsync(string archivePath, string destinationPath)
        {
            const string prefixPath = "package/ProjectData~/";
            await using var file = File.OpenRead(archivePath);
            await using var gzip = new GZipStream(file, CompressionMode.Decompress);
            using var reader = new TarReader(gzip);
            var rootPath = Path.GetFullPath(destinationPath) + Path.DirectorySeparatorChar;
            while (await reader.GetNextEntryAsync() is { } entry)
            {
                if (!entry.Name.StartsWith(prefixPath, StringComparison.Ordinal))
                {
                    continue;
                }
                var relativePath = entry.Name.AsSpan(prefixPath.Length);
                if (relativePath.Length == 0)
                {
                    continue;
                }
                var path = Path.GetFullPath(Path.Join(destinationPath.AsSpan(), relativePath));
                if (!path.StartsWith(rootPath, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
                {
                    throw new InvalidDataException($"Unsafe template path: {entry.Name}");
                }
                switch (entry.EntryType)
                {
                    case TarEntryType.Directory:
                        _ = Directory.CreateDirectory(path);
                        break;
                    case TarEntryType.RegularFile:
                    case TarEntryType.V7RegularFile:
                        _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                        await entry.ExtractToFileAsync(path, overwrite: true);
                        break;
                    default:
                        throw new InvalidDataException($"Unsupported template entry: {entry.Name} ({entry.EntryType})");
                }
            }
        }
    }

    private static async Task UpdateBuildSettingsAsync(string projectPath)
    {
        var meta = await File.ReadAllBytesAsync(Path.Combine(projectPath, "Assets", "Scenes", "System.unity.meta"));
        var sceneGuidRange = FindValueRange(meta, "guid: "u8);
        var settingsPath = Path.Combine(projectPath, "ProjectSettings", "EditorBuildSettings.asset");
        var yaml = await File.ReadAllBytesAsync(settingsPath);
        var pathRange = FindValueRange(yaml, "    path: "u8);
        if (!yaml.AsSpan()[pathRange].SequenceEqual("Assets/Scenes/SampleScene.unity"u8))
        {
            throw new InvalidDataException("Expected SampleScene as the first scene in EditorBuildSettings.asset.");
        }
        var guidRange = FindValueRange(yaml, "    guid: "u8);
        await using var stream = File.Create(settingsPath);
        await stream.WriteAsync(yaml.AsMemory(..pathRange.Start));
        stream.Write("Assets/Scenes/System.unity"u8);
        await stream.WriteAsync(yaml.AsMemory(pathRange.End..guidRange.Start));
        await stream.WriteAsync(meta.AsMemory()[sceneGuidRange]);
        await stream.WriteAsync(yaml.AsMemory(guidRange.End..));
    }

    private static Range FindValueRange(ReadOnlySpan<byte> yaml, ReadOnlySpan<byte> prefix)
    {
        var match = yaml.IndexOf(prefix);
        if (match < 0)
        {
            throw new InvalidDataException("Expected " + Encoding.UTF8.GetString(prefix) + " in YAML.");
        }
        var start = match + prefix.Length;
        var end = yaml[start..].IndexOfAny((byte)'\r', (byte)'\n');
        return start..(end < 0 ? yaml.Length : start + end);
    }

    private static async Task FinishInitializationAsync(string initializerPath, string projectPath, string markerPath, bool projectCreated)
    {
        if (!projectCreated)
        {
            return;
        }
        await File.WriteAllBytesAsync(markerPath, []);
        Console.WriteLine("Unity project files created: " + projectPath + " (import/compilation deferred until first Editor launch)");
        Console.WriteLine("Initializer is no longer needed. See tools/" + Path.GetFileName(initializerPath) + "/README.md for removal instructions.");
    }

    private static async Task<bool> HasChecksumAsync(string path, string expected)
    {
        if (!File.Exists(path))
        {
            return false;
        }
        await using var stream = File.OpenRead(path);
        // Unity's registry supplies SHA-1 for archive integrity (not as a trust signature).
        var hash = await SHA1.HashDataAsync(stream);
        var actual = (Span<char>)stackalloc char[SHA1.HashSizeInBytes * 2];
        _ = Convert.TryToHexString(hash, actual, out _);
        return actual.Equals(expected.AsSpan(), StringComparison.OrdinalIgnoreCase);
    }

}