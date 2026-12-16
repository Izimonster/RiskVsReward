namespace Febucci.DialogueSounds.Effects
{
    /// <summary>
    /// provides audio effects to players and emitters
    /// </summary>
    public interface IAudioEffectsProvider
    {
        /// <summary>
        /// gets the audio effects supplied by this provider
        /// </summary>
        /// <returns>the supplied audio effects</returns>
        public AudioEffects GetEffects();
    }
}
