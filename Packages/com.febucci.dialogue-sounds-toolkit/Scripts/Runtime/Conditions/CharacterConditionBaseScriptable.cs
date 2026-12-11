using UnityEngine;

namespace Febucci.DialogueSounds.Conditions
{
    /// <summary>
    /// base class for character conditions evaluated before dialogue sound playback
    /// </summary>
    /// <remarks>
    /// create a derived Unity asset and implement <see cref="Evaluate"/> to allow,
    /// stop, or customize playback for each character
    /// </remarks>
    [Icon((DialogueSoundsToolkitMetadata.PackageAssetsRoot + "/Scripts/Editor/Icons/Conditions.png"))]
    public abstract class CharacterConditionBaseScriptable : ScriptableObject
    {

        /// <summary>
        /// evaluates this condition for one character
        /// </summary>
        /// <param name="character">the character being processed</param>
        /// <param name="previousResult">the result returned by the previous configured condition</param>
        /// <returns>the playback decision and optional context changes</returns>
        public abstract CharacterConditionResult Evaluate(
            char character,
            CharacterConditionResult? previousResult = null);
    }
}
