using Febucci.DialogueSounds.Effects;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Febucci.DialogueSounds.Drawers
{
    [CustomEditor(typeof(AudioEffectBaseScriptable), true)]
    public class AudioEffectBaseScriptableDrawer : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            var property = serializedObject.GetIterator();
            var enterChildren = true;

            while (property.NextVisible(enterChildren))
            {
                enterChildren = false;
                AddProperty(root, property.Copy());
            }

            return root;
        }

        private static void AddProperty(
            VisualElement root,
            SerializedProperty property)
        {
            if (property.propertyPath == UIToolkitUtils.ScriptPropertyName)
            {
                var scriptField = new PropertyField(property);
                scriptField.SetEnabled(false);
                root.Add(scriptField);
                return;
            }

            if (property.propertyType == SerializedPropertyType.Generic &&
                !property.isArray)
            {
                AddChildren(root, property);
                return;
            }

            root.Add(new PropertyField(property));
        }

        private static void AddChildren(
            VisualElement root,
            SerializedProperty parentProperty)
        {
            var property = parentProperty.Copy();
            var endProperty = property.GetEndProperty();
            var enterChildren = true;

            while (property.NextVisible(enterChildren) &&
                   !SerializedProperty.EqualContents(property, endProperty))
            {
                enterChildren = false;
                AddProperty(root, property.Copy());
            }
        }
    }
}
