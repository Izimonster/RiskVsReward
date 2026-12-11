using System;
using UnityEngine;

namespace Febucci.DialogueSounds
{
    public static class AudioValueUtils
    {
        /// <summary>converts an amplitude percentage to dB, where 0% is -80 dB</summary>
        public static float PercentToDecibels(float percent)
        {
            if (percent < 0f)
                throw new ArgumentOutOfRangeException(nameof(percent));

            return percent == 0f ? -80f : Mathf.Max(-80f, 20f * Mathf.Log10(percent / 100f));
        }

        /// <summary>converts dB to an amplitude percentage, where -80 dB is silent</summary>
        public static float DecibelsToPercent(float decibels) =>
            decibels <= -80f ? 0f : 100f * Mathf.Pow(10f, decibels / 20f);

        /// <summary>converts a positive AudioSource pitch multiplier to semitones</summary>
        public static float PitchMultiplierToSemitones(float pitchMultiplier)
        {
            if (pitchMultiplier <= 0f)
                throw new ArgumentOutOfRangeException(nameof(pitchMultiplier));

            return 12f * Mathf.Log(pitchMultiplier, 2f);
        }

        /// <summary>converts semitones to a positive AudioSource pitch multiplier</summary>
        public static float SemitonesToPitchMultiplier(float semitones) => Mathf.Pow(2f, semitones / 12f);
    }
}
