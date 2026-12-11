using Febucci.DialogueSounds.Players;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Febucci.DialogueSounds.SoundClips
{
    /// <summary>
    /// base class for sound clips that contain other sound clips
    /// </summary>
    [Serializable]
    public abstract class MultiSoundClip : SoundClip
    {

        /// <summary>
        /// child sound clips processed by this multi-clip
        /// </summary>
        [SerializeField, Tooltip("Child Sound Clips processed by this multi-clip")]
        protected internal List<SoundClipReference> clips = new();

        /// <summary>
        /// gets the child sound clips in their configured order
        /// </summary>
        public IReadOnlyList<SoundClipReference> Clips => clips;

        /// <summary>
        /// checks that the clip has children with valid playback graphs
        /// </summary>
        /// <param name="context">the current player context</param>
        /// <returns><see langword="true"/> when every child can be considered for playback</returns>
        protected bool HasPlayableChildren(PlayerContext context)
        {
            if (clips == null || clips.Count == 0)
                return false;

            foreach (var clipData in clips)
            {
                if (clipData == null ||
                    (clipData.SharedClip != null &&
                     !context.ClipState.CanUse(clipData.SharedClip.GetClip())))
                    return false;
            }

            return true;
        }
    }
}
