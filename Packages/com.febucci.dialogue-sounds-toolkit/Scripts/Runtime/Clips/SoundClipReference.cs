using Febucci.DialogueSounds.Emitters;
using Febucci.DialogueSounds.Players;
using Febucci.DialogueSounds.Settings;
using System;
using System.Collections;
using UnityEngine;

namespace Febucci.DialogueSounds.SoundClips
{
    [Serializable]
    public sealed class SoundClipReference
    {
        public const float MinimumDelaySeconds = 0f;
        public const float MaximumDelaySeconds = 0.5f;

        [SerializeField, Range(MinimumDelaySeconds, MaximumDelaySeconds),
         Tooltip("Seconds before this child starts playing")]
        internal float delay;

        [SerializeField]
        internal AudioClip audioClip;

        [SerializeField]
        internal SoundClipAsset sharedClip;

        [SerializeField]
        internal PlaySettings settings = PlaySettings.Default;

        public float Delay => Mathf.Clamp(
            delay,
            MinimumDelaySeconds,
            MaximumDelaySeconds);
        public AudioClip AudioClip => audioClip;
        public SoundClipAsset SharedClip => sharedClip;

        public PlaySettings GetResolvedSettings(PlaySettings parentSettings)
        {
            return settings.Combine(parentSettings);
        }

        public void Play(PlayerContext context)
        {
            if (!CanPlay(context))
                return;

            var resolvedContext = context.WithSettings(GetResolvedSettings(context.Settings));
            if (sharedClip != null)
            {
                if (Delay <= 0f)
                    sharedClip.GetClip().Play(resolvedContext);
                else
                    context.Player.StartCoroutine(PlaySharedAfterDelay(resolvedContext));
                return;
            }

            var useBusy = resolvedContext.Settings.skipIfRunning || resolvedContext.Settings.cooldownPeriod;
            var busyToken = useBusy ? context.ClipState.BeginBusy(this) : 0;
            if (Delay <= 0f)
                PlayAudio(resolvedContext, busyToken);
            else
                context.Player.StartCoroutine(PlayAudioAfterDelay(resolvedContext, busyToken));
        }

        public bool CanPlay(PlayerContext context)
        {
            if (sharedClip != null)
            {
                var clip = sharedClip.GetClip();
                return clip != null && context.ClipState.CanUse(clip) && clip.CanPlay(context);
            }

            return audioClip != null && !context.ClipState.IsBusy(this);
        }

        IEnumerator PlaySharedAfterDelay(PlayerContext context)
        {
            yield return new WaitForSeconds(Delay);
            sharedClip.GetClip()?.Play(context);
        }

        IEnumerator PlayAudioAfterDelay(PlayerContext context, int busyToken)
        {
            yield return new WaitForSeconds(Delay);
            PlayAudio(context, busyToken);
        }

        void PlayAudio(PlayerContext context, int busyToken)
        {
            var emitter = context.Player.GetAvailableEmitter();
            emitter.ApplySettings(context.Settings);
            emitter.ApplyEffects(context.Effects);
            emitter.Play(audioClip);
            if (busyToken != 0)
                context.Player.StartCoroutine(WaitForFinish(emitter, context.Settings, context.ClipState, busyToken));
        }

        IEnumerator WaitForFinish(
            AudioEmitterBase emitter,
            PlaySettings resolvedSettings,
            SoundClipPlaybackState state,
            int busyToken)
        {
            while (resolvedSettings.skipIfRunning && emitter != null && emitter.IsPlaying())
                yield return null;

            if (resolvedSettings.cooldownPeriod && resolvedSettings.cooldown > 0f)
                yield return new WaitForSeconds(resolvedSettings.cooldown);

            state.EndBusy(this, busyToken);
        }
    }
}
