using System.Text;

namespace GameTemplate.Unity.Initializer;

internal static class ResourcesInitializer
{
    private const string ResourcesPackagePath = "Packages/com.defaultcompany.gametemplate.unity.resources";

    public static Task InitializeAsync(string projectPath)
    {
        MoveRenderPipelineSettings(projectPath);
        return UpdatePresetManagerAsync(projectPath);
    }

    private static void MoveRenderPipelineSettings(string projectPath)
    {
        var sourcePath = Path.Combine(projectPath, "Assets", "Settings");
        const string resourcesSettingsPath = ResourcesPackagePath + "/Settings";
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

    private static async Task UpdatePresetManagerAsync(string projectPath)
    {
        var path = Path.Combine(projectPath, "ProjectSettings", "PresetManager.asset");
        var yaml = await File.ReadAllBytesAsync(path);
        var start = yaml.AsSpan().IndexOf("  m_DefaultPresets: {}"u8);
        if (start < 0)
        {
            throw new InvalidDataException("Expected empty m_DefaultPresets in PresetManager.asset.");
        }
        var newline = yaml.AsSpan().IndexOf("\r\n"u8) >= 0 ? "\r\n" : "\n";
        var presets = $$"""
              m_DefaultPresets:
              - first:
                  m_NativeTypeID: 1006
                  m_ManagedTypePPtr: {fileID: 0}
                  m_ManagedTypeFallback:
                second:
                - m_Preset: {fileID: 2655988077585873504, guid: d9d342cf1ab4f2142b9131741c8575df, type: 2}
                  m_Filter: glob:"{{ResourcesPackagePath}}/Contents/Sprites/UI/**"
                  m_Disabled: 0
              - first:
                  m_NativeTypeID: 1210832254
                  m_ManagedTypePPtr: {fileID: 0}
                  m_ManagedTypeFallback:
                second:
                - m_Preset: {fileID: 2655988077585873504, guid: 1ac497f903a5e8245b38d1380e1e74ee, type: 2}
                  m_Filter: glob:"{{ResourcesPackagePath}}/Contents/SpriteAtlases/UI/**"
                  m_Disabled: 0
            """;
        await using var stream = File.Create(path);
        await stream.WriteAsync(yaml.AsMemory(..start));
        await stream.WriteAsync(Encoding.UTF8.GetBytes(presets.ReplaceLineEndings(newline)));
        await stream.WriteAsync(yaml.AsMemory((start + "  m_DefaultPresets: {}"u8.Length)..));
    }
}