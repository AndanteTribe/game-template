using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.U2D;

namespace GameTemplate.Unity.Editor.Build;

/// <summary>
/// SpriteAtlasのInclude in BuildをAddressablesなどの事前処理後に無効化する.
/// Include in Buildは開発用に有効化しているが、そのままだとPlayerに直接同梱されてしまう.
/// </summary>
internal sealed class SpriteAtlasBuildProcessor : IPreprocessBuildWithContext, IPostprocessBuildWithContext
{
    private const string AtlasRoot = "Packages/com.defaultcompany.gametemplate.unity.resources/Contents/SpriteAtlases";

    // Addressablesなどの事前処理を終えてから、Playerへの直接同梱を無効化する.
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
        // Context版は失敗・キャンセル時にも呼ばれるため、終了前に同期的に復元する.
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
                throw new BuildFailedException($"SpriteAtlasのInclude in Buildを{enabled}に変更できませんでした: {path}.\n{exception}");
            }
        }
    }
}