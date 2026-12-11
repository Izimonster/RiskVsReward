using Febucci.DialogueSounds.Settings;
using UnityEditor;
using UnityEngine.UIElements;

namespace Febucci.DialogueSounds.Drawers
{
    [CustomPropertyDrawer(typeof(PlaySettingsData))]
    public class PlaySettingsDataPropertyDrawer : PropertyDrawer
    {
        internal const string SettingsTitle = "Settings";

        public override VisualElement CreatePropertyGUI(SerializedProperty dataProperty)
        {
            return CreateEditor(dataProperty, SettingsTitle);
        }

        internal static VisualElement CreateEditor(
            SerializedProperty dataProperty,
            string title)
        {
            return UIToolkitUtils.CreateReferenceWithNullFallback(
                title,
                dataProperty.FindPropertyRelative(nameof(PlaySettingsData.sharedSettings)),
                typeof(PlaySettingsBaseScriptable),
                dataProperty.FindPropertyRelative(nameof(PlaySettingsData.bound)),
                nameof(PlaySettingsBaseScriptable.data));
        }
    }
}
