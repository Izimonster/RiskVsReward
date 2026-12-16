using Febucci.DialogueSounds.Effects;
using Febucci.DialogueSounds.Players;
using Febucci.DialogueSounds.Settings;
using Febucci.DialogueSounds.SoundClips;
using System;

namespace Febucci.DialogueSounds.Conditions
{
    /// <summary>
    /// describes how a character condition affects sound playback
    /// </summary>
    [Serializable]
    public readonly struct CharacterConditionResult : IConditionResult
    {
        /// <inheritdoc />
        public bool CanPlaySound { get; }

        /// <summary>
        /// gets whether <see cref="AlternativeClip"/> replaces the player's configured clip
        /// </summary>
        public bool ShouldPlayAlternativeClip { get; }

        /// <summary>
        /// gets whether <see cref="CustomSettings"/> replaces the current context settings
        /// </summary>
        public bool ShouldApplyCustomSettings { get; }

        /// <summary>
        /// gets whether <see cref="CustomEffects"/> replaces the current context effects
        /// </summary>
        public bool ShouldApplyCustomEffects { get; }

        /// <summary>
        /// gets the sound clip selected when alternative playback is enabled
        /// </summary>
        public SoundClipData AlternativeClip { get; }

        /// <summary>
        /// gets the settings applied when custom settings are enabled
        /// </summary>
        public PlaySettings CustomSettings { get; }

        /// <summary>
        /// gets the effects applied when custom effects are enabled
        /// </summary>
        public AudioEffects CustomEffects { get; }

        /// <summary>
        /// creates a character condition result
        /// </summary>
        /// <param name="canPlaySound">whether character processing may continue to sound playback</param>
        /// <param name="shouldPlayAlternativeClip">whether to select <paramref name="alternativeClip"/></param>
        /// <param name="shouldApplyCustomSettings">whether to apply <paramref name="customSettings"/></param>
        /// <param name="shouldApplyCustomEffects">whether to apply <paramref name="customEffects"/></param>
        /// <param name="alternativeClip">the sound clip selected for alternative playback</param>
        /// <param name="customSettings">the replacement playback settings</param>
        /// <param name="customEffects">the replacement audio effects</param>
        public CharacterConditionResult(
            bool canPlaySound, 
            bool shouldPlayAlternativeClip = false, 
            bool shouldApplyCustomSettings = false, 
            bool shouldApplyCustomEffects = false,
            SoundClipData alternativeClip = null,
            PlaySettings customSettings = new PlaySettings(),
            AudioEffects customEffects = new AudioEffects())
        {
            this.CanPlaySound = canPlaySound;
            this.ShouldPlayAlternativeClip = shouldPlayAlternativeClip;
            this.ShouldApplyCustomSettings = shouldApplyCustomSettings;
            this.ShouldApplyCustomEffects = shouldApplyCustomEffects;
            this.AlternativeClip = alternativeClip;
            this.CustomSettings = customSettings;
            this.CustomEffects = customEffects;
        }

        /// <inheritdoc />
        public void ApplyTo(ref PlayerContext context)
        {
            if (ShouldApplyCustomSettings)
            {
                context.UpdateSettings(CustomSettings);
            }

            if (ShouldApplyCustomEffects)
            {
                context.UpdateEffects(CustomEffects.Effects);
            }
        }
    }
}
