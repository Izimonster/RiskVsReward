using UnityEngine;

namespace Febucci.DialogueSounds.Conditions
{
    /// <summary>
    /// stores reusable character conditions as a Unity asset
    /// </summary>
    [Icon((DialogueSoundsToolkitMetadata.PackageAssetsRoot + "/Scripts/Editor/Icons/ConditionsDatabase.png"))]
    [CreateAssetMenu(
        fileName = "ConditionsDatabase",
        menuName = "Dialogue Sounds/Conditions/CharacterConditionsDatabaseScriptable")]
    public class CharacterConditionsDatabaseScriptable :
        ScriptableObject,
        ICharacterConditionsProvider
    {

        [SerializeField, Tooltip("Reusable ordered list of character conditions supplied wherever this asset is referenced")]
        internal CharacterConditions data = CharacterConditions.Default;

        /// <summary>
        /// gets the character conditions stored in this asset
        /// </summary>
        /// <returns>the stored character conditions</returns>
        public CharacterConditions GetConditions() => data;
    }
}
