using System;
using Febucci.DialogueSounds.Emitters;
using UnityEngine;

namespace Febucci.DialogueSounds.Effects
{
    /// <summary>
    /// applies Unity's chorus filter to an audio emitter
    /// </summary>
    [CreateAssetMenu(
        fileName = "ChorusEffect",
        menuName = "Dialogue Sounds/Effects/Built In/ChorusEffect")]
    public class ChorusAudioEffectScriptable : AudioEffectBaseScriptable
    {
        /// <summary>
        /// stores the chorus filter parameters
        /// </summary>
        [Serializable]
        public struct EffectData
        {

            /// <summary>level of the unprocessed input signal</summary>
            [Range(0f, 1f), Tooltip("Level of the unprocessed input signal")] public float dryMix;
            /// <summary>level of the first delayed chorus tap</summary>
            [Range(0f, 1f), Tooltip("Level of the first delayed chorus tap")] public float wetMix1;
            /// <summary>level of the second delayed chorus tap</summary>
            [Range(0f, 1f), Tooltip("Level of the second delayed chorus tap")] public float wetMix2;
            /// <summary>level of the third delayed chorus tap</summary>
            [Range(0f, 1f), Tooltip("Level of the third delayed chorus tap")] public float wetMix3;
            /// <summary>base delay of the chorus taps in milliseconds</summary>
            [Range(0.1f, 100f), Tooltip("Base delay of the chorus taps in milliseconds")] public float delay;
            /// <summary>chorus modulation speed in hertz</summary>
            [Range(0f, 20f), Tooltip("Chorus modulation speed in hertz")] public float rate;
            /// <summary>amount of delay modulation applied to the chorus taps</summary>
            [Range(0f, 1f), Tooltip("Amount of delay modulation applied to the chorus taps")] public float depth;

            /// <summary>gets the standard chorus parameters</summary>
            public static EffectData Default => new()
            {
                dryMix = 0.5f,
                wetMix1 = 0.5f,
                wetMix2 = 0.5f,
                wetMix3 = 0.5f,
                delay = 40f,
                rate = 0.8f,
                depth = 0.03f
            };
        }

        [SerializeField, Tooltip("Parameters applied by this chorus effect")]
        EffectData data = EffectData.Default;

        /// <summary>gets the parameters applied by this effect</summary>
        public EffectData Data => data;

        /// <inheritdoc />
        public override void Apply(AudioEmitterBase target)
        {
            var filter = GetOrAddComponent<AudioChorusFilter>(target);
            filter.dryMix = data.dryMix;
            filter.wetMix1 = data.wetMix1;
            filter.wetMix2 = data.wetMix2;
            filter.wetMix3 = data.wetMix3;
            filter.delay = data.delay;
            filter.rate = data.rate;
            filter.depth = data.depth;
            filter.enabled = true;
        }

        /// <inheritdoc />
        public override void Remove(AudioEmitterBase target)
        {
            DisableComponent<AudioChorusFilter>(target);
        }
    }
}
