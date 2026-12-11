using System;
using Febucci.DialogueSounds.Emitters;
using UnityEngine;

namespace Febucci.DialogueSounds.Effects
{
    /// <summary>
    /// applies Unity's low-pass filter to an audio emitter
    /// </summary>
    [CreateAssetMenu(
        fileName = LowPassAudioEffectScriptable.AssetFileName,
        menuName = LowPassAudioEffectScriptable.AssetMenuPath)]
    public class LowPassAudioEffectScriptable : AudioEffectBaseScriptable
    {
        internal const string AssetFileName = "LowPassEffect";
        internal const string AssetMenuPath = "Dialogue Sounds/Effects/Built In/LowPassEffect";

        /// <summary>stores the low-pass filter parameters</summary>
        [Serializable]
        public struct EffectData
        {

            /// <summary>cutoff frequency in hertz above which frequencies are attenuated</summary>
            [Range(10, 22000), Tooltip("Cutoff frequency in hertz. Frequencies above it are attenuated")] public int cutoffFrequency;
            /// <summary>resonance around the cutoff frequency</summary>
            [Range(1, 10), Tooltip("Resonance around Cutoff Frequency. Higher values emphasize the cutoff")] public float lowpassResonanceQ;

            /// <summary>gets the standard low-pass filter parameters</summary>
            public static EffectData Default => new()
            {
                cutoffFrequency = 5000,
                lowpassResonanceQ = 1f
            };
        }

        [SerializeField, Tooltip("Parameters applied by this low-pass filter")]
        EffectData data = EffectData.Default;

        /// <summary>gets the parameters applied by this effect</summary>
        public EffectData Data => data;

        /// <inheritdoc />
        public override void Apply(AudioEmitterBase target)
        {
            var filter = GetOrAddComponent<AudioLowPassFilter>(target);
            filter.cutoffFrequency = data.cutoffFrequency;
            filter.lowpassResonanceQ = data.lowpassResonanceQ;
            filter.enabled = true;
        }

        /// <inheritdoc />
        public override void Remove(AudioEmitterBase target)
        {
            DisableComponent<AudioLowPassFilter>(target);
        }
    }
}
