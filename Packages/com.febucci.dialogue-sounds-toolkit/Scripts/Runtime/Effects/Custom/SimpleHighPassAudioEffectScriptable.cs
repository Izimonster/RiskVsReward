using System;
using Febucci.DialogueSounds.Emitters;
using UnityEngine;

namespace Febucci.DialogueSounds.Effects
{
    /// <summary>
    /// applies a lightweight high-pass filter to an audio emitter
    /// </summary>
    [CreateAssetMenu(
        fileName = "SimpleHighPassEffect",
        menuName = "Dialogue Sounds/Effects/Custom/SimpleHighPassEffect")]
    public class SimpleHighPassAudioEffectScriptable : AudioEffectBaseScriptable
    {

        /// <summary>stores the high-pass filter parameters</summary>
        [Serializable]
        public struct EffectData
        {

            /// <summary>cutoff frequency in hertz below which frequencies are attenuated</summary>
            [Range(10f, 22000f), Tooltip("Cutoff frequency in hertz. Frequencies below it are attenuated")] public float cutoffFrequency;

            /// <summary>gets the standard high-pass filter parameters</summary>
            public static EffectData Default => new()
            {
                cutoffFrequency = 5000f
            };
        }

        [SerializeField, Tooltip("Parameters applied by this simple high-pass filter")]
        EffectData data = EffectData.Default;

        /// <summary>gets the parameters applied by this effect</summary>
        public EffectData Data => data;

        /// <inheritdoc />
        public override void Apply(AudioEmitterBase target)
        {
            var processor = GetOrAddComponent<SimpleHighPassAudioProcessor>(target);
            processor.Configure(data.cutoffFrequency);
            processor.enabled = true;
        }

        /// <inheritdoc />
        public override void Remove(AudioEmitterBase target)
        {
            DisableComponent<SimpleHighPassAudioProcessor>(target);
        }
    }
}
