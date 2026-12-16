namespace Febucci.DialogueSounds.SoundClips
{
    /// <summary>
    /// provides a sound clip to players and other clip containers
    /// </summary>
    public interface ISoundClipProvider
    {
        /// <summary>
        /// gets the sound clip supplied by this provider
        /// </summary>
        /// <returns>the supplied sound clip</returns>
        SoundClip GetClip();
    }
}
