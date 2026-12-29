using System.Buffers;
using System.Diagnostics;
using System.Formats.Tar;
using System.IO.Compression;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using VYaml.Parser;

namespace GameTemplate.RootNamespace.Initializer;

internal static class UnityProjectInitializer
{
    private const string SolutionName = "GameTemplate.Unity";
    private const string EditorVersion = "UNITY_EDITOR_VERSION_PLACEHOLDER";
    private const string ProjectName = SolutionName + ".Unity";

    private static ReadOnlySpan<byte> CompanyNameBytes => "\"DefaultCompany\""u8;
    private static ReadOnlySpan<byte> ProjectNameBytes => "\"GameTemplate.Unity.Unity\""u8;
    private static ReadOnlySpan<byte> ProjectGuidBytes => "UNITY_PRODUCT_GUID_PLACEHOLDER"u8;

    public static async Task RunAsync()
    {
        var initializerPath = GetInitializerPath();
        var (projectPath, fileLock) = await PrepareInitializationAsync(initializerPath);
        using var initializationLock = fileLock;

        using var client = new HttpClient();
        client.Timeout = TimeSpan.FromMinutes(10);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("game-template-unity");
        var templateVersion = await SelectTemplateAsync(client, EditorVersion);
        var archiveName = (Span<char>)stackalloc char[38+templateVersion.Length];
        "jp.andantetribe.template.standard-".CopyTo(archiveName);
        templateVersion.CopyTo(archiveName[34..]);
        ".tgz".CopyTo(archiveName[(34 + templateVersion.Length)..]);
        Console.WriteLine($"Downloading {archiveName} for Unity {EditorVersion}...");
        var archive = await client.GetByteArrayAsync(
            $"https://github.com/AndanteTribe/Standard.Template.Unity/releases/download/{templateVersion}/{archiveName}");

        await CreateProjectAsync(archive, projectPath);
        MoveRenderPipelineSettings(projectPath);
#if (AddToSolution)
        // Rider creates an unused AppN folder even when all outputs go to the solution root.
        try
        {
            Directory.Delete(Path.GetFullPath("../../RIDER_OUTPUT_DIRECTORY_PLACEHOLDER", initializerPath), recursive: false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Could not remove Rider's temporary folder: {exception.Message}");
        }
#endif
        Console.WriteLine("Unity project files created: " + projectPath + " (import/compilation deferred until first Editor launch)");
    }

    private static string GetInitializerPath([CallerFilePath] string sourcePath = "") => Path.GetDirectoryName(sourcePath)!;

    private static async ValueTask<(string ProjectPath, FileStream Lock)> PrepareInitializationAsync(string initializerPath)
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
            if (File.Exists(projectPath))
            {
                throw new IOException("A file already exists at the Unity project path: " + projectPath);
            }
            return (projectPath, initializationLock);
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

    private static async Task<string> SelectTemplateAsync(HttpClient client, string editorVersion)
    {
        var text = editorVersion.AsSpan();
        var suffix = text.IndexOfAny("abfp");
        if (!Version.TryParse(suffix < 0 ? text : text[..suffix], out var version))
        {
            throw new ArgumentException($"Invalid Unity Editor version: {editorVersion}.");
        }

        if (version < new Version(6000, 7))
        {
            throw new NotSupportedException($"No Standard.Template.Unity release configured for Unity {editorVersion}.");
        }

        // Select the last compatible tag here once newer releases require a newer Editor.
        var release = await client.GetFromJsonAsync(
            "https://api.github.com/repos/AndanteTribe/Standard.Template.Unity/releases/latest",
            InitializerJsonContext.Default.GitHubRelease);
        if (string.IsNullOrWhiteSpace(release?.TagName))
        {
            throw new InvalidDataException("Standard.Template.Unity release is missing its tag.");
        }
        return release.TagName;
    }

    private static async Task CreateProjectAsync(byte[] archive, string projectPath)
    {
        _ = Directory.CreateDirectory(projectPath);
        Console.WriteLine("Extracting project files (no Unity Editor startup)...");
        await ExtractProjectAsync(archive, projectPath);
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
            UpdatePlayerSettingsAsync(projectPath));

        static async Task UpdatePlayerSettingsAsync(string projectPath)
        {
            var playerSettingsPath = Path.Combine(projectPath, "ProjectSettings", "ProjectSettings.asset");
            var yaml = await File.ReadAllBytesAsync(playerSettingsPath);

            var parser = YamlParser.FromBytes(yaml);
            parser.SkipHeader();
            parser.ReadWithVerify(ParseEventType.MappingStart);
            if (!parser.GetScalarAsUtf8().SequenceEqual("PlayerSettings"u8))
            {
                throw new InvalidDataException("Expected PlayerSettings in ProjectSettings.asset.");
            }
            parser.ReadWithVerify(ParseEventType.Scalar);
            parser.ReadWithVerify(ParseEventType.MappingStart);

            var writer = new ArrayBufferWriter<byte>(yaml.Length + 256);
            var offset = 0;
            var remaining = PlayerSetting.All;
            while (parser.CurrentEventType != ParseEventType.MappingEnd && remaining != PlayerSetting.None)
            {
                var setting = PlayerSetting.FromKey(parser.GetScalarAsUtf8());
                parser.ReadWithVerify(ParseEventType.Scalar);
                if ((remaining & setting) == 0)
                {
                    parser.SkipCurrentNode();
                    continue;
                }
                remaining &= ~setting;

                var value = setting switch
                {
                    PlayerSetting.ProductGuid => ProjectGuidBytes,
                    PlayerSetting.CompanyName => CompanyNameBytes,
                    PlayerSetting.ProductName or PlayerSetting.MetroPackageName or PlayerSetting.MetroApplicationDescription => ProjectNameBytes,
                    _ => throw new UnreachableException()
                };
                var start = parser.CurrentEventStart.Position;
                var end = parser.CurrentEventEnd.Position;
                parser.ReadWithVerify(ParseEventType.Scalar);
                writer.Write(yaml.AsSpan(offset, start - offset));
                writer.Write(value);
                offset = end;
            }
            if (remaining != PlayerSetting.None)
            {
                throw new InvalidDataException($"Missing PlayerSettings: {remaining}.");
            }

            writer.Write(yaml.AsSpan(offset));
            await File.WriteAllBytesAsync(playerSettingsPath, writer.WrittenMemory);
        }

        static async Task ExtractProjectAsync(byte[] archive, string destinationPath)
        {
            const string prefixPath = "package/ProjectData~/";
            using var stream = new MemoryStream(archive, writable: false);
            await using var gzip = new GZipStream(stream, CompressionMode.Decompress);
            using var reader = new TarReader(gzip);
            var rootPath = Path.GetFullPath(destinationPath) + Path.DirectorySeparatorChar;
            while (await reader.GetNextEntryAsync() is { } entry)
            {
                if (!entry.Name.StartsWith(prefixPath, StringComparison.Ordinal))
                {
                    continue;
                }
                var relativePath = entry.Name.AsSpan(prefixPath.Length);
                // Keep the Framework implementation and the resources manifest generated by dotnet new.
                if (relativePath is ""
                    or "Assets/Scripts/Runtime/SystemLifetimeScope.cs"
                    or "Assets/Scripts/Runtime/SystemLifetimeScope.cs.meta"
                    or "Packages/resources/package.json")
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

    private static void MoveRenderPipelineSettings(string projectPath)
    {
        var sourcePath = Path.Combine(projectPath, "Assets", "Settings");
        const string resourcesSettingsPath = "Packages/resources/Settings";
        var destinationBuffer = (Span<char>)stackalloc char[projectPath.Length + 1 + resourcesSettingsPath.Length];
        _ = Path.TryJoin(projectPath, resourcesSettingsPath, destinationBuffer, out var written);
        var destinationPath = (ReadOnlySpan<char>)destinationBuffer[..written];
        var sceneProfilePath = Path.Combine(sourcePath, "SampleSceneProfile.asset");
        var sceneProfileDestination = Path.Combine(projectPath, "Assets", "Scenes", "SampleSceneProfile.asset");
        File.Move(sceneProfilePath, sceneProfileDestination, overwrite: true);
        File.Move(sceneProfilePath + ".meta", sceneProfileDestination + ".meta", overwrite: true);
        foreach (var file in Directory.EnumerateFiles(sourcePath, "*", SearchOption.AllDirectories))
        {
            var relativePath = file.AsSpan(sourcePath.Length + 1);
            var destination = Path.Join(destinationPath, relativePath);
            _ = Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Move(file, destination, overwrite: true);
        }
        Directory.Delete(sourcePath, recursive: true);
        File.Move(sourcePath + ".meta", string.Concat(destinationPath, ".meta"), overwrite: true);
    }
}