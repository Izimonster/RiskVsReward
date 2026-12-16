using System;
using Febucci.DialogueSounds.Emitters;
using UnityEngine;

namespace Febucci.DialogueSounds.Effects
{
    /// <summary>
    /// shifts an audio emitter's pitch by a number of semitones
    /// </summary>
    [CreateAssetMenu(
        fileName = PitchShifterAudioEffectScriptable.AssetFileName,
        menuName = PitchShifterAudioEffectScriptable.AssetMenuPath)]
    public class PitchShifterAudioEffectScriptable : AudioEffectBaseScriptable
    {
        internal const string AssetFileName = "PitchShifterEffect";
        internal const string AssetMenuPath = "Dialogue Sounds/Effects/Built In/PitchShifterEffect";

        /// <summary>stores the pitch-shift parameters</summary>
        [Serializable]
        public struct EffectData
        {

            /// <summary>pitch shift in semitones added to the emitter's current pitch</summary>
            [Range(-24f, 19f), Tooltip("Pitch shift in semitones, added to the emitter's current Pitch")] public float semitones;
        }

        [SerializeField, Tooltip("Parameters applied by this pitch-shifter effect")]
        EffectData data;

        /// <summary>gets the parameters applied by this effect</summary>
        public EffectData Data => data;

        /// <inheritdoc />
        public override void Apply(AudioEmitterBase target)
        {
            if (target.TryGetComponent(out AudioSource source))
            {
                float pitchMultiplier = AudioValueUtils.SemitonesToPitchMultiplier(data.semitones);
                source.pitch = Mathf.Clamp(source.pitch * pitchMultiplier, -3f, 3f);
            }
        }

        /// <inheritdoc />
        public override void Remove(AudioEmitterBase target)
        {
            if (target.TryGetComponent(out AudioSource source))
                source.pitch = 1f;
        }
    }
}
