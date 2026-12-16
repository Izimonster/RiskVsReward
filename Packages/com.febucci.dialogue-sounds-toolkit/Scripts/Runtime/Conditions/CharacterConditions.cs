using System;
using System.Collections.Generic;
using UnityEngine;

namespace Febucci.DialogueSounds.Conditions
{
    /// <summary>
    /// stores character conditions in evaluation order
    /// </summary>
    [Serializable]
    public struct CharacterConditions
    {

        [SerializeField, Tooltip("Character conditions evaluated in list order. Null entries are skipped")]
        internal List<CharacterConditionBaseScriptable> conditions;

        /// <summary>
        /// gets the configured character conditions in evaluation order
        /// </summary>
        public readonly List<CharacterConditionBaseScriptable> Conditions =>
            conditions ?? new List<CharacterConditionBaseScriptable>();

        /// <summary>
        /// gets an empty character condition collection
        /// </summary>
        public static CharacterConditions Default => new(
            new List<CharacterConditionBaseScriptable>());

        /// <summary>
        /// creates an ordered collection from the supplied conditions
        /// </summary>
        /// <param name="conditions">the conditions to evaluate in order</param>
        public CharacterConditions(
            List<CharacterConditionBaseScriptable> conditions)
        {
            this.conditions = conditions;
        }
    }
}
