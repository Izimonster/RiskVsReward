using Febucci.DialogueSounds.Effects;
using Febucci.DialogueSounds.Emitters;
using Febucci.DialogueSounds.Settings;
using Febucci.DialogueSounds.SoundClips;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using SelectionMode = Febucci.DialogueSounds.SoundClips.SelectionMode;

namespace Febucci.DialogueSounds.Drawers
{
    [InitializeOnLoad]
    public static class DialogueSoundPreviewController
    {
        private const string PreviewObjectName =
            "Dialogue Sounds Toolkit Preview (Editor Only)";
        internal const string AudioMuteWarningText =
            "Preview is disabled because audio is muted in the Game view.";
        private const string PreviewLogPrefix = "[Dialogue Sound Preview] ";
        const double MinimumEmitterLifetime = 0.1d;
        const double MaximumEmitterLifetime = 300d;
        const double EffectTailSeconds = 0.1d;

        sealed class ScheduledClip
        {
            public double playAt;
            public AudioClip clip;
            public PlaySettings settings;
            public double duration;
            public double startedAt = double.NaN;
            public double actualDuration;
        }

        sealed class PreviewEmitter
        {
            public GameObject gameObject;
            public AudioEmitterBase emitter;
            public double endsAt;
            public double destroyAt;
        }

        static readonly List<ScheduledClip> scheduledClips = new();
        static readonly Dictionary<SoundClipReference, List<ScheduledClip>> referenceClips = new();
        static readonly List<PreviewEmitter> activeEmitters = new();
        static readonly Dictionary<SelectorSoundClip, int>
            selectionIndices = new();
        static readonly System.Random random = new();

        static GameObject emitterPrefab;
        static List<AudioEffectBaseScriptable> effects = new();
        static SoundClip currentRoot;
        static ulong nextPreviewId;
        static double firstAudioStartedAt = double.NaN;
        static bool wasAudioMuted;

        internal static ulong CurrentPreviewId { get; private set; }
        internal static float Progress { get; private set; }
        internal static event Action ProgressChanged;
        internal static event Action AudioMuteChanged;
        internal static bool IsAudioMuted => EditorUtility.audioMasterMute;
        internal static bool HasAudioStarted => !double.IsNaN(firstAudioStartedAt);

        public static bool IsPreviewing =>
            scheduledClips.Count > 0 || activeEmitters.Count > 0;

        public static SoundClip CurrentRoot => currentRoot;

        public static event Action StateChanged;

        static DialogueSoundPreviewController()
        {
            CleanupOrphanedPreviewObjects();
            wasAudioMuted = IsAudioMuted;
            EditorApplication.update += Update;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload += Shutdown;
            EditorApplication.quitting += Shutdown;
        }

        public static bool Preview(
            SoundClip clip,
            GameObject previewEmitterPrefab = null,
            PlaySettings? parentSettings = null,
            IEnumerable<AudioEffectBaseScriptable> previewEffects = null)
        {
            return StartPreview(clip, null, previewEmitterPrefab, parentSettings, previewEffects);
        }

        public static bool Preview(SoundClipReference reference, PlaySettings? parentSettings = null)
        {
            return StartPreview(null, reference, null, parentSettings, null);
        }

