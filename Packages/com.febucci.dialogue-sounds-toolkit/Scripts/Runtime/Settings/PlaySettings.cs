using System;
using UnityEngine;

namespace Febucci.DialogueSounds.Settings
{
    /// <summary>
    /// controls the volume, pitch, and timing of sound clip playback
    /// </summary>
    [Serializable]
    public struct PlaySettings
    {

        [Tooltip("Uses a random value from the Volume Range on each play")]
        public bool useRandomVolumeRange;

        /// <summary>volume in dB, where -80 is silent and 0 leaves the source level unchanged</summary>
        [Range(-80f, 10f), Tooltip("Fixed volume in dB. -80 is silent, 0 is unchanged, and positive values amplify")]
        public float volumeDecibels;

        [SerializeField, Range(-80f, 10f), Tooltip("Minimum random volume in dB")]
        internal float _volumeRangeMinDecibels;

        [SerializeField, Range(-80f, 10f), Tooltip("Maximum random volume in dB")]
        internal float _volumeRangeMaxDecibels;

        public float volumeRangeMinDecibels
        {
            get => _volumeRangeMinDecibels;
            set => _volumeRangeMinDecibels = Mathf.Min(value, _volumeRangeMaxDecibels);
        }

        public float volumeRangeMaxDecibels
        {
            get => _volumeRangeMaxDecibels;
            set => _volumeRangeMaxDecibels = Mathf.Max(value, _volumeRangeMinDecibels);
        }

        [Tooltip("Uses a random value from the Pitch Range on each play")]
        public bool useRandomPitchRange;

        /// <summary>pitch shift in semitones, where 0 is the original pitch</summary>
        [Range(-12f, 12f), Tooltip("Fixed pitch shift in semitones")]
        public float pitchSemitones;

        [SerializeField, Range(-12f, 12f), Tooltip("Minimum random pitch shift in semitones")]
        internal float _pitchRangeMinSemitones;

        [SerializeField, Range(-12f, 12f), Tooltip("Maximum random pitch shift in semitones")]
        internal float _pitchRangeMaxSemitones;

        public float pitchRangeMinSemitones
        {
            get => _pitchRangeMinSemitones;
            set => _pitchRangeMinSemitones = Mathf.Min(value, _pitchRangeMaxSemitones);
        }

        public float pitchRangeMaxSemitones
        {
            get => _pitchRangeMaxSemitones;
            set => _pitchRangeMaxSemitones = Mathf.Max(value, _pitchRangeMinSemitones);
        }

        /// <summary>keeps a sound clip reference busy until its audio finishes</summary>
        [Tooltip("Keeps the Sound Clip busy until its audio finishes")]
        public bool skipIfRunning;

        /// <summary>keeps a sound clip reference busy for <see cref="cooldown"/> seconds</summary>
        [Tooltip("Keeps the Sound Clip busy for Cooldown after playback finishes or starts")]
        public bool cooldownPeriod;

        /// <summary>sets how long a sound clip reference remains busy when cooldown is enabled</summary>
        [Range(0f, 1f), Tooltip("Seconds the Sound Clip remains busy when Cooldown Period is enabled")]
        public float cooldown;

        public static PlaySettings Default => new()
        {
            volumeDecibels = 0f,
            _volumeRangeMinDecibels = AudioValueUtils.PercentToDecibels(90f),
            _volumeRangeMaxDecibels = 0f,
            pitchSemitones = 0f,
            _pitchRangeMinSemitones = AudioValueUtils.PitchMultiplierToSemitones(0.95f),
            _pitchRangeMaxSemitones = AudioValueUtils.PitchMultiplierToSemitones(1.05f),
            cooldown = 0f
        };

        /// <summary>samples each enabled range once and returns fixed playback values</summary>
        public PlaySettings ResolveRandomValues()
        {
            var resolved = this;
            if (useRandomVolumeRange)
                resolved.volumeDecibels = UnityEngine.Random.Range(volumeRangeMinDecibels, volumeRangeMaxDecibels);
            if (useRandomPitchRange)
                resolved.pitchSemitones = UnityEngine.Random.Range(pitchRangeMinSemitones, pitchRangeMaxSemitones);

            resolved.useRandomVolumeRange = false;
            resolved.useRandomPitchRange = false;
            return resolved;
        }

        /// <summary>samples local and inherited ranges and combines their playback values</summary>
        public PlaySettings Combine(PlaySettings other)
        {
            var combined = ResolveRandomValues();
            var inherited = other.ResolveRandomValues();
            combined.volumeDecibels += inherited.volumeDecibels;
            combined.pitchSemitones += inherited.pitchSemitones;
            combined.skipIfRunning |= inherited.skipIfRunning;
            combined.cooldownPeriod |= inherited.cooldownPeriod;
            combined.cooldown += inherited.cooldown;
            return combined;
        }
    }
}
