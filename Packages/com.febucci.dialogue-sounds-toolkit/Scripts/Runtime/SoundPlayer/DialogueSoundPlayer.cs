using Febucci.DialogueSounds.Conditions;
using Febucci.DialogueSounds.Effects;
using Febucci.DialogueSounds.Emitters;
using Febucci.DialogueSounds.Settings;
using Febucci.DialogueSounds.SoundClips;
using System.Collections.Generic;
using UnityEngine;

namespace Febucci.DialogueSounds.Players
{
    /// <summary>
    /// plays dialogue sounds from direct calls or character-by-character text events
    /// </summary>
    /// <remarks>
    /// assign an emitter prefab containing an <see cref="AudioEmitterBase"/> component,
    /// then call <see cref="Play()"/> or <see cref="Play(char)"/>
    /// </remarks>
    [Icon((DialogueSoundsToolkitMetadata.PackageAssetsRoot + "/Scripts/Editor/Icons/DialogueSoundPlayer.png"))]
    public class DialogueSoundPlayer : MonoBehaviour
    {
        const string MissingClipWarning = "[Dialogue Sound Player] Clip not set. Skipping sound play.";

        [SerializeField, Tooltip("Sound Clip played when Play is called")]
        internal SoundClipData clip = SoundClipData.Default;

        [SerializeField, Tooltip("Prefab spawned for audio playback. It must contain an AudioEmitterBase component")]
        internal GameObject emitterPrefab;

        [SerializeField, Range(1, 100), Tooltip("Number of Play calls between sounds. Use 1 to play on every call")]
        internal int waitCharsToPlayNextSound = 1;

        [SerializeField, Tooltip("Skip playback for whitespace characters excluding escape characters")]
        internal bool skipSpaces;

        [SerializeField, Tooltip("Skip playback for escape characters such as new lines and tabs")]
        internal bool skipEscapeCharacters;

        [SerializeField, Tooltip("Skip playback for punctuation characters")]
        internal bool skipPunctuation;

        [SerializeField, Tooltip("Character conditions evaluated in list order")]
        internal CharacterConditionsData conditions = CharacterConditionsData.Default;

        [SerializeField, Tooltip("Playback settings combined with the settings of the selected Sound Clip")]
        internal PlaySettingsData settings = PlaySettingsData.Default;

        [SerializeField, Tooltip("Audio effects applied to every sound emitted by this player, in list order")]
        internal AudioEffectsData effects = AudioEffectsData.Default;

        List<AudioEmitterBase> availableEmitters;
        List<AudioEmitterBase> busyEmitters;
        int wait = 0;
        bool initialized = false;
        PlayerContext context;
        readonly SoundClipPlaybackState clipState = new();

        /// <summary>
        /// gets or sets the sound clip used by this player
        /// </summary>
        /// <remarks>changing the clip during play clears its cached playback state</remarks>
        public SoundClipData Clip
        {
            get => clip;
            set
            {
                clip = value;

                if (Application.isPlaying)
                    clipState.Reset();
            }
        }


        #region Initialization
        private void Awake()
        {
            // this prevents persistent busy state between play sessions
            if (clip?.GetClip() == null)
            {
                Debug.LogWarning(MissingClipWarning);
                return;
            }
            clipState.Reset();
        }


        void InitializeOnce()
        {
            if (initialized) return;

            initialized = true;

            availableEmitters = new();
            busyEmitters = new();

            context = new PlayerContext(
                this,
                settings.GetSettings(),
                effects.GetEffects().Effects,
                clipState
            );
        }
        #endregion


        void ProgressWait() =>
            wait = (wait + 1) % Mathf.Max(1, waitCharsToPlayNextSound);

        bool TryGetClipForPlayback(out SoundClip resolvedClip)
        {
            InitializeOnce();
            resolvedClip = clip?.GetClip();
            if (resolvedClip != null)
                return true;

            Debug.LogWarning(MissingClipWarning);
            return false;
        }