        static bool StartPreview(
            SoundClip clip,
            SoundClipReference reference,
            GameObject previewEmitterPrefab,
            PlaySettings? parentSettings,
            IEnumerable<AudioEffectBaseScriptable> previewEffects)
        {
            if (IsAudioMuted)
            {
                Debug.LogWarning(PreviewLogPrefix +
                    L10n.Tr(AudioMuteWarningText));
                return false;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                EditorApplication.isCompiling)
            {
                Debug.LogWarning(
                    PreviewLogPrefix + "Preview is only available in Edit Mode.");
                return false;
            }

            if (!(reference == null
                    ? CanPreview(clip, out var validationError)
                    : CanPreview(reference, out validationError)))
            {
                Debug.LogWarning(
                    string.Format(
                        (PreviewLogPrefix + "{0}"),
                        validationError));
                return false;
            }

            StopPlayback(false);
            emitterPrefab = previewEmitterPrefab;
            effects = previewEffects != null
                ? new List<AudioEffectBaseScriptable>(previewEffects)
                : new List<AudioEffectBaseScriptable>();
            currentRoot = clip;
            CurrentPreviewId = ++nextPreviewId;

            var now = EditorApplication.timeSinceStartup;
            if (reference == null)
                Schedule(clip, parentSettings, now,
                    new HashSet<SoundClip>(), new List<SoundClipReference>());
            else
                ScheduleReference(reference, parentSettings ?? PlaySettings.Default, now,
                    new HashSet<SoundClip>(), new List<SoundClipReference> { reference });
            ProcessPreview(now);
            StateChanged?.Invoke();
            return IsPreviewing;
        }

        public static bool CanPreview(
            SoundClip clip,
            out string validationError)
        {
            return ValidateClip(
                clip,
                new HashSet<SoundClip>(),
                new HashSet<SoundClip>(),
                out validationError);
        }

        public static bool CanPreview(SoundClipReference reference, out string validationError)
        {
            if (reference == null ||
                (reference.AudioClip == null && reference.SharedClip == null))
            {
                validationError = "Sound Clip reference has no source.";
                return false;
            }

            if (reference.SharedClip != null)
                return CanPreview(reference.SharedClip.GetClip(), out validationError);

            validationError = null;
            return true;
        }

        public static void Stop()
        {
            StopPlayback(true);
        }

        static void Shutdown()
        {
            EditorApplication.update -= Update;
            Stop();
        }

        internal static bool TryGetReferenceProgress(SoundClipReference reference, out float progress)
        {
            progress = 0f;
            if (reference == null || !referenceClips.TryGetValue(reference, out var clips))
                return false;

            var startedAt = double.PositiveInfinity;
            var endsAt = double.NegativeInfinity;
            foreach (var clip in clips)
            {
                if (!double.IsNaN(clip.startedAt))
                    startedAt = Math.Min(startedAt, clip.startedAt);
                endsAt = Math.Max(endsAt, double.IsNaN(clip.startedAt)
                    ? clip.playAt + clip.duration
                    : clip.startedAt + clip.actualDuration);
            }

            var now = EditorApplication.timeSinceStartup;
            if (double.IsPositiveInfinity(startedAt) || now >= endsAt)
                return false;

            progress = endsAt <= startedAt ? 1f
                : Mathf.Clamp01((float)((now - startedAt) / (endsAt - startedAt)));
            return true;
        }

        static bool ValidateClip(
            SoundClip clip,
            HashSet<SoundClip> visiting,
            HashSet<SoundClip> visited,
            out string error)
        {
            if (clip == null)
            {
                error = "Sound Clip is missing.";
                return false;
            }

            if (visited.Contains(clip))
            {
                error = null;
                return true;
            }

            if (!visiting.Add(clip))
            {
                error = string.Format(
                    "'{0}' contains a recursive reference.",
                    ClipLabel(clip));
                return false;
            }

            switch (clip)
            {
                case MultiSoundClip multiClip:
                    if (multiClip.Clips.Count == 0)
                    {
                        error = string.Format(
                            "'{0}' has no child Sound Clips.",
                            ClipLabel(clip));
                        visiting.Remove(clip);
                        return false;
                    }

                    foreach (var childData in multiClip.Clips)
                    {
                        if (childData == null ||
                            (childData.AudioClip == null && childData.SharedClip == null))
                        {
                            error = string.Format(
                                "'{0}' has a missing child Sound Clip.",
                                ClipLabel(clip));
                            visiting.Remove(clip);
                            return false;
                        }

                        if (childData.SharedClip != null &&
                            !ValidateClip(childData.SharedClip.GetClip(), visiting, visited, out error))
                        {
                            visiting.Remove(clip);
                            return false;
                        }
                    }
                    break;

                default:
                    error =
                        string.Format(
                            "'{0}' does not implement editor preview.",
                            clip.GetType().Name);
                    visiting.Remove(clip);
                    return false;
            }

            visiting.Remove(clip);
            visited.Add(clip);
            error = null;
            return true;
        }

