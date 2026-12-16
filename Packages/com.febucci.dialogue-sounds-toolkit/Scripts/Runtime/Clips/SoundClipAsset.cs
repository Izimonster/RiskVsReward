using UnityEngine;

namespace Febucci.DialogueSounds.SoundClips
{
    /// <summary>
    /// stores a reusable sound clip as a Unity asset
    /// </summary>
    [Icon((DialogueSoundsToolkitMetadata.PackageAssetsRoot + "/Scripts/Editor/Icons/SoundClip.png"))]
    [CreateAssetMenu(
        fileName = "SoundClip",
        menuName = "Dialogue Sounds/Sound Clip")]
    public sealed class SoundClipAsset : ScriptableObject, ISoundClipProvider
    {

        [SerializeReference, Tooltip("Reusable Sound Clip stored in this asset")]
        internal SoundClip clip = new ParallelSoundClip();

        /// <inheritdoc />
        public SoundClip GetClip() => clip;
    }
}