        void UpdateContext()
        {
            context.Update(
                settings.GetSettings(),
                effects.GetEffects().Effects);
        }


        /// <summary>
        /// plays the configured sound clip using this player's settings and effects
        /// </summary>
        public void Play()
        {
            if (!TryGetClipForPlayback(out var resolvedClip))
                return;

            if (wait == 0)
            {
                // we need to update the context every time in case player's settings changes over time
                UpdateContext();
                resolvedClip.Play(context);
            }
            ProgressWait();
        }



        /// <summary>
        /// processes one character and evaluates configured conditions on its playback slot
        /// </summary>
        /// <param name="character">the character emitted by the dialogue system</param>
        public void Play(char character)
        {
            if (!TryGetClipForPlayback(out var resolvedClip))
                return;

            var isPlaybackSlot = wait == 0;
            ProgressWait();

            if (!isPlaybackSlot)
                return;

            if (ShouldSkip(character))
                return;

            UpdateContext();

            var selectedClip = resolvedClip;
            CharacterConditionResult? previousResult = null;

            foreach (var condition in conditions.GetConditions().Conditions)
            {
                if (condition == null)
                    continue;

                var result = condition.Evaluate(character, previousResult);
                if (!result.CanPlaySound)
                    return;

                if (result.ShouldPlayAlternativeClip)
                    selectedClip = result.AlternativeClip?.GetClip();

                result.ApplyTo(ref context);
                previousResult = result;
            }

            if (selectedClip == null)
            {
                Debug.LogWarning(MissingClipWarning);
                return;
            }

            selectedClip.Play(context);
        }


        bool ShouldSkip(char character) =>
            skipSpaces && TextUtils.IsCharSpace(character) ||
            skipEscapeCharacters && TextUtils.IsCharEscape(character) ||
            skipPunctuation && TextUtils.IsCharPunctuation(character);


        #region Emitter
        AudioEmitterBase AddNewEmitter()
        {
            // spawn new emitter gameobject from prefab
            var obj = Instantiate(emitterPrefab, transform.position, Quaternion.identity, transform);
            obj.hideFlags = HideFlags.HideAndDontSave;

            var emitter = obj.GetComponent<AudioEmitterBase>();

            // add emitter to available list
            availableEmitters.Add(emitter);
            return emitter;
        }


        /// <summary>
        /// gets an available audio emitter and marks it as busy
        /// </summary>
        /// <returns>a pooled emitter, or a newly created emitter when the pool is empty</returns>
        public AudioEmitterBase GetAvailableEmitter()
        {
            AudioEmitterBase emitter;
            UpdateBusySources();

            if (availableEmitters.Count > 0)
            {
                emitter = availableEmitters[availableEmitters.Count - 1];
                availableEmitters.Remove(emitter);
            }
            else
            {
                emitter = AddNewEmitter();
            }

            SetSourceBusy(emitter);
            return emitter;
        }
        #endregion


        #region Update
        /// <summary>
        /// returns an emitter to the available pool
        /// </summary>
        /// <param name="emitter">the emitter that finished playback</param>
        public void SetSourceAvailable(AudioEmitterBase emitter)
        {
            if (busyEmitters.Contains(emitter))
                busyEmitters.Remove(emitter);
            availableEmitters.Add(emitter);
        }


        void SetSourceBusy(AudioEmitterBase emitter)
        {
            if (availableEmitters.Contains(emitter))
                availableEmitters.Remove(emitter);
            busyEmitters.Add(emitter);
        }


        void UpdateBusySources()
        {
            // skip if no emitter is busy
            var toRemove = new List<AudioEmitterBase>();

            // check each frame if a busy emitter finished its audio
            foreach (var emitter in busyEmitters)
            {
                if (emitter.IsPlaying())
                    continue;

                toRemove.Add(emitter);
            }

            foreach (var emitter in toRemove)
                SetSourceAvailable(emitter);
        }
        #endregion
    }
}