        static void Schedule(
            SoundClip clip,
            PlaySettings? parentSettings,
            double requestedAt,
            HashSet<SoundClip> ancestors,
            List<SoundClipReference> references)
        {
            if (clip == null || !ancestors.Add(clip))
            {
                StopPlayback(true);
                return;
            }

            // resolve the playback plan once
            var settings = clip.GetResolvedSettings(parentSettings);
            switch (clip)
            {
                case SelectorSoundClip selector:
                    var child = selector.Clips[GetNextSelectionIndex(selector)];
                    var selectedReferences = new List<SoundClipReference>(references) { child };
                    ScheduleReference(child, settings, requestedAt,
                        ancestors, selectedReferences);
                    break;

                case ParallelSoundClip parallel:
                    foreach (var childData in parallel.Clips)
                    {
                        var parallelReferences = new List<SoundClipReference>(references) { childData };
                        ScheduleReference(childData, settings, requestedAt,
                            ancestors, parallelReferences);
                    }
                    break;
            }
        }

        static void ScheduleReference(
            SoundClipReference reference,
            PlaySettings parentSettings,
            double requestedAt,
            HashSet<SoundClip> ancestors,
            List<SoundClipReference> references)
        {
            var settings = reference.GetResolvedSettings(parentSettings);
            var playAt = requestedAt + reference.Delay;
            if (reference.SharedClip != null)
            {
                Schedule(reference.SharedClip.GetClip(), settings, playAt,
                    new HashSet<SoundClip>(ancestors), references);
                return;
            }

            var scheduled = new ScheduledClip
            {
                playAt = playAt,
                clip = reference.AudioClip,
                settings = settings,
                duration = GetAudioDuration(reference.AudioClip,
                    Mathf.Min(AudioValueUtils.SemitonesToPitchMultiplier(settings.pitchSemitones), 3f))
            };
            scheduledClips.Add(scheduled);
            foreach (var item in references)
            {
                if (!referenceClips.TryGetValue(item, out var clips))
                {
                    clips = new List<ScheduledClip>();
                    referenceClips.Add(item, clips);
                }
                clips.Add(scheduled);
            }
        }

