using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.U2D;

namespace GameTemplate.Unity.Editor.Build;

/// <summary>
/// Disables SpriteAtlas Include in Build after preprocessing steps such as Addressables.
/// Include in Build is enabled for development, but leaving it enabled bundles atlases directly into the Player.
/// </summary>
internal sealed class SpriteAtlasBuildProcessor : IPreprocessBuildWithContext, IPostprocessBuildWithContext
{
    private const string AtlasRoot = "Packages/com.defaultcompany.gametemplate.unity.resources/Contents/SpriteAtlases";

    // Disable direct inclusion in the Player after preprocessing steps such as Addressables.
    public int callbackOrder => int.MaxValue;

    public void OnPreprocessBuild(BuildCallbackContext context)
    {
        if (context.IsPlayerBuild)
        {
            SetIncludeInBuild(false);
        }
    }

    public void OnPostprocessBuild(BuildCallbackContext context)
    {
        // The context callback also runs on failure or cancellation, so restore synchronously before returning.
        if (context.IsPlayerBuild)
        {
            SetIncludeInBuild(true);
        }
    }

    private static void SetIncludeInBuild(bool enabled)
    {
        foreach (var guid in AssetDatabase.FindAssets("t:SpriteAtlas", [AtlasRoot]))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetImporter.GetAtPath(path) is not SpriteAtlasImporter importer || importer.includeInBuild == enabled)
            {
                continue;
            }

            try
            {
                importer.includeInBuild = enabled;
                importer.SaveAndReimport();
            }
            catch (Exception exception)
            {
                throw new BuildFailedException($"Failed to set SpriteAtlas Include in Build to {enabled}: {path}.\n{exception}");
            }
        }
    }
}