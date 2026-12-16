using Febucci.DialogueSounds.SoundClips;
using System;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Febucci.DialogueSounds.Drawers
{
    [CustomPropertyDrawer(typeof(SoundClipData))]
    public sealed class SoundClipDataPropertyDrawer : PropertyDrawer
    {
        private const string ClipTitle = "Clip";
        private const string AssetFileExtension = UIToolkitUtils.AssetFileExtension;

        public override VisualElement CreatePropertyGUI(
            SerializedProperty dataProperty)
        {
            return CreateEditor(
                dataProperty,
                ClipTitle,
                PlaySettingsDataPropertyDrawer.SettingsTitle);
        }

        internal static VisualElement CreateEditor(
            SerializedProperty dataProperty,
            string title = ClipTitle,
            string settingsTitle =
                PlaySettingsDataPropertyDrawer.SettingsTitle)
        {
            var serializedObject = dataProperty.serializedObject;
            var dataPropertyPath = dataProperty.propertyPath;
            var sharedProperty =
                dataProperty.FindPropertyRelative(nameof(SoundClipData.sharedClip));
            var boundProperty =
                dataProperty.FindPropertyRelative(nameof(SoundClipData.bound));

            var root = new VisualElement();
            SoundClipAsset CurrentSharedClip() =>
                serializedObject.FindProperty(dataPropertyPath)
                    .FindPropertyRelative(nameof(SoundClipData.sharedClip))
                    .objectReferenceValue as SoundClipAsset;
            SoundClip CurrentClip() =>
                CurrentSharedClip()?.GetClip() ??
                serializedObject.FindProperty(dataPropertyPath)
                    ?.FindPropertyRelative(nameof(SoundClipData.bound))
                    .managedReferenceValue as SoundClip;

            var boundField = SoundClipEditorUI.CreateManagedClipField(
                boundProperty,
                settingsTitle);

            var sourceField = new SoundClipSourceField(
                serializedObject,
                typeof(SoundClipAsset),
                () => CurrentSharedClip(),
                source => serializedObject.FindProperty(dataPropertyPath)
                    .FindPropertyRelative(nameof(SoundClipData.sharedClip))
                    .objectReferenceValue = source,
                CurrentClip,
                () => DialogueSoundPreviewController.Preview(CurrentClip()));
            root.Add(UIToolkitUtils.CreateReferenceHeader(title, sharedProperty,
                typeof(SoundClipAsset), sourceField,
                () => SaveAsSharedClip(serializedObject, dataPropertyPath),
                () => serializedObject.FindProperty(dataPropertyPath)
                    ?.FindPropertyRelative(nameof(SoundClipData.bound))
                    .managedReferenceValue != null));
            root.Add(UIToolkitUtils.CreatePreviewMuteWarning());
            var localContent = new VisualElement();
            UIToolkitUtils.ApplySubControlsBoxStyle(localContent);
            localContent.Add(boundField);

            void Refresh()
            {
                serializedObject.UpdateIfRequiredOrScript();
                var currentDataProperty = serializedObject.FindProperty(
                    dataPropertyPath);
                var currentSharedProperty = currentDataProperty
                    ?.FindPropertyRelative(nameof(SoundClipData.sharedClip));
                var sharedClip = currentSharedProperty?.objectReferenceValue
                    as SoundClipAsset;
                var hasSharedClip = sharedClip != null;

                localContent.style.display = hasSharedClip
                    ? DisplayStyle.None
                    : DisplayStyle.Flex;
            }

            root.TrackPropertyValue(sharedProperty, _ => Refresh());
            root.TrackPropertyValue(boundProperty, _ => Refresh());
            Refresh();

            root.Add(localContent);
            return root;
        }

        static void SaveAsSharedClip(
            SerializedObject serializedObject,
            string dataPropertyPath)
        {
            var dataProperty = serializedObject.FindProperty(dataPropertyPath);
            var sharedProperty = dataProperty?.FindPropertyRelative(
                nameof(SoundClipData.sharedClip));
            var boundProperty = dataProperty?.FindPropertyRelative(
                nameof(SoundClipData.bound));
            var boundClip = boundProperty?.managedReferenceValue as SoundClip;
            if (sharedProperty == null || boundClip == null)
                return;

            var assetPath = EditorUtility.SaveFilePanelInProject(
                "Save Sound Clip",
                GetDefaultAssetName(boundClip),
                AssetFileExtension,
                "Choose where to save the reusable Sound Clip.");
            if (string.IsNullOrEmpty(assetPath))
                return;

            serializedObject.ApplyModifiedProperties();
            dataProperty = serializedObject.FindProperty(dataPropertyPath);
            sharedProperty = dataProperty?.FindPropertyRelative(
                nameof(SoundClipData.sharedClip));
            boundClip = dataProperty?.FindPropertyRelative(
                nameof(SoundClipData.bound))
                .managedReferenceValue as SoundClip;
            if (sharedProperty == null || boundClip == null)
                return;

            var asset = ScriptableObject.CreateInstance<SoundClipAsset>();
            AssetDatabase.CreateAsset(asset, assetPath);

            var assetSerializedObject = new SerializedObject(asset);
            assetSerializedObject.FindProperty(
                nameof(SoundClipAsset.clip)).managedReferenceValue =
                boundClip;
            assetSerializedObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);

            sharedProperty.objectReferenceValue = asset;
            serializedObject.ApplyModifiedProperties();

            AssetDatabase.SaveAssets();
            EditorGUIUtility.PingObject(asset);
        }

        static string GetDefaultAssetName(SoundClip clip)
        {
            var typeName = clip.GetType().Name;
            var suffix = SoundClipEditorUI.SoundClipTypeSuffix;
            var name = typeName.EndsWith(suffix, StringComparison.Ordinal)
                ? typeName.Substring(0, typeName.Length - suffix.Length)
                : typeName;
            return $"{ObjectNames.NicifyVariableName(name)}{("." + AssetFileExtension)}";
        }
    }
}
