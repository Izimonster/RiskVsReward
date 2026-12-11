using System;
using UnityEngine;

namespace Febucci.DialogueSounds.SoundClips
{
    /// <summary>
    /// selects between a shared sound clip asset and a locally bound sound clip
    /// this is used mainly for having dynamic inspector interface
    /// </summary>
    [Serializable]
    public sealed class SoundClipData : ISoundClipProvider
    {

        [SerializeField, Tooltip("Optional shared Sound Clip asset")]
        internal SoundClipAsset sharedClip;

        [SerializeReference, Tooltip("Local Sound Clip used when no Shared Clip is assigned")]
        internal SoundClip bound = new ParallelSoundClip();

        /// <summary>
        /// gets the shared sound clip asset when one is assigned
        /// </summary>
        public SoundClipAsset SharedClip => sharedClip;

        /// <summary>
        /// gets the locally bound sound clip
        /// </summary>
        public SoundClip BoundClip => bound;

        /// <summary>
        /// gets data with a locally bound parallel sound clip
        /// </summary>
        public static SoundClipData Default => new();

        /// <summary>
        /// creates data that uses a shared sound clip asset
        /// </summary>
        /// <param name="clip">the shared asset to use</param>
        /// <returns>sound clip data bound to <paramref name="clip"/></returns>
        public static SoundClipData FromShared(SoundClipAsset clip)
        {
            return new SoundClipData
            {
                sharedClip = clip
            };
        }

        /// <inheritdoc />
        public SoundClip GetClip()
        {
            return sharedClip != null ? sharedClip.GetClip() : bound;
        }
    }
}
