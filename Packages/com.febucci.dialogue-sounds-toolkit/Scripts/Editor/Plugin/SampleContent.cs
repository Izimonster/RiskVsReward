using UnityEditor;
using UnityEngine;
using PackageManagerSample = UnityEditor.PackageManager.UI.Sample;

namespace Febucci.DialogueSounds.EditorTools
{
    internal static class SampleContent
    {

        internal readonly struct Definition
        {
            public readonly string DisplayName;
            public readonly string Description;

            public Definition(string displayName, string description)
            {
                DisplayName = displayName;
                Description = description;
            }
        }

        internal static readonly Definition[] Definitions =
        {
            new Definition(
                "Quick Start",
                "Ready-to-play scenes covering the essential Dialogue Sounds setup.")
        };

        internal static void Reveal(PackageManagerSample sample)
        {
            var importPath = sample.importPath;
            if (string.IsNullOrEmpty(importPath))
                return;

            var assetPath = FileUtil.GetLogicalPath(importPath);
            if (string.IsNullOrEmpty(assetPath))
                return;

            assetPath = assetPath.Replace('\\', '/');
            var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath);
            if (asset == null)
                return;

            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }
    }
}
