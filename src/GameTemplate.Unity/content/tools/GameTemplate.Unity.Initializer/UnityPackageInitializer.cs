using System.Text.Json;

namespace GameTemplate.Unity.Initializer;

internal static class UnityPackageInitializer
{
    private const string OpenUpmUrl = "https://package.openupm.com";

    // Add Unity packages here: package ID and pinned version. No OpenUPM scope is needed.
    // Cinemachine, Test Framework, and Timeline use the versions bundled with Unity 6000.7.0b7.
    private static readonly (string Id, string Version)[] s_unityPackages =
    [
        ("com.unity.addressables", "4.2.0"),
        ("com.unity.cinemachine", "6.7.0"),
        ("com.unity.pipeline", "0.10.0-exp.1"),
        ("com.unity.test-framework", "1.9.0"),
        ("com.unity.testtools.codecoverage", "1.3.0"),
        ("com.unity.timeline", "6.7.0")
    ];

    // Add OpenUPM packages here: package ID and pinned version.
    // For a new publisher, also add its registry scope to s_openUpmScopes below.
    private static readonly (string Id, string Version)[] s_openUpmPackages =
    [
        ("com.github-glitchenzo.nugetforunity", "4.5.0"),
        ("com.cysharp.unitask", "2.5.11"),
        ("com.cysharp.csprojmodifier", "1.3.0"),
        ("com.annulusgames.lit-motion", "2.0.2"),
        ("jp.hadashikick.vcontainer", "1.19.0"),
        //("jp.andantetribe.bindings", "0.11.0"),
        ("jp.andantetribe.standardui", "2.0.0"),
        ("jp.andantetribe.unitaskplus", "1.1.1"),
        ("jp.andantetribe.unityextensions", "1.1.0"),
        ("jp.andantetribe.lengthy", "0.2.0"),
        ("jp.andantetribe.assetsregistry", "1.1.0"),
        ("jp.andantetribe.gameobjectpool", "2.0.0"),
        ("jp.andantetribe.objectreference", "1.0.2"),
        ("jp.andantetribe.radio", "1.0.0"),
        ("jp.andantetribe.debugtoolkit", "0.1.4")
    ];

    // Fixed OpenUPM scopes matching DAR; independent of the selected packages.
    private static readonly string[] s_openUpmScopes =
    [
        "com.cysharp",
        "jp.andantetribe",
        "com.github-glitchenzo.nugetforunity",
        "com.annulusgames.lit-motion",
        "jp.hadashikick.vcontainer"
    ];

    public static async Task InitializeAsync(string projectPath)
    {
        var manifestPath = Path.Combine(projectPath, "Packages", "manifest.json");
        UnityProjectManifest manifest;
        await using (var source = File.OpenRead(manifestPath))
        {
            manifest = await JsonSerializer.DeserializeAsync(source, UnityProjectManifestJsonContext.Default.UnityProjectManifest)
                ?? throw new InvalidDataException("Unity package manifest is null.");
        }

        foreach (var (id, version) in s_unityPackages.AsSpan())
        {
            manifest.Dependencies[id] = version;
        }
        manifest.ScopedRegistries ??= [];
        var registry = manifest.ScopedRegistries.Find(static registry =>
            registry.Url.AsSpan().TrimEnd('/').Equals(OpenUpmUrl, StringComparison.OrdinalIgnoreCase));
        if (registry is null)
        {
            registry = new UnityScopedRegistry { Name = "OpenUPM", Url = OpenUpmUrl, Scopes = [] };
            manifest.ScopedRegistries.Add(registry);
        }
        foreach (var (id, version) in s_openUpmPackages.AsSpan())
        {
            manifest.Dependencies[id] = version;
        }
        foreach (var scope in s_openUpmScopes.AsSpan())
        {
            if (!registry.Scopes.Contains(scope))
            {
                registry.Scopes.Add(scope);
            }
        }

        Console.WriteLine("Configuring Unity and OpenUPM packages...");
        await using var destination = File.Create(manifestPath);
        await JsonSerializer.SerializeAsync(destination, manifest, UnityProjectManifestJsonContext.Default.UnityProjectManifest);
    }
}