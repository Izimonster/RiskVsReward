using System;
using Febucci.DialogueSounds.Emitters;
using UnityEngine;

namespace Febucci.DialogueSounds.Effects
{
    /// <summary>
    /// applies Unity's high-pass filter to an audio emitter
    /// </summary>
    [CreateAssetMenu(
        fileName = HighPassAudioEffectScriptable.AssetFileName,
        menuName = HighPassAudioEffectScriptable.AssetMenuPath)]
    public class HighPassAudioEffectScriptable : AudioEffectBaseScriptable
    {
        internal const string AssetFileName = "HighPassEffect";
        internal const string AssetMenuPath = "Dialogue Sounds/Effects/Built In/HighPassEffect";

        /// <summary>stores the high-pass filter parameters</summary>
        [Serializable]
        public struct EffectData
        {

            /// <summary>cutoff frequency in hertz below which frequencies are attenuated</summary>
            [Range(10, 22000), Tooltip("Cutoff frequency in hertz. Frequencies below it are attenuated")] public int cutoffFrequency;
            /// <summary>resonance around the cutoff frequency</summary>
            [Range(1, 10), Tooltip("Resonance around Cutoff Frequency. Higher values emphasize the cutoff")] public float highpassResonanceQ;

            /// <summary>gets the standard high-pass filter parameters</summary>
            public static EffectData Default => new()
            {
                cutoffFrequency = 5000,
                highpassResonanceQ = 1f
            };
        }

        [SerializeField, Tooltip("Parameters applied by this high-pass filter")]
        EffectData data = EffectData.Default;

        /// <summary>gets the parameters applied by this effect</summary>
        public EffectData Data => data;

        /// <inheritdoc />
        public override void Apply(AudioEmitterBase target)
        {
            var filter = GetOrAddComponent<AudioHighPassFilter>(target);
            filter.cutoffFrequency = data.cutoffFrequency;
            filter.highpassResonanceQ = data.highpassResonanceQ;
            filter.enabled = true;
        }

        /// <inheritdoc />
        public override void Remove(AudioEmitterBase target)
        {
            DisableComponent<AudioHighPassFilter>(target);
        }
    }
}
