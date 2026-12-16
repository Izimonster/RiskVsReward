using Febucci.DialogueSounds.Players;
using Febucci.DialogueSounds.Settings;
using System;
using System.Collections;
using UnityEngine;

namespace Febucci.DialogueSounds.SoundClips
{
    /// <summary>
    /// defines reusable playback behavior for a dialogue sound
    /// </summary>
    /// <remarks>
    /// <para>
    /// derive from this class to create a sound clip that participates in delayed
    /// playback, nested settings, and graph validation
    /// </para>
    /// <para>
    /// implement <see cref="PlayImmediate"/> for playback and
    /// <see cref="CanPlay"/> for availability checks
    /// </para>
    /// </remarks>
    [Serializable]
    public abstract class SoundClip
    {

        [SerializeField, Tooltip("Local playback settings of this Sound Clip")]
        internal PlaySettingsData settings = PlaySettingsData.Default;

        /// <summary>
        /// plays this clip with settings resolved from the supplied context
        /// </summary>
        /// <param name="context">the player, settings, effects, and playback state used by this clip</param>
        /// <param name="delay">seconds to wait after reserving playback</param>
        public void Play(PlayerContext context, float delay = 0f)
        {
            if (!context.ClipState.CanUse(this) || !CanPlay(context))
                return;

            var resolvedContext = context.WithSettings(
                ResolveSettings(context.Settings));

            if (delay <= 0f)
            {
                PlayImmediate(resolvedContext);
                return;
            }

            context.Player.StartCoroutine(PlayAfterDelay(resolvedContext, delay));
        }

        IEnumerator PlayAfterDelay(PlayerContext context, float delay)
        {
            yield return new WaitForSeconds(delay);
            PlayImmediate(context);
        }

        /// <summary>
        /// starts this clip's playback after the requested delay
        /// </summary>
        /// <param name="context">the context with this clip's resolved settings</param>
        protected abstract void PlayImmediate(PlayerContext context);

        /// <summary>
        /// combines this clip's settings with settings inherited from its parent
        /// </summary>
        /// <param name="parentSettings">the optional settings inherited from a parent clip or player</param>
        /// <returns>the settings used to play this clip</returns>
        protected virtual PlaySettings ResolveSettings(PlaySettings? parentSettings)
        {
            var localSettings = settings.GetSettings();

            return parentSettings == null
                ? localSettings.ResolveRandomValues()
                : localSettings.Combine(parentSettings.Value);
        }

        /// <summary>
        /// gets the settings used to play this clip
        /// </summary>
        /// <param name="parentSettings">the optional settings inherited from a parent clip or player</param>
        /// <returns>the resolved playback settings</returns>
        public PlaySettings GetResolvedSettings(PlaySettings? parentSettings = null)
        {
            return ResolveSettings(parentSettings);
        }

        /// <summary>
        /// checks whether this clip can currently play
        /// </summary>
        /// <param name="context">the current player context</param>
        /// <returns><see langword="true"/> when playback can start</returns>
        public abstract bool CanPlay(PlayerContext context);
    }
}
