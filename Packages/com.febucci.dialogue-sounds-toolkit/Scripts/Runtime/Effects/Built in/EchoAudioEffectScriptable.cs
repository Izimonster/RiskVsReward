using System;
using Febucci.DialogueSounds.Emitters;
using UnityEngine;

namespace Febucci.DialogueSounds.Effects
{
    /// <summary>
    /// applies Unity's echo filter to an audio emitter
    /// </summary>
    [CreateAssetMenu(
        fileName = EchoAudioEffectScriptable.AssetFileName,
        menuName = EchoAudioEffectScriptable.AssetMenuPath)]
    public class EchoAudioEffectScriptable : AudioEffectBaseScriptable
    {
        internal const string AssetFileName = "EchoEffect";
        internal const string AssetMenuPath = "Dialogue Sounds/Effects/Built In/EchoEffect";

        /// <summary>stores the echo filter parameters</summary>
        [Serializable]
        public struct EffectData
        {

            /// <summary>time between the original sound and each echo in milliseconds</summary>
            [Range(10f, 5000f), Tooltip("Time between the original sound and each echo, in milliseconds")] public float delay;
            /// <summary>amount of each echo fed back into the next repeat</summary>
            [Range(0f, 1f), Tooltip("Amount of each echo fed back into the next repeat")] public float decayRatio;
            /// <summary>level of the unprocessed input signal</summary>
            [Range(0f, 1f), Tooltip("Level of the unprocessed input signal")] public float dryMix;
            /// <summary>level of the echoed signal</summary>
            [Range(0f, 1f), Tooltip("Level of the echoed signal")] public float wetMix;

            /// <summary>gets the standard echo parameters</summary>
            public static EffectData Default => new()
            {
                delay = 500f,
                decayRatio = 0.5f,
                dryMix = 1f,
                wetMix = 1f
            };
        }

        [SerializeField, Tooltip("Parameters applied by this echo effect")]
        EffectData data = EffectData.Default;

        /// <summary>gets the parameters applied by this effect</summary>
        public EffectData Data => data;

        /// <inheritdoc />
        public override void Apply(AudioEmitterBase target)
        {
            var filter = GetOrAddComponent<AudioEchoFilter>(target);
            filter.delay = data.delay;
            filter.decayRatio = data.decayRatio;
            filter.dryMix = data.dryMix;
            filter.wetMix = data.wetMix;
            filter.enabled = true;
        }

        /// <inheritdoc />
        public override void Remove(AudioEmitterBase target)
        {
            DisableComponent<AudioEchoFilter>(target);
        }
    }
}
