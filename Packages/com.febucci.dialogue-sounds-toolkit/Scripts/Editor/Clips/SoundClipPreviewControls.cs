using System;
using Febucci.DialogueSounds.SoundClips;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Febucci.DialogueSounds.Drawers
{
    internal static class SoundClipPreviewControls
    {
        internal const string PreviewSectionTitle = "Editor Preview";
        internal const string PlayButtonText = "Play";


        internal static VisualElement Create(
            SerializedObject serializedObject,
            Func<SoundClip> currentClip,
            string playLabel,
            bool refreshOnClipChanged = false,
            VisualElement callbackRoot = null)
        {
            var controls = new VisualElement();
            controls.style.flexDirection = FlexDirection.Row;

            var playButton = new Button { text = playLabel };
            var stopButton = new Button { text = "Stop" };
            playButton.style.flexGrow = 1;
            stopButton.style.flexGrow = 1;

            void Refresh()
            {
                var canPreview = DialogueSoundPreviewController.CanPreview(
                    currentClip(),
                    out _);
                playButton.SetEnabled(
                    canPreview &&
                    !DialogueSoundPreviewController.IsAudioMuted &&
                    !EditorApplication.isPlayingOrWillChangePlaymode &&
                    !EditorApplication.isCompiling);
                stopButton.SetEnabled(
                    DialogueSoundPreviewController.IsPreviewing);
            }

            playButton.clicked += () =>
            {
                serializedObject.ApplyModifiedProperties();
                DialogueSoundPreviewController.Preview(currentClip());
            };
            stopButton.clicked += DialogueSoundPreviewController.Stop;

            void OnPlayModeChanged(PlayModeStateChange _) => Refresh();
            void OnCompilationChanged(object _) => Refresh();

            var eventRoot = callbackRoot ?? controls;
            var subscribed = false;
            eventRoot.RegisterCallback<AttachToPanelEvent>(_ =>
            {
                if (!subscribed)
                {
                    if (refreshOnClipChanged)
                        SoundClipEditorUI.ClipChanged += Refresh;

                    DialogueSoundPreviewController.StateChanged += Refresh;
                    DialogueSoundPreviewController.AudioMuteChanged += Refresh;
                    EditorApplication.playModeStateChanged += OnPlayModeChanged;
                    CompilationPipeline.compilationStarted += OnCompilationChanged;
                    CompilationPipeline.compilationFinished += OnCompilationChanged;
                    subscribed = true;
                }

                Refresh();
            });
            eventRoot.RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                if (!subscribed)
                    return;

                if (refreshOnClipChanged)
                    SoundClipEditorUI.ClipChanged -= Refresh;

                DialogueSoundPreviewController.StateChanged -= Refresh;
                DialogueSoundPreviewController.AudioMuteChanged -= Refresh;
                EditorApplication.playModeStateChanged -= OnPlayModeChanged;
                CompilationPipeline.compilationStarted -= OnCompilationChanged;
                CompilationPipeline.compilationFinished -= OnCompilationChanged;
                subscribed = false;
            });
            eventRoot.TrackSerializedObjectValue(serializedObject, _ =>
            {
                DialogueSoundPreviewController.Stop();
                Refresh();
            });

            controls.Add(playButton);
            controls.Add(stopButton);
            return controls;
        }
    }
}
