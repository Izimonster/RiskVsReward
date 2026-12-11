using UnityEngine;

namespace Febucci.DialogueSounds.Settings
{
    /// <summary>
    /// stores reusable playback settings as a Unity asset
    /// </summary>
    [Icon((DialogueSoundsToolkitMetadata.PackageAssetsRoot + "/Scripts/Editor/Icons/Settings.png"))]
    [CreateAssetMenu(
        fileName = "Settings",
        menuName = "Dialogue Sounds/Settings/PlaySettingsBaseScriptable")]
    public class PlaySettingsBaseScriptable : ScriptableObject, ISettingsProvider
    {

        [SerializeField, Tooltip("Reusable playback settings supplied wherever this asset is referenced")]
        internal PlaySettings data = PlaySettings.Default;
        /// <summary>
        /// gets the playback settings stored in this asset
        /// </summary>
        /// <returns>the stored playback settings</returns>
        public PlaySettings GetSettings() => data;
    }
}
