using Febucci.DialogueSounds.Effects;
using UnityEditor;
using UnityEngine.UIElements;

namespace Febucci.DialogueSounds.Drawers
{
    [CustomPropertyDrawer(typeof(AudioEffects))]
    public class AudioEffectsPropertyDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(
            SerializedProperty dataProperty)
        {
            var effectsProperty =
                dataProperty.FindPropertyRelative(nameof(AudioEffects.effects));
            return new ObjectReferenceListField(
                effectsProperty,
                typeof(AudioEffectBaseScriptable));
        }
    }
}
