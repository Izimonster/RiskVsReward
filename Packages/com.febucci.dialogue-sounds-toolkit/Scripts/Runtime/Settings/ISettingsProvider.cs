using UnityEngine;

namespace Febucci.DialogueSounds.Settings
{
    /// <summary>
    /// provides playback settings to players and sound clips
    /// </summary>
    public interface ISettingsProvider
    {
        /// <summary>
        /// gets the playback settings supplied by this provider
        /// </summary>
        /// <returns>the supplied playback settings</returns>
        public PlaySettings GetSettings();
    }
}
