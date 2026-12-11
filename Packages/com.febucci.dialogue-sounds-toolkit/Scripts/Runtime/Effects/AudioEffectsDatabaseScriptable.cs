using UnityEngine;

namespace Febucci.DialogueSounds.Effects
{
    /// <summary>
    /// stores reusable audio effects as a Unity asset
    /// </summary>
    [Icon((DialogueSoundsToolkitMetadata.PackageAssetsRoot + "/Scripts/Editor/Icons/EffectsDatabase.png"))]
    [CreateAssetMenu(
        fileName = "EffectsDatabase",
        menuName = "Dialogue Sounds/Effects/AudioEffectsDatabaseScriptable")]
    public class AudioEffectsDatabaseScriptable :
        ScriptableObject,
        IAudioEffectsProvider
    {

        [SerializeField, Tooltip("Reusable ordered list of audio effects supplied wherever this asset is referenced")]
        internal AudioEffects data = AudioEffects.Default;

        /// <summary>
        /// gets the audio effects stored in this asset
        /// </summary>
        /// <returns>the stored audio effects</returns>
        public AudioEffects GetEffects() => data;
    }
}
