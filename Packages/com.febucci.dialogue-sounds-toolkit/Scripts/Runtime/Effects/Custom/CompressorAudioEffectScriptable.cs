using System;
using Febucci.DialogueSounds.Emitters;
using UnityEngine;

namespace Febucci.DialogueSounds.Effects
{
    /// <summary>
    /// applies dynamic range compression to an audio emitter
    /// </summary>
    [CreateAssetMenu(
        fileName = "CompressorEffect",
        menuName = "Dialogue Sounds/Effects/Custom/CompressorEffect")]
    public class CompressorAudioEffectScriptable : AudioEffectBaseScriptable
    {

        /// <summary>stores the compressor parameters</summary>
        [Serializable]
        public struct EffectData
        {

            /// <summary>input level in decibels above which compression begins</summary>
            [Range(-80f, 0f), Tooltip("Input level in decibels above which compression begins")] public float thresholdDb;
            /// <summary>compression ratio applied above <see cref="thresholdDb"/></summary>
            [Range(1f, 20f), Tooltip("Compression ratio applied above Threshold Db; for example, 4 means 4:1")] public float ratio;
            /// <summary>time in milliseconds for compression to react to louder audio</summary>
            [Range(0.1f, 100f), Tooltip("Time in milliseconds for compression to react to louder audio")] public float attackMilliseconds;
            /// <summary>time in milliseconds for compression to relax after the level falls</summary>
            [Range(1f, 2000f), Tooltip("Time in milliseconds for compression to relax after the level falls")] public float releaseMilliseconds;
            /// <summary>output gain in decibels applied after compression</summary>
            [Range(0f, 24f), Tooltip("Output gain in decibels applied after compression")] public float makeupGainDb;

            /// <summary>gets the standard compressor parameters</summary>
            public static EffectData Default => new()
            {
                thresholdDb = -18f,
                ratio = 4f,
                attackMilliseconds = 10f,
                releaseMilliseconds = 100f
            };
        }

        [SerializeField, Tooltip("Parameters applied by this compressor effect")]
        EffectData data = EffectData.Default;

        /// <summary>gets the parameters applied by this effect</summary>
        public EffectData Data => data;

        /// <inheritdoc />
        public override void Apply(AudioEmitterBase target)
        {
            var processor = GetOrAddComponent<CompressorAudioProcessor>(target);
            processor.Configure(
                data.thresholdDb,
                data.ratio,
                data.attackMilliseconds,
                data.releaseMilliseconds,
                data.makeupGainDb);
            processor.enabled = true;
        }

        /// <inheritdoc />
        public override void Remove(AudioEmitterBase target)
        {
            DisableComponent<CompressorAudioProcessor>(target);
        }
    }
}
