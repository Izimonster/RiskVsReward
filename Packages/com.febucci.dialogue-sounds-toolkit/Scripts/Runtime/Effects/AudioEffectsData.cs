using System;
using UnityEngine;

namespace Febucci.DialogueSounds.Effects
{
    /// <summary>
    /// selects between shared and locally bound audio effects
    /// </summary>
    [Serializable]
    public struct AudioEffectsData : IAudioEffectsProvider
    {

        [SerializeField, Tooltip("Optional AudioEffectsDatabaseScriptable asset. When assigned, it replaces the local Bound effects")]
        internal AudioEffectsDatabaseScriptable sharedEffects;

        [SerializeField, Tooltip("Local audio effects used when Shared Effects is not assigned")]
        internal AudioEffects bound;

        /// <summary>
        /// gets data configured with an empty locally bound effect collection
        /// </summary>
        public static AudioEffectsData Default => new()
        {
            sharedEffects = null,
            bound = AudioEffects.Default
        };

        /// <summary>
        /// gets either the locally bound effects or the assigned shared effects
        /// </summary>
        /// <returns>the selected audio effects</returns>
        public readonly AudioEffects GetEffects()
        {
            return sharedEffects != null ? sharedEffects.GetEffects() : bound;
        }
    }
}
