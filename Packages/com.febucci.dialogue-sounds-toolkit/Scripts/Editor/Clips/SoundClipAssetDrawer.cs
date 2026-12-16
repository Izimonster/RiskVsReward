using Febucci.DialogueSounds.SoundClips;
using UnityEditor;
using UnityEngine.UIElements;

namespace Febucci.DialogueSounds.Drawers
{
    [CustomEditor(typeof(SoundClipAsset))]
    [CanEditMultipleObjects]
    public sealed class SoundClipAssetDrawer : Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            var clipProperty = serializedObject.FindProperty(
                nameof(SoundClipAsset.clip));

            SoundClip InspectedClip()
            {
                return targets.Length == 1
                    ? ((SoundClipAsset)target).GetClip()
                    : null;
            }

            root.Add(UIToolkitUtils.CreateSection(
                SoundClipPreviewControls.PreviewSectionTitle,
                null,
                SoundClipPreviewControls.Create(
                    serializedObject,
                    InspectedClip,
                    SoundClipPreviewControls.PlayButtonText,
                    callbackRoot: root),
                UIToolkitUtils.CreatePreviewMuteWarning()));
            root.Add(SoundClipEditorUI.CreateManagedClipField(clipProperty));
            return root;
        }
    }
}
