using System;
using UnityEngine;

namespace Febucci.DialogueSounds.Conditions
{
    /// <summary>
    /// selects between shared and locally bound character conditions
    /// </summary>
    [Serializable]
    public struct CharacterConditionsData : ICharacterConditionsProvider
    {

        [SerializeField, Tooltip("Optional CharacterConditionsDatabaseScriptable asset. When assigned, it replaces the local Bound conditions")]
        internal CharacterConditionsDatabaseScriptable sharedConditions;

        [SerializeField, Tooltip("Local character conditions used when Shared Conditions is not assigned")]
        internal CharacterConditions bound;

        /// <summary>
        /// gets data configured with an empty locally bound condition collection
        /// </summary>
        public static CharacterConditionsData Default => new()
        {
            sharedConditions = null,
            bound = CharacterConditions.Default
        };

        /// <summary>
        /// gets either the locally bound conditions or the assigned shared conditions
        /// </summary>
        /// <returns>the selected character conditions</returns>
        public readonly CharacterConditions GetConditions()
        {
            return sharedConditions != null ? sharedConditions.GetConditions() : bound;
        }
    }
}
