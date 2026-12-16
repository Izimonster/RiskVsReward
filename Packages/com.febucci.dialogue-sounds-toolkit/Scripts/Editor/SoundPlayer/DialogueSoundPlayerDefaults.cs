using Febucci.DialogueSounds;
using Febucci.DialogueSounds.Players;
using Febucci.DialogueSounds.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Febucci.DialogueSounds.Drawers
{
    [InitializeOnLoad]
    internal static class DialogueSoundPlayerDefaults
    {
        const string DefaultEmitterPrefabPath =
            DialogueSoundsToolkitMetadata.PackageAssetsRoot +
            "/Scripts/Runtime/Prefabs/AudioSourceEmitter.prefab";

        static DialogueSoundPlayerDefaults()
        {
            ObjectFactory.componentWasAdded += AssignDefaultEmitter;
        }

        static void AssignDefaultEmitter(Component component)
        {
            if (component is not DialogueSoundPlayer player)
                return;

            var serializedPlayer = new SerializedObject(player);
            var emitterPrefabProperty = serializedPlayer.FindProperty(
                nameof(DialogueSoundPlayer.emitterPrefab));
            if (emitterPrefabProperty.objectReferenceValue != null)
                return;

            var defaultEmitterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                DefaultEmitterPrefabPath);
            if (defaultEmitterPrefab == null)
            {
                Debug.LogError(
                    string.Format(
                        "Default audio emitter prefab not found at '{0}'.",
                        DefaultEmitterPrefabPath),
                    player);
                return;
            }

            emitterPrefabProperty.objectReferenceValue = defaultEmitterPrefab;
            serializedPlayer.ApplyModifiedProperties();
        }
    }
}
