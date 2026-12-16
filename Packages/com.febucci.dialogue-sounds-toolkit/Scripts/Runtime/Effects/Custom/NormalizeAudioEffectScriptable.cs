using System;
using Febucci.DialogueSounds.Emitters;
using UnityEngine;

namespace Febucci.DialogueSounds.Effects
{
    /// <summary>
    /// adjusts emitter gain to maintain a target peak level
    /// </summary>
    [CreateAssetMenu(
        fileName = "NormalizeEffect",
        menuName = "Dialogue Sounds/Effects/Custom/NormalizeEffect")]
    public class NormalizeAudioEffectScriptable : AudioEffectBaseScriptable
    {

        /// <summary>stores the normalizer parameters</summary>
        [Serializable]
        public struct EffectData
        {

            /// <summary>peak level in decibels that the normalizer tries to maintain</summary>
            [Range(-24f, 0f), Tooltip("Peak level in decibels that the normalizer tries to maintain")] public float targetPeakDb;
            /// <summary>maximum gain in decibels the normalizer may add</summary>
            [Range(0f, 24f), Tooltip("Maximum gain in decibels the normalizer may add")] public float maxGainDb;
            /// <summary>time in milliseconds for gain to decrease when peaks rise</summary>
            [Range(0.1f, 100f), Tooltip("Time in milliseconds for gain to decrease when peaks rise")] public float attackMilliseconds;
            /// <summary>time in milliseconds for gain to recover when peaks fall</summary>
            [Range(1f, 2000f), Tooltip("Time in milliseconds for gain to recover when peaks fall")] public float releaseMilliseconds;

            /// <summary>gets the standard normalizer parameters</summary>
            public static EffectData Default => new()
            {
                targetPeakDb = -1f,
                maxGainDb = 12f,
                attackMilliseconds = 10f,
                releaseMilliseconds = 250f
            };
        }

        [SerializeField, Tooltip("Parameters applied by this normalizer effect")]
        EffectData data = EffectData.Default;

        /// <summary>gets the parameters applied by this effect</summary>
        public EffectData Data => data;

        /// <inheritdoc />
        public override void Apply(AudioEmitterBase target)
        {
            var processor = GetOrAddComponent<NormalizeAudioProcessor>(target);
            processor.Configure(
                data.targetPeakDb,
                data.maxGainDb,
                data.attackMilliseconds,
                data.releaseMilliseconds);
            processor.enabled = true;
        }

        /// <inheritdoc />
        public override void Remove(AudioEmitterBase target)
        {
            DisableComponent<NormalizeAudioProcessor>(target);
        }
    }
}
