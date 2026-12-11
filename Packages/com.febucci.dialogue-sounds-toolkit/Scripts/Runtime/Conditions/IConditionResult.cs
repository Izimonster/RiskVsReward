using Febucci.DialogueSounds.Players;

namespace Febucci.DialogueSounds.Conditions
{
    /// <summary>
    /// represents the playback decision and context changes produced by a character condition
    /// </summary>
    public interface IConditionResult
    {
        /// <summary>
        /// gets whether character processing may continue to sound playback
        /// </summary>
        public bool CanPlaySound { get; }

        /// <summary>
        /// applies the result's settings and effects to a player context
        /// </summary>
        /// <param name="context">the player context to update</param>
        public void ApplyTo(ref PlayerContext context);
    }
}
