using System.Collections.Generic;
using UnityEngine;

namespace Febucci.DialogueSounds.SoundClips
{
    /// <summary>
    /// stores per-player state for sound clip playback
    /// </summary>
    /// <remarks>
    /// keep one instance per <see cref="Febucci.DialogueSounds.Players.DialogueSoundPlayer"/> so busy clips,
    /// selection positions, and graph validation do not leak between players
    /// </remarks>
    public sealed class SoundClipPlaybackState
    {

        readonly Dictionary<SoundClipReference, int> busyReferences = new(
            ReferenceEqualityComparer<SoundClipReference>.Instance);
        readonly Dictionary<SelectorSoundClip, int> selectionIndices = new(
            ReferenceEqualityComparer<SelectorSoundClip>.Instance);
        readonly Dictionary<SoundClip, bool> graphValidity = new(
            ReferenceEqualityComparer<SoundClip>.Instance);
        int nextBusyToken;

        /// <summary>
        /// checks whether a sound clip reference is waiting for playback or cooldown to finish
        /// </summary>
        /// <param name="clip">the sound clip reference to check</param>
        /// <returns><see langword="true"/> while the clip is busy</returns>
        public bool IsBusy(SoundClipReference clip)
        {
            return busyReferences.ContainsKey(clip);
        }

        /// <summary>
        /// marks a sound clip reference as busy
        /// </summary>
        /// <param name="clip">the sound clip reference that started playback</param>
        /// <returns>a token that identifies this busy period</returns>
        public int BeginBusy(SoundClipReference clip)
        {
            var token = ++nextBusyToken;
            busyReferences[clip] = token;
            return token;
        }

        /// <summary>
        /// ends a busy period when its token is still current
        /// </summary>
        /// <param name="clip">the sound clip reference whose busy period ended</param>
        /// <param name="token">the token returned by <see cref="BeginBusy"/></param>
        public void EndBusy(SoundClipReference clip, int token)
        {
            if (busyReferences.TryGetValue(clip, out var currentToken) &&
                currentToken == token)
            {
                busyReferences.Remove(clip);
            }
        }

        /// <summary>
        /// gets the last child selected by a selector
        /// </summary>
        /// <param name="clip">the selector to inspect</param>
        /// <returns>the selected child index, or <c>-1</c> before the first selection</returns>
        public int GetSelectionIndex(SelectorSoundClip clip)
        {
            return selectionIndices.TryGetValue(clip, out var index)
                ? index
                : -1;
        }

        /// <summary>
        /// stores the child selected by a selector
        /// </summary>
        /// <param name="clip">the selector whose position is updated</param>
        /// <param name="index">the selected child index</param>
        public void SetSelectionIndex(SelectorSoundClip clip, int index)
        {
            selectionIndices[clip] = index;
        }

        /// <summary>
        /// validates a sound clip graph and caches the result
        /// </summary>
        /// <param name="clip">the root sound clip to validate</param>
        /// <returns><see langword="true"/> when the graph can be used for playback</returns>
        public bool CanUse(SoundClip clip)
        {
            if (!graphValidity.TryGetValue(clip, out var valid))
            {
                valid = SoundClipGraphValidator.TryValidate(clip, out var error);
                graphValidity[clip] = valid;

                if (!valid)
                    Debug.LogWarning($"{"[Dialogue Sounds] "}{error}");
            }

            return valid;
        }

        /// <summary>
        /// clears busy clips, selection positions, and cached graph validation
        /// </summary>
        public void Reset()
        {
            busyReferences.Clear();
            selectionIndices.Clear();
            graphValidity.Clear();
        }
    }
}
