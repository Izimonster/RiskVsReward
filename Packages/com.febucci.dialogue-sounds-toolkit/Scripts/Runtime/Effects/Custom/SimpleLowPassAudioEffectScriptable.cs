using System;
using Febucci.DialogueSounds.Emitters;
using UnityEngine;

namespace Febucci.DialogueSounds.Effects
{
    /// <summary>
    /// applies a lightweight low-pass filter to an audio emitter
    /// </summary>
    [CreateAssetMenu(
        fileName = "SimpleLowPassEffect",
        menuName = "Dialogue Sounds/Effects/Custom/SimpleLowPassEffect")]
    public class SimpleLowPassAudioEffectScriptable : AudioEffectBaseScriptable
    {

        /// <summary>stores the low-pass filter parameters</summary>
        [Serializable]
        public struct EffectData
        {

            /// <summary>cutoff frequency in hertz above which frequencies are attenuated</summary>
            [Range(10f, 22000f), Tooltip("Cutoff frequency in hertz. Frequencies above it are attenuated")] public float cutoffFrequency;

            /// <summary>gets the standard low-pass filter parameters</summary>
            public static EffectData Default => new()
            {
                cutoffFrequency = 5000f
            };
        }

        [SerializeField, Tooltip("Parameters applied by this simple low-pass filter")]
        EffectData data = EffectData.Default;

        /// <summary>gets the parameters applied by this effect</summary>
        public EffectData Data => data;

        /// <inheritdoc />
        public override void Apply(AudioEmitterBase target)
        {
            var processor = GetOrAddComponent<SimpleLowPassAudioProcessor>(target);
            processor.Configure(data.cutoffFrequency);
            processor.enabled = true;
        }

        /// <inheritdoc />
        public override void Remove(AudioEmitterBase target)
        {
            DisableComponent<SimpleLowPassAudioProcessor>(target);
        }
    }
}
