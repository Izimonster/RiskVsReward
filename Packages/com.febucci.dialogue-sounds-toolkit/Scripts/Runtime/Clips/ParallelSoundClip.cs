using Febucci.DialogueSounds.Players;
using System;

namespace Febucci.DialogueSounds.SoundClips
{
    /// <summary>
    /// plays all child sound clips together
    /// </summary>
    [Serializable]
    public sealed class ParallelSoundClip : MultiSoundClip
    {
        /// <inheritdoc />
        protected override void PlayImmediate(PlayerContext context)
        {
            foreach (var clipData in clips)
                clipData?.Play(context);
        }

        /// <inheritdoc />
        public override bool CanPlay(PlayerContext context)
        {
            if (!HasPlayableChildren(context))
                return false;

            foreach (var clipData in clips)
            {
                if (clipData == null || !clipData.CanPlay(context))
                    return false;
            }

            return true;
        }
    }
}
