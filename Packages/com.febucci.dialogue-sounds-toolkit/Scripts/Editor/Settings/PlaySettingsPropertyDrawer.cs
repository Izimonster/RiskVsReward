using Febucci.DialogueSounds.Settings;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Febucci.DialogueSounds.Drawers
{
    [CustomPropertyDrawer(typeof(PlaySettings))]
    public class PlaySettingsPropertyDrawer : PropertyDrawer
    {

        public override VisualElement CreatePropertyGUI(SerializedProperty dataProperty)
        {
            var root = new VisualElement();
            root.Add(UIToolkitUtils.RandomFloatSlider(
                "Volume (dB)", -80f, -12f, 10f,
                dataProperty.FindPropertyRelative(nameof(PlaySettings.volumeDecibels)),
                dataProperty.FindPropertyRelative(nameof(PlaySettings.useRandomVolumeRange)),
                dataProperty.FindPropertyRelative(
                    nameof(PlaySettings._volumeRangeMinDecibels)),
                dataProperty.FindPropertyRelative(
                    nameof(PlaySettings._volumeRangeMaxDecibels))));
            root.Add(UIToolkitUtils.RandomFloatSlider(
                "Pitch (st)", -12f, 0f, 12f,
                dataProperty.FindPropertyRelative(nameof(PlaySettings.pitchSemitones)),
                dataProperty.FindPropertyRelative(nameof(PlaySettings.useRandomPitchRange)),
                dataProperty.FindPropertyRelative(
                    nameof(PlaySettings._pitchRangeMinSemitones)),
                dataProperty.FindPropertyRelative(
                    nameof(PlaySettings._pitchRangeMaxSemitones))));
            var cooldownPeriodProperty = dataProperty.FindPropertyRelative(
                nameof(PlaySettings.cooldownPeriod));
            var cooldownProperty = dataProperty.FindPropertyRelative(
                nameof(PlaySettings.cooldown));
            var cooldownSlider = UIToolkitUtils.CreateSingleSlider(
                0f, 0.5f, 1f, cooldownProperty.floatValue, cooldownProperty);
            var cooldownInput = new VisualElement();
            cooldownInput.style.flexDirection = FlexDirection.Row;
            cooldownInput.style.alignItems = Align.Center;
            var cooldownToggle = new Toggle();
            cooldownToggle.style.flexShrink = 0;
            cooldownToggle.style.marginLeft = 0;
            cooldownToggle.style.height = 18;
            cooldownToggle.style.marginTop = cooldownToggle.style.marginBottom = 0;
            cooldownToggle.BindProperty(cooldownPeriodProperty);
            cooldownInput.Add(cooldownToggle);
            cooldownSlider.style.flexGrow = 1;
            cooldownSlider.style.marginLeft = 6;
            var slider = cooldownSlider.Q<Slider>();
            slider.style.height = 18;
            slider.style.marginTop = slider.style.marginBottom = 0;
            var valueField = cooldownSlider.Q<FloatField>();
            valueField.style.height = 18;
            valueField.style.marginTop = valueField.style.marginBottom = 0;
            cooldownInput.Add(cooldownSlider);
            var cooldownRow = UIToolkitUtils.CreateAlignedField(
                "Cooldown Period (s)",
                cooldownInput,
                cooldownPeriodProperty.tooltip);

            cooldownToggle.RegisterValueChangedCallback(evt => cooldownSlider.SetEnabled(evt.newValue));
            cooldownRow.TrackPropertyValue(cooldownPeriodProperty,
                property => cooldownSlider.SetEnabled(property.boolValue));
            cooldownSlider.SetEnabled(cooldownPeriodProperty.boolValue);

            var advancedFoldout = new Foldout
            {
                text = "Advanced",
                value = false
            };
            advancedFoldout.style.marginTop = 2;
            advancedFoldout.style.marginLeft = 14;
            advancedFoldout.Add(UIToolkitUtils.CreateToggle(
                "Skip If Running",
                dataProperty.FindPropertyRelative(
                    nameof(PlaySettings.skipIfRunning))));
            advancedFoldout.Add(cooldownRow);
            root.Add(advancedFoldout);
            return root;
        }
    }
}