        static void Update()
        {
            var isAudioMuted = IsAudioMuted;
            if (wasAudioMuted != isAudioMuted)
            {
                wasAudioMuted = isAudioMuted;
                if (isAudioMuted)
                    StopPlayback(true);
                AudioMuteChanged?.Invoke();
            }

            if (!IsPreviewing)
                return;

            if (isAudioMuted || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            {
                StopPlayback(true);
                return;
            }

            ProcessPreview(EditorApplication.timeSinceStartup);
        }

        static void ProcessPreview(double now)
        {
            var wasPreviewing = IsPreviewing;

            while (TryTakeDueClip(now, out var scheduled))
                PlayScheduledAudio(scheduled, now);

            for (var i = activeEmitters.Count - 1; i >= 0; i--)
            {
                var previewEmitter = activeEmitters[i];
                if (previewEmitter.gameObject != null &&
                    now < previewEmitter.destroyAt)
                {
                    continue;
                }

                DestroyEmitter(previewEmitter);
                activeEmitters.RemoveAt(i);
            }

            // track the audio timeline without the emitter cleanup tail
            var endsAt = firstAudioStartedAt;
            foreach (var scheduled in scheduledClips)
                endsAt = double.IsNaN(endsAt) ? scheduled.playAt + scheduled.duration
                    : Math.Max(endsAt, scheduled.playAt + scheduled.duration);
            foreach (var emitter in activeEmitters)
                endsAt = double.IsNaN(endsAt) ? emitter.endsAt : Math.Max(endsAt, emitter.endsAt);

            Progress = double.IsNaN(firstAudioStartedAt) ? 0f
                : endsAt <= firstAudioStartedAt ? 1f
                : Mathf.Clamp01((float)((now - firstAudioStartedAt) / (endsAt - firstAudioStartedAt)));
            ProgressChanged?.Invoke();

            if (wasPreviewing && !IsPreviewing)
                StopPlayback(true);
        }

        static bool TryTakeDueClip(double now, out ScheduledClip result)
        {
            var bestIndex = -1;
            var bestTime = double.MaxValue;

            for (var i = 0; i < scheduledClips.Count; i++)
            {
                var candidate = scheduledClips[i];
                if (candidate.playAt > now || candidate.playAt >= bestTime)
                    continue;

                bestIndex = i;
                bestTime = candidate.playAt;
            }

            if (bestIndex < 0)
            {
                result = null;
                return false;
            }

            result = scheduledClips[bestIndex];
            scheduledClips.RemoveAt(bestIndex);
            return true;
        }

        static int GetNextSelectionIndex(SelectorSoundClip selector)
        {
            var clipCount = selector.Clips.Count;
            var currentIndex = selectionIndices.TryGetValue(
                selector,
                out var storedIndex)
                    ? storedIndex
                    : -1;

            int nextIndex;
            switch (selector.Mode)
            {
                case SelectionMode.IN_ORDER:
                    nextIndex = (currentIndex + 1) % clipCount;
                    break;
                case SelectionMode.RANDOM:
                    nextIndex = random.Next(clipCount);
                    break;
                case SelectionMode.RANDOM_NO_REPEAT:
                    nextIndex = GetRandomIndexWithoutRepeat(
                        currentIndex,
                        clipCount);
                    break;
                case SelectionMode.RANDOM_WEIGHTED:
                    nextIndex = GetWeightedRandomIndex(selector);
                    break;
                default:
                    nextIndex = 0;
                    break;
            }

            selectionIndices[selector] = nextIndex;
            return nextIndex;
        }

        static int GetRandomIndexWithoutRepeat(int currentIndex, int clipCount)
        {
            if (clipCount == 1)
                return 0;

            var nextIndex = random.Next(clipCount);
            return nextIndex == currentIndex
                ? (nextIndex + 1) % clipCount
                : nextIndex;
        }

        static int GetWeightedRandomIndex(SelectorSoundClip selector)
        {
            double totalWeight = 0d;
            for (var i = 0; i < selector.Clips.Count; i++)
                totalWeight += GetValidWeight(selector, i);

            if (totalWeight <= 0d)
                return random.Next(selector.Clips.Count);

            var randomValue = random.NextDouble() * totalWeight;
            double cumulativeWeight = 0d;
            var lastPositiveIndex = 0;

            for (var i = 0; i < selector.Clips.Count; i++)
            {
                var weight = GetValidWeight(selector, i);
                if (weight <= 0f)
                    continue;

                lastPositiveIndex = i;
                cumulativeWeight += weight;
                if (randomValue < cumulativeWeight)
                    return i;
            }

            return lastPositiveIndex;
        }

        static float GetValidWeight(SelectorSoundClip selector, int index)
        {
            if (index < 0 || index >= selector.ClipWeights.Count)
                return 1f;

            var weight = selector.ClipWeights[index];
            return float.IsNaN(weight) || float.IsInfinity(weight)
                ? 0f
                : Mathf.Max(0f, weight);
        }

        static void PlayScheduledAudio(ScheduledClip scheduled, double now)
        {
            var previewEmitter = CreateEmitter();
            if (previewEmitter == null)
            {
                StopPlayback(true);
                return;
            }

            try
            {
                previewEmitter.emitter.ApplySettings(scheduled.settings);
                previewEmitter.emitter.ApplyEffects(effects);
                previewEmitter.emitter.Play(scheduled.clip);
                var source = previewEmitter.gameObject.GetComponent<AudioSource>();
                var duration = GetAudioDuration(scheduled.clip, source != null ? source.pitch : 1f);
                scheduled.startedAt = now;
                scheduled.actualDuration = duration;
                previewEmitter.endsAt = now + duration;
                previewEmitter.destroyAt = now + Math.Min(
                    Math.Max(duration + EffectTailSeconds, MinimumEmitterLifetime),
                    MaximumEmitterLifetime);
                if (double.IsNaN(firstAudioStartedAt))
                    firstAudioStartedAt = now;
                activeEmitters.Add(previewEmitter);
                EditorApplication.QueuePlayerLoopUpdate();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                DestroyEmitter(previewEmitter);
                StopPlayback(true);
            }
        }

        static PreviewEmitter CreateEmitter()
        {
            GameObject previewObject;
            if (emitterPrefab != null)
            {
                previewObject = Object.Instantiate(emitterPrefab);
            }
            else
            {
                previewObject = new GameObject(PreviewObjectName);
                previewObject.AddComponent<AudioSource>();
                previewObject.AddComponent<AudioSourceEmitter>();
            }

            previewObject.name = PreviewObjectName;
            SetPreviewHideFlags(previewObject);

            var emitter = previewObject.GetComponent<AudioEmitterBase>();
            if (emitter == null)
            {
                Debug.LogWarning((PreviewLogPrefix +
            "The emitter prefab does not contain an AudioEmitterBase component."));
                Object.DestroyImmediate(previewObject);
                return null;
            }

            emitter.runInEditMode = true;

            return new PreviewEmitter
            {
                gameObject = previewObject,
                emitter = emitter
            };
        }

        static double GetAudioDuration(AudioClip clip, float pitch)
        {
            var absolutePitch = Mathf.Abs(pitch);
            return absolutePitch > 0.001f && !float.IsInfinity(absolutePitch)
                ? Math.Min(clip.length / absolutePitch, MaximumEmitterLifetime)
                : MaximumEmitterLifetime;
        }

        static void SetPreviewHideFlags(GameObject root)
        {
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                transform.gameObject.hideFlags = HideFlags.HideAndDontSave;
        }

        static void StopPlayback(bool notify)
        {
            var hadState = IsPreviewing || currentRoot != null;
            scheduledClips.Clear();
            referenceClips.Clear();

            foreach (var previewEmitter in activeEmitters)
                DestroyEmitter(previewEmitter);
            activeEmitters.Clear();

            emitterPrefab = null;
            effects.Clear();
            currentRoot = null;
            CurrentPreviewId = 0;
            firstAudioStartedAt = double.NaN;
            Progress = 0f;
            ProgressChanged?.Invoke();

            if (notify && hadState)
                StateChanged?.Invoke();
        }

        static void DestroyEmitter(PreviewEmitter previewEmitter)
        {
            if (previewEmitter?.gameObject == null)
                return;

            try
            {
                previewEmitter.emitter?.ApplyEffects(null);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }

            foreach (var source in
                     previewEmitter.gameObject.GetComponentsInChildren<AudioSource>(true))
            {
                source.Stop();
            }

            Object.DestroyImmediate(previewEmitter.gameObject);
        }

        static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode ||
                state == PlayModeStateChange.EnteredPlayMode)
            {
                Stop();
            }
        }

        static void CleanupOrphanedPreviewObjects()
        {
            foreach (var gameObject in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (gameObject.name == PreviewObjectName &&
                    (gameObject.hideFlags & HideFlags.DontSave) != 0)
                {
                    Object.DestroyImmediate(gameObject);
                }
            }
        }

        static string ClipLabel(SoundClip clip) => clip.GetType().Name;
    }
}
