using UnityEditor;
using UnityEngine;
using UnityExtensions;

namespace GameTemplate.RootNamespace.Editor.Menus;

/// <summary>
/// Provides menu items for copying Hierarchy paths and trees.
/// </summary>
public static class HierarchyMenu
{
    [MenuItem("GameObject/Copy Hierarchy Path", false, 49)]
    private static void CopyHierarchyPath()
    {
        var obj = Selection.activeGameObject;
        if (obj != null)
        {
            GUIUtility.systemCopyBuffer = obj.GetHierarchyPath(includeScene: false);
        }
    }

    [MenuItem("GameObject/Copy Hierarchy Tree", false, 50)]
    private static void CopyHierarchyTree()
    {
        var root = Selection.activeGameObject;
        if (root != null)
        {
            GUIUtility.systemCopyBuffer = root.GetHierarchyJson(includeScene: false);
        }
    }

    [MenuItem("GameObject/Copy Hierarchy Path", true)]
    [MenuItem("GameObject/Copy Hierarchy Tree", true)]
    private static bool ValidateCopyHierarchy() => Selection.activeGameObject != null;
}