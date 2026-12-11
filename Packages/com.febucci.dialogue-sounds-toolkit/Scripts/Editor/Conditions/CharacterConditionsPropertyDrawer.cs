using Febucci.DialogueSounds.Conditions;
using UnityEditor;
using UnityEngine.UIElements;

namespace Febucci.DialogueSounds.Drawers
{
    [CustomPropertyDrawer(typeof(CharacterConditions))]
    public class CharacterConditionsPropertyDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(
            SerializedProperty dataProperty)
        {
            var conditionsProperty =
                dataProperty.FindPropertyRelative(nameof(CharacterConditions.conditions));
            return new ObjectReferenceListField(
                conditionsProperty,
                typeof(CharacterConditionBaseScriptable));
        }
    }
}
