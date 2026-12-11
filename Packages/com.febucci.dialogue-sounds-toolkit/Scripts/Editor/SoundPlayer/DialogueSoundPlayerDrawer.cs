using Febucci.DialogueSounds.Players;
using Febucci.DialogueSounds.SoundClips;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Febucci.DialogueSounds.Drawers
{
    [CustomEditor(typeof(DialogueSoundPlayer))]
    public sealed class DialogueSoundPlayerDrawer : Editor
    {
        private const string AudioOutputHeaderText = "Audio Output";
        private const string PlaybackHeaderText = "Character Playback";
        private const string CharacterSkipInfoText =
            "Character skip options are used only when calling Play(char).";
        private const string MissingClipWarningText =
            "Warning: Sound Clip is not set. Add a sound clip for the player to work.";

        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();

            AddSoundSection(root);
            root.Add(CharacterConditionsDataPropertyDrawer.CreateEditor(
                serializedObject.FindProperty(nameof(DialogueSoundPlayer.conditions)),
                "Character Conditions"));
            root.Add(PlaySettingsDataPropertyDrawer.CreateEditor(
                serializedObject.FindProperty(nameof(DialogueSoundPlayer.settings)),
                "Player Settings"));
            root.Add(AudioEffectsDataPropertyDrawer.CreateEditor(
                serializedObject.FindProperty(nameof(DialogueSoundPlayer.effects)),
                "Player Effects"));
            root.Add(UIToolkitUtils.CreateSection(
                AudioOutputHeaderText,
                null,
                CreatePropertyField(
                    nameof(DialogueSoundPlayer.emitterPrefab),
                    "Emitter Prefab")));

            return root;
        }


        private void AddSoundSection(VisualElement root)
        {
            var clipProperty =
                serializedObject.FindProperty(nameof(DialogueSoundPlayer.clip));
            var clipField = SoundClipDataPropertyDrawer.CreateEditor(
                clipProperty,
                "Sound Clip",
                "Clip Settings");
            clipField.tooltip = clipProperty.tooltip;
            var missingClipWarning =
                UIToolkitUtils.CreateWarningBox(MissingClipWarningText);

            void RefreshClipUI()
            {
                var player = target as DialogueSoundPlayer;
                var hasClip = player?.Clip?.GetClip() != null;
                missingClipWarning.style.display = hasClip
                    ? DisplayStyle.None
                    : DisplayStyle.Flex;
            }

            SoundClip CurrentClip()
            {
                return targets.Length == 1 &&
                       target is DialogueSoundPlayer player
                    ? player.Clip?.GetClip()
                    : null;
            }

            root.TrackSerializedObjectValue(serializedObject, _ =>
                RefreshClipUI());
            RefreshClipUI();

            root.Add(UIToolkitUtils.CreateSection(
                SoundClipPreviewControls.PreviewSectionTitle,
                null,
                SoundClipPreviewControls.Create(
                    serializedObject,
                    CurrentClip,
                    "Preview",
                    refreshOnClipChanged: true)));
            root.Add(clipField);
            root.Add(missingClipWarning);
            var characterSkipInfo =
                UIToolkitUtils.CreateInfoBox(CharacterSkipInfoText);
            characterSkipInfo.style.marginTop = 0;
            characterSkipInfo.style.marginBottom = 0;
            root.Add(UIToolkitUtils.CreateSection(
                PlaybackHeaderText,
                null,
                CreatePropertyField(
                    nameof(DialogueSoundPlayer.waitCharsToPlayNextSound),
                    "Play Every N Characters"),
                UIToolkitUtils.CreateDivider(),
                CreatePropertyField(
                    nameof(DialogueSoundPlayer.skipSpaces),
                    "Skip Spaces"),
                CreatePropertyField(
                    nameof(DialogueSoundPlayer.skipEscapeCharacters),
                    "Skip Escape Characters"),
                CreatePropertyField(
                    nameof(DialogueSoundPlayer.skipPunctuation),
                    "Skip Punctuation"),
                characterSkipInfo));
        }

        private PropertyField CreatePropertyField(
            string propertyName,
            string label)
        {
            var property = serializedObject.FindProperty(propertyName);
            return new PropertyField(property, label)
            {
                tooltip = property.tooltip
            };
        }
    }
}
