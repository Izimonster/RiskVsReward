using System;
using System.Collections.Generic;
using UnityEngine;

namespace Febucci.DialogueSounds.Effects
{
    /// <summary>
    /// stores audio effects in application order
    /// </summary>
    [Serializable]
    public struct AudioEffects
    {

        [SerializeField, Tooltip("Audio effects applied to the emitter in list order. Null entries are skipped")]
        internal List<AudioEffectBaseScriptable> effects;

        /// <summary>
        /// gets the configured audio effects in application order
        /// </summary>
        public readonly List<AudioEffectBaseScriptable> Effects =>
            effects ?? new List<AudioEffectBaseScriptable>();

        /// <summary>
        /// gets an empty audio effect collection
        /// </summary>
        public static AudioEffects Default => new(
            new List<AudioEffectBaseScriptable>());

        /// <summary>
        /// creates a collection from the supplied audio effects
        /// </summary>
        /// <param name="effects">the effects to apply in order</param>
        public AudioEffects(List<AudioEffectBaseScriptable> effects)
        {
            this.effects = effects;
        }
    }
}
