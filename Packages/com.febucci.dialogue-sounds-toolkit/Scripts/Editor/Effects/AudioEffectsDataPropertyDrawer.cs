using Febucci.DialogueSounds.Effects;
using UnityEditor;
using UnityEngine.UIElements;

namespace Febucci.DialogueSounds.Drawers
{
    [CustomPropertyDrawer(typeof(AudioEffectsData))]
    public class AudioEffectsDataPropertyDrawer : PropertyDrawer
    {

        public override VisualElement CreatePropertyGUI(SerializedProperty dataProperty)
        {
            return CreateEditor(dataProperty, "Effects");
        }

        internal static VisualElement CreateEditor(
            SerializedProperty dataProperty,
            string title)
        {
            return UIToolkitUtils.CreateReferenceWithNullFallback(
                title,
                dataProperty.FindPropertyRelative(nameof(AudioEffectsData.sharedEffects)),
                typeof(AudioEffectsDatabaseScriptable),
                dataProperty.FindPropertyRelative(nameof(AudioEffectsData.bound)),
                nameof(AudioEffectsDatabaseScriptable.data));
        }
    }
}
