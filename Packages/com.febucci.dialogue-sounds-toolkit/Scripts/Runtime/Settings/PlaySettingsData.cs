using System;
using UnityEngine;

namespace Febucci.DialogueSounds.Settings
{
    /// <summary>
    /// selects between shared and locally bound playback settings
    /// </summary>
    [Serializable]
    public struct PlaySettingsData : ISettingsProvider
    {

        [SerializeField, Tooltip("Optional PlaySettingsBaseScriptable asset. When assigned, it replaces the local Bound settings")]
        internal PlaySettingsBaseScriptable sharedSettings;

        [SerializeField, Tooltip("Local playback settings used when Shared Settings is not assigned")]
        internal PlaySettings bound;

        /// <summary>
        /// gets data configured with the standard locally bound settings
        /// </summary>
        public static PlaySettingsData Default => new()
        {
            sharedSettings = null,
            bound = PlaySettings.Default
        };

        /// <summary>
        /// gets either the locally bound settings or the assigned shared settings
        /// </summary>
        /// <returns>the selected playback settings</returns>
        public readonly PlaySettings GetSettings()
        {
            return sharedSettings != null ? sharedSettings.GetSettings() : bound;
        }
    }
}
