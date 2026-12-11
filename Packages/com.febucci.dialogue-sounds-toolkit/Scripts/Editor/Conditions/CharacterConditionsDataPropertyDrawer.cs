using Febucci.DialogueSounds.Conditions;
using UnityEditor;
using UnityEngine.UIElements;

namespace Febucci.DialogueSounds.Drawers
{
    [CustomPropertyDrawer(typeof(CharacterConditionsData))]
    public class CharacterConditionsDataPropertyDrawer : PropertyDrawer
    {

        public override VisualElement CreatePropertyGUI(SerializedProperty dataProperty)
        {
            return CreateEditor(dataProperty, "Conditions");
        }

        internal static VisualElement CreateEditor(
            SerializedProperty dataProperty,
            string title)
        {
            return UIToolkitUtils.CreateReferenceWithNullFallback(
                title,
                dataProperty.FindPropertyRelative(
                    nameof(CharacterConditionsData.sharedConditions)),
                typeof(CharacterConditionsDatabaseScriptable),
                dataProperty.FindPropertyRelative(
                    nameof(CharacterConditionsData.bound)),
                nameof(CharacterConditionsDatabaseScriptable.data));
        }
    }
}
