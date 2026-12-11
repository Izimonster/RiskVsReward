using Febucci.DialogueSounds.Effects;
using Febucci.DialogueSounds.SoundClips;
using Febucci.DialogueSounds.Settings;
using System.Collections.Generic;

namespace Febucci.DialogueSounds.Players
{
    /// <summary>
    /// carries the player services and resolved options used by a sound clip
    /// </summary>
    public struct PlayerContext
    {
        DialogueSoundPlayer player;
        /// <summary>gets the player handling this playback</summary>
        public DialogueSoundPlayer Player { get { return player; } }

        PlaySettings settings;
        /// <summary>gets the resolved playback settings</summary>
        public PlaySettings Settings { get { return settings; } }

        List<AudioEffectBaseScriptable> effects;
        /// <summary>gets the audio effects applied to the next emitter</summary>
        public List<AudioEffectBaseScriptable> Effects { get { return effects; } }

        SoundClipPlaybackState clipState;
        /// <summary>gets the per-player sound clip state</summary>
        public SoundClipPlaybackState ClipState { get { return clipState; } }

        /// <summary>
        /// creates a player context
        /// </summary>
        /// <param name="player">the player handling playback</param>
        /// <param name="settings">the resolved playback settings</param>
        /// <param name="effects">the audio effects applied to the next emitter</param>
        /// <param name="clipState">the per-player sound clip state</param>
        public PlayerContext(
            DialogueSoundPlayer player,
            PlaySettings settings,
            List<AudioEffectBaseScriptable> effects,
            SoundClipPlaybackState clipState)
        {
            this.player = player;
            this.settings = settings;
            this.effects = effects;
            this.clipState = clipState;
        }

        /// <summary>
        /// creates a copy with different playback settings
        /// </summary>
        /// <param name="settings">the replacement settings</param>
        /// <returns>a context containing the replacement settings</returns>
        public PlayerContext WithSettings(PlaySettings settings)
        {
            return new PlayerContext(Player, settings, Effects, ClipState);
        }

        /// <summary>
        /// replaces the playback settings and audio effects
        /// </summary>
        /// <param name="settings">the replacement settings</param>
        /// <param name="effects">the replacement effects</param>
        public void Update(PlaySettings settings, List<AudioEffectBaseScriptable> effects)
        {
            this.settings = settings;
            this.effects = effects;
        }

        /// <summary>
        /// replaces the playback settings
        /// </summary>
        /// <param name="settings">the replacement settings</param>
        public void UpdateSettings(PlaySettings settings) => this.settings = settings;

        /// <summary>
        /// replaces the audio effects
        /// </summary>
        /// <param name="effects">the replacement effects</param>
        public void UpdateEffects(List<AudioEffectBaseScriptable> effects) => this.effects = effects;
    }
}
