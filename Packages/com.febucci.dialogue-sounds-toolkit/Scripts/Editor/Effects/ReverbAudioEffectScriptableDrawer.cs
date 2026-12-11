using Febucci.DialogueSounds.Effects;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Febucci.DialogueSounds.Drawers
{
    [CustomEditor(typeof(ReverbAudioEffectScriptable))]
    public sealed class ReverbAudioEffectScriptableDrawer : UnityEditor.Editor
    {
        private const string PresetPropertyName = nameof(
            ReverbAudioEffectScriptable.EffectData.preset);
        static readonly HashSet<string> PresetParameterNames = new()
        {
            nameof(ReverbAudioEffectScriptable.EffectData.dryLevel),
            nameof(ReverbAudioEffectScriptable.EffectData.room),
            nameof(ReverbAudioEffectScriptable.EffectData.roomHF),
            nameof(ReverbAudioEffectScriptable.EffectData.roomLF),
            nameof(ReverbAudioEffectScriptable.EffectData.decayTime),
            nameof(ReverbAudioEffectScriptable.EffectData.decayHFRatio),
            nameof(ReverbAudioEffectScriptable.EffectData.reflectionsLevel),
            nameof(ReverbAudioEffectScriptable.EffectData.reflectionsDelay),
            nameof(ReverbAudioEffectScriptable.EffectData.reverbLevel),
            nameof(ReverbAudioEffectScriptable.EffectData.reverbDelay),
            nameof(ReverbAudioEffectScriptable.EffectData.diffusion),
            nameof(ReverbAudioEffectScriptable.EffectData.density),
            nameof(ReverbAudioEffectScriptable.EffectData.hfReference),
            nameof(ReverbAudioEffectScriptable.EffectData.lfReference)
        };

        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            var scriptField = new PropertyField(
                serializedObject.FindProperty(UIToolkitUtils.ScriptPropertyName));
            scriptField.SetEnabled(false);
            root.Add(scriptField);

            var dataProperty = serializedObject.FindProperty(
                nameof(ReverbAudioEffectScriptable.data));
            var presetProperty = dataProperty.FindPropertyRelative(
                PresetPropertyName);
            root.Add(new PropertyField(presetProperty));

            var presetParameterFields = new List<VisualElement>();
            var property = presetProperty.Copy();
            var endProperty = dataProperty.GetEndProperty();
            while (property.NextVisible(false) &&
                   !SerializedProperty.EqualContents(property, endProperty))
            {
                var propertyField = new PropertyField(property.Copy());
                root.Add(propertyField);
                if (PresetParameterNames.Contains(property.name))
                    presetParameterFields.Add(propertyField);
            }

            void RefreshParameters(bool copyPresetValues)
            {
                serializedObject.UpdateIfRequiredOrScript();
                var currentDataProperty = serializedObject.FindProperty(
                    nameof(ReverbAudioEffectScriptable.data));
                var currentPresetProperty = currentDataProperty
                    .FindPropertyRelative(PresetPropertyName);
                var preset = (AudioReverbPreset)
                    currentPresetProperty.intValue;
                if (copyPresetValues &&
                    preset != AudioReverbPreset.User)
                {
                    CopyPresetParameters(
                        serializedObject,
                        currentDataProperty,
                        preset);
                }

                var parametersAreEditable =
                    preset == AudioReverbPreset.User;
                foreach (var propertyField in presetParameterFields)
                    propertyField.SetEnabled(parametersAreEditable);
            }

            root.TrackPropertyValue(
                presetProperty,
                _ => RefreshParameters(true));
            RefreshParameters(false);
            return root;
        }

        static void CopyPresetParameters(
            SerializedObject serializedObject,
            SerializedProperty dataProperty,
            AudioReverbPreset preset)
        {
            var temporaryObject = new GameObject
            {
                hideFlags = HideFlags.HideAndDontSave
            };

            try
            {
                temporaryObject.AddComponent<AudioSource>();
                var filter = temporaryObject.AddComponent<AudioReverbFilter>();
                filter.reverbPreset = preset;
                SetFloat(dataProperty, nameof(
                    ReverbAudioEffectScriptable.EffectData.dryLevel),
                    filter.dryLevel);
                SetFloat(dataProperty, nameof(
                    ReverbAudioEffectScriptable.EffectData.room),
                    filter.room);
                SetFloat(dataProperty, nameof(
                    ReverbAudioEffectScriptable.EffectData.roomHF),
                    filter.roomHF);
                SetFloat(dataProperty, nameof(
                    ReverbAudioEffectScriptable.EffectData.roomLF),
                    filter.roomLF);
                SetFloat(dataProperty, nameof(
                    ReverbAudioEffectScriptable.EffectData.decayTime),
                    filter.decayTime);
                SetFloat(dataProperty, nameof(
                    ReverbAudioEffectScriptable.EffectData.decayHFRatio),
                    filter.decayHFRatio);
                SetFloat(dataProperty, nameof(
                    ReverbAudioEffectScriptable.EffectData.reflectionsLevel),
                    filter.reflectionsLevel);
                SetFloat(dataProperty, nameof(
                    ReverbAudioEffectScriptable.EffectData.reflectionsDelay),
                    filter.reflectionsDelay);
                SetFloat(dataProperty, nameof(
                    ReverbAudioEffectScriptable.EffectData.reverbLevel),
                    filter.reverbLevel);
                SetFloat(dataProperty, nameof(
                    ReverbAudioEffectScriptable.EffectData.reverbDelay),
                    filter.reverbDelay);
                SetFloat(dataProperty, nameof(
                    ReverbAudioEffectScriptable.EffectData.diffusion),
                    filter.diffusion);
                SetFloat(dataProperty, nameof(
                    ReverbAudioEffectScriptable.EffectData.density),
                    filter.density);
                SetFloat(dataProperty, nameof(
                    ReverbAudioEffectScriptable.EffectData.hfReference),
                    filter.hfReference);
                SetFloat(dataProperty, nameof(
                    ReverbAudioEffectScriptable.EffectData.lfReference),
                    filter.lfReference);
                serializedObject.ApplyModifiedProperties();
            }
            finally
            {
                DestroyImmediate(temporaryObject);
            }
        }

        static void SetFloat(
            SerializedProperty dataProperty,
            string propertyName,
            float value)
        {
            dataProperty.FindPropertyRelative(propertyName).floatValue = value;
        }
    }
}
