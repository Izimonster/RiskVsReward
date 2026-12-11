using System;
using Febucci.DialogueSounds.Emitters;
using UnityEngine;

namespace Febucci.DialogueSounds.Effects
{
    /// <summary>
    /// applies Unity's reverb filter to an audio emitter
    /// </summary>
    [CreateAssetMenu(
        fileName = ReverbAudioEffectScriptable.AssetFileName,
        menuName = ReverbAudioEffectScriptable.AssetMenuPath)]
    public class ReverbAudioEffectScriptable : AudioEffectBaseScriptable
    {
        internal const string AssetFileName = "ReverbEffect";
        internal const string AssetMenuPath = "Dialogue Sounds/Effects/Built In/ReverbEffect";

        /// <summary>stores the reverb filter parameters</summary>
        [Serializable]
        public struct EffectData
        {

            /// <summary>reverb preset to apply</summary>
            /// <remarks>the remaining parameters are used only with <see cref="AudioReverbPreset.User"/></remarks>
            [Tooltip("Reverb preset to apply. The remaining parameters are used only when Preset is User")] public AudioReverbPreset preset;
            /// <summary>level of the unprocessed signal in millibels</summary>
            [Range(-10000f, 0f), Tooltip("Level of the unprocessed signal in millibels")] public float dryLevel;
            /// <summary>overall room-effect level in millibels</summary>
            [Range(-10000f, 0f), Tooltip("Overall room-effect level in millibels")] public float room;
            /// <summary>high-frequency room-effect level relative to <see cref="room"/> in millibels</summary>
            [Range(-10000f, 0f), Tooltip("High-frequency room-effect level relative to Room, in millibels")] public float roomHF;
            /// <summary>low-frequency room-effect level relative to <see cref="room"/> in millibels</summary>
            [Range(-10000f, 0f), Tooltip("Low-frequency room-effect level relative to Room, in millibels")] public float roomLF;
            /// <summary>time in seconds for the reverb to decay by 60 decibels</summary>
            [Range(0.1f, 20f), Tooltip("Time in seconds for the reverb to decay by 60 dB")] public float decayTime;
            /// <summary>high-frequency decay time relative to <see cref="decayTime"/></summary>
            [Range(0.1f, 2f), Tooltip("High-frequency decay time relative to Decay Time")] public float decayHFRatio;
            /// <summary>level of early reflections relative to <see cref="room"/> in millibels</summary>
            [Range(-10000f, 1000f), Tooltip("Level of early reflections relative to Room, in millibels")] public float reflectionsLevel;
            /// <summary>delay before early reflections in seconds</summary>
            [Range(0f, 0.3f), Tooltip("Delay before early reflections, in seconds")] public float reflectionsDelay;
            /// <summary>level of late reverberation relative to <see cref="room"/> in millibels</summary>
            [Range(-10000f, 2000f), Tooltip("Level of late reverberation relative to Room, in millibels")] public float reverbLevel;
            /// <summary>delay before late reverberation in seconds</summary>
            [Range(0f, 0.1f), Tooltip("Delay before late reverberation, in seconds")] public float reverbDelay;
            /// <summary>how evenly the reverb is spread over time as a percentage</summary>
            [Range(0f, 100f), Tooltip("How evenly the reverb is spread over time, as a percentage")] public float diffusion;
            /// <summary>modal density of the reverb tail as a percentage</summary>
            [Range(0f, 100f), Tooltip("Modal density of the reverb tail, as a percentage")] public float density;
            /// <summary>reference frequency in hertz used by <see cref="roomHF"/> and <see cref="decayHFRatio"/></summary>
            [Range(20f, 20000f), Tooltip("Reference frequency in hertz used by Room HF and Decay HF Ratio")] public float hfReference;
            /// <summary>reference frequency in hertz used by <see cref="roomLF"/></summary>
            [Range(20f, 1000f), Tooltip("Reference frequency in hertz used by Room LF")] public float lfReference;

            /// <summary>gets the standard reverb parameters</summary>
            public static EffectData Default => new()
            {
                preset = AudioReverbPreset.User,
                room = -1000f,
                roomHF = -100f,
                decayTime = 1.49f,
                decayHFRatio = 0.83f,
                reflectionsLevel = -2602f,
                reflectionsDelay = 0.007f,
                reverbLevel = 200f,
                reverbDelay = 0.011f,
                diffusion = 100f,
                density = 100f,
                hfReference = 5000f,
                lfReference = 250f
            };
        }

        [SerializeField, Tooltip("Parameters applied by this reverb effect")]
        internal EffectData data = EffectData.Default;

        /// <summary>gets the parameters applied by this effect</summary>
        public EffectData Data => data;

        /// <inheritdoc />
        public override void Apply(AudioEmitterBase target)
        {
            var filter = GetOrAddComponent<AudioReverbFilter>(target);
            filter.reverbPreset = data.preset;

            if (data.preset == AudioReverbPreset.User)
            {
                filter.dryLevel = data.dryLevel;
                filter.room = data.room;
                filter.roomHF = data.roomHF;
                filter.roomLF = data.roomLF;
                filter.decayTime = data.decayTime;
                filter.decayHFRatio = data.decayHFRatio;
                filter.reflectionsLevel = data.reflectionsLevel;
                filter.reflectionsDelay = data.reflectionsDelay;
                filter.reverbLevel = data.reverbLevel;
                filter.reverbDelay = data.reverbDelay;
                filter.diffusion = data.diffusion;
                filter.density = data.density;
                filter.hfReference = data.hfReference;
                filter.lfReference = data.lfReference;
            }

            filter.enabled = true;
        }

        /// <inheritdoc />
        public override void Remove(AudioEmitterBase target)
        {
            DisableComponent<AudioReverbFilter>(target);
        }
    }
}
