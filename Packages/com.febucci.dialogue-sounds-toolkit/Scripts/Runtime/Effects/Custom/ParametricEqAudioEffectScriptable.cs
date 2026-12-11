using System;
using Febucci.DialogueSounds.Emitters;
using UnityEngine;

namespace Febucci.DialogueSounds.Effects
{
    /// <summary>
    /// applies a single-band parametric equalizer to an audio emitter
    /// </summary>
    [CreateAssetMenu(
        fileName = "ParametricEqEffect",
        menuName = "Dialogue Sounds/Effects/Custom/ParametricEqEffect")]
    public class ParametricEqAudioEffectScriptable : AudioEffectBaseScriptable
    {

        /// <summary>stores the parametric equalizer parameters</summary>
        [Serializable]
        public struct EffectData
        {

            /// <summary>center frequency of the equalizer band in hertz</summary>
            [Range(20f, 22000f), Tooltip("Center frequency of the equalizer band in hertz")] public float frequency;
            /// <summary>gain in decibels applied around <see cref="frequency"/></summary>
            [Range(-24f, 24f), Tooltip("Gain in decibels applied around Frequency; negative values cut, positive values boost")] public float gainDb;
            /// <summary>Q factor controlling the band's width</summary>
            /// <remarks>higher values affect a narrower frequency range</remarks>
            [Range(0.1f, 10f), Tooltip("Q factor controlling the band's width. Higher values affect a narrower range")] public float quality;

            /// <summary>gets the standard parametric equalizer parameters</summary>
            public static EffectData Default => new()
            {
                frequency = 1000f,
                quality = 1f
            };
        }

        [SerializeField, Tooltip("Parameters applied by this parametric equalizer effect")]
        EffectData data = EffectData.Default;

        /// <summary>gets the parameters applied by this effect</summary>
        public EffectData Data => data;

        /// <inheritdoc />
        public override void Apply(AudioEmitterBase target)
        {
            var processor = GetOrAddComponent<ParametricEqAudioProcessor>(target);
            processor.Configure(data.frequency, data.gainDb, data.quality);
            processor.enabled = true;
        }

        /// <inheritdoc />
        public override void Remove(AudioEmitterBase target)
        {
            DisableComponent<ParametricEqAudioProcessor>(target);
        }
    }
}
