using Febucci.DialogueSounds.Effects;
using Febucci.DialogueSounds.Players;
using Febucci.DialogueSounds.Settings;
using System.Collections.Generic;
using UnityEngine;

namespace Febucci.DialogueSounds.Emitters
{
    /// <summary>
    /// base component for audio emitters managed by a dialogue sound player
    /// </summary>
    /// <remarks>
    /// emitter prefabs assigned to <see cref="DialogueSoundPlayer"/> must contain a
    /// component derived from this class
    /// </remarks>
    abstract public class AudioEmitterBase : MonoBehaviour
    {
        /// <summary>
        /// starts playing an audio clip through this emitter
        /// </summary>
        /// <param name="clip">the Unity audio clip to play</param>
        public abstract void Play(AudioClip clip);

        /// <summary>
        /// checks whether this emitter is currently playing audio
        /// </summary>
        /// <returns><see langword="true"/> while audio is playing</returns>
        public abstract bool IsPlaying();

        /// <summary>
        /// applies playback settings to this emitter
        /// </summary>
        /// <param name="settings">the settings to apply, or <see langword="null"/> to restore defaults</param>
        public abstract void ApplySettings(PlaySettings? settings);

        /// <summary>
        /// replaces the emitter's active effects with the supplied effects
        /// </summary>
        /// <param name="effects">the effects to apply in order</param>
        public abstract void ApplyEffects(List<AudioEffectBaseScriptable> effects);

        /// <summary>
        /// restores emitter settings before the next playback
        /// </summary>
        protected abstract void ResetEmitter();
    }
}
