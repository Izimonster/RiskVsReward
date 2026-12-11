using System.Collections.Generic;

namespace Febucci.DialogueSounds.SoundClips
{
    /// <summary>
    /// validates nested sound clips before playback
    /// </summary>
    public static class SoundClipGraphValidator
    {

        /// <summary>
        /// checks that a sound clip graph is complete and contains no recursive references
        /// </summary>
        /// <param name="root">the root sound clip to validate</param>
        /// <param name="error">a description of the validation failure</param>
        /// <returns><see langword="true"/> when the graph can be used for playback</returns>
        public static bool TryValidate(SoundClip root, out string error)
        {
            if (root == null)
            {
                error = "Sound Clip is missing";
                return false;
            }

            return TryValidate(
                root,
                new HashSet<SoundClip>(
                    ReferenceEqualityComparer<SoundClip>.Instance),
                new HashSet<SoundClip>(
                    ReferenceEqualityComparer<SoundClip>.Instance),
                out error);
        }

        static bool TryValidate(
            SoundClip clip,
            HashSet<SoundClip> visiting,
            HashSet<SoundClip> visited,
            out string error)
        {
            if (visited.Contains(clip))
            {
                error = null;
                return true;
            }

            if (!visiting.Add(clip))
            {
                error = string.Format("{0} contains a recursive reference", clip.GetType().Name);
                return false;
            }

            if (clip is MultiSoundClip multiClip)
            {
                if (multiClip.Clips.Count == 0)
                {
                    error = string.Format("{0} has no child Sound Clips", clip.GetType().Name);
                    visiting.Remove(clip);
                    return false;
                }

                foreach (var childData in multiClip.Clips)
                {
                    if (childData == null ||
                        (childData.AudioClip == null && childData.SharedClip == null))
                    {
                        error = "The graph contains a missing child Sound Clip";
                        visiting.Remove(clip);
                        return false;
                    }

                    if (childData.SharedClip == null)
                        continue;

                    var child = childData.SharedClip.GetClip();
                    if (child == null)
                    {
                        error = "The graph contains a missing shared Sound Clip";
                        visiting.Remove(clip);
                        return false;
                    }

                    if (!TryValidate(child, visiting, visited, out error))
                    {
                        visiting.Remove(clip);
                        return false;
                    }
                }
            }

            visiting.Remove(clip);
            visited.Add(clip);
            error = null;
            return true;
        }
    }
}
