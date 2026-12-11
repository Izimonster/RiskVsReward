using Febucci.DialogueSounds.Effects;
using Febucci.DialogueSounds.Settings;
using System.Collections.Generic;
using UnityEngine;

namespace Febucci.DialogueSounds.Emitters
{
    /// <summary>
    /// plays dialogue sounds through an <see cref="AudioSource"/>
    /// </summary>
    /// <remarks>attach this component and an <see cref="AudioSource"/> to the emitter prefab</remarks>
    public class AudioSourceEmitter : AudioEmitterBase
    {

        AudioSource emitter;
        readonly List<AudioEffectBaseScriptable> appliedEffects = new();
        volatile float amplification = 1f;

        private void Awake()
        {
            EnsureInitialized();
        }

        void EnsureInitialized()
        {
            if (emitter != null)
                return;

            if (!gameObject.TryGetComponent(out emitter))
                throw new System.NullReferenceException("Emitter prefab is missing the AudioSource component");
        }

        /// <summary>
        /// starts playing an audio clip through the underlying <see cref="AudioSource"/>
        /// </summary>
        /// <param name="clip">the Unity audio clip to play</param>
        public override void Play(AudioClip clip)
        {
            EnsureInitialized();
            emitter.clip = clip;
            emitter.Play();
        }


        /// <summary>
        /// checks whether the underlying <see cref="AudioSource"/> is currently playing
        /// </summary>
        /// <returns><see langword="true"/> while audio is playing</returns>
        public override bool IsPlaying()
        {
            EnsureInitialized();
            return emitter.isPlaying;
        }


        /// <inheritdoc />
        protected override void ResetEmitter()
        {
            emitter.volume = 1;
            emitter.pitch = 1;
            amplification = 1f;
        }

        /// <summary>
        /// applies playback settings to the underlying <see cref="AudioSource"/>
        /// </summary>
        /// <param name="settings">the settings to apply, or <see langword="null"/> to restore defaults</param>
        public override void ApplySettings(PlaySettings? settings)
        {
            EnsureInitialized();
            ClearAppliedEffects();
            ResetEmitter();

            if (!settings.HasValue)
                return;

            var data = settings.Value.ResolveRandomValues();
            float volume = AudioValueUtils.DecibelsToPercent(data.volumeDecibels) / 100f;
            emitter.volume = Mathf.Min(1f, volume);
            amplification = Mathf.Max(1f, volume);
            emitter.pitch = AudioValueUtils.SemitonesToPitchMultiplier(data.pitchSemitones);
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            float gain = amplification;
            if (gain == 1f)
                return;

            for (int index = 0; index < data.Length; index++)
                data[index] *= gain;
        }

        /// <summary>
        /// replaces the emitter's active effects with the supplied effects
        /// </summary>
        /// <param name="effects">the effects to apply in order</param>
        public override void ApplyEffects(List<AudioEffectBaseScriptable> effects)
        {
            EnsureInitialized();
            ClearAppliedEffects();

            if (effects == null)
                return;

            foreach (var effect in effects)
            {
                if (effect == null)
                    continue;

                effect.Apply(this);
                appliedEffects.Add(effect);
            }
        }

        void ClearAppliedEffects()
        {
            foreach (var effect in appliedEffects)
            {
                if (effect != null)
                    effect.Remove(this);
            }
            appliedEffects.Clear();
        }
    }
}
