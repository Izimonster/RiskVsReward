using System;
using Febucci.DialogueSounds.Emitters;
using UnityEngine;

namespace Febucci.DialogueSounds.Effects
{
    /// <summary>
    /// applies a modulated flange effect to an audio emitter
    /// </summary>
    [CreateAssetMenu(
        fileName = "FlangeEffect",
        menuName = "Dialogue Sounds/Effects/Custom/FlangeEffect")]
    public class FlangeAudioEffectScriptable : AudioEffectBaseScriptable
    {

        /// <summary>stores the flange parameters</summary>
        [Serializable]
        public struct EffectData
        {

            /// <summary>base delay of the flanged signal in milliseconds</summary>
            [Range(0.1f, 20f), Tooltip("Base delay of the flanged signal in milliseconds")] public float delayMilliseconds;
            /// <summary>maximum delay modulation in milliseconds</summary>
            [Range(0f, 5f), Tooltip("Maximum modulation around Delay Milliseconds")] public float depthMilliseconds;
            /// <summary>delay modulation speed in hertz</summary>
            [Range(0.01f, 10f), Tooltip("Delay modulation speed in hertz")] public float rate;
            /// <summary>amount of delayed signal fed back into the effect</summary>
            /// <remarks>negative values invert the feedback signal</remarks>
            [Range(-0.95f, 0.95f), Tooltip("Amount of delayed signal fed back into the effect. Negative values invert it")] public float feedback;
            /// <summary>level of the unprocessed input signal</summary>
            [Range(0f, 1f), Tooltip("Level of the unprocessed input signal")] public float dryMix;
            /// <summary>level of the delayed flanged signal</summary>
            [Range(0f, 1f), Tooltip("Level of the delayed flanged signal")] public float wetMix;

            /// <summary>gets the standard flange parameters</summary>
            public static EffectData Default => new()
            {
                delayMilliseconds = 3f,
                depthMilliseconds = 2f,
                rate = 0.25f,
                feedback = 0.25f,
                dryMix = 0.7f,
                wetMix = 0.7f
            };
        }

        [SerializeField, Tooltip("Parameters applied by this flange effect")]
        EffectData data = EffectData.Default;

        /// <summary>gets the parameters applied by this effect</summary>
        public EffectData Data => data;

        /// <inheritdoc />
        public override void Apply(AudioEmitterBase target)
        {
            var processor = GetOrAddComponent<FlangeAudioProcessor>(target);
            processor.Configure(
                data.delayMilliseconds,
                data.depthMilliseconds,
                data.rate,
                data.feedback,
                data.dryMix,
                data.wetMix);
            processor.enabled = true;
        }

        /// <inheritdoc />
        public override void Remove(AudioEmitterBase target)
        {
            DisableComponent<FlangeAudioProcessor>(target);
        }
    }
}
