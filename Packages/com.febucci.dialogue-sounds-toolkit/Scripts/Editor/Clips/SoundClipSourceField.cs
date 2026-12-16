using Febucci.DialogueSounds.SoundClips;
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Search;
using UnityEditor.Compilation;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using ObjectField = UnityEditor.UIElements.ObjectField;

namespace Febucci.DialogueSounds.Drawers
{
    internal sealed class SoundClipSourceField : VisualElement
    {
        private const string MixedSourcePickerTitle =
            "AudioClip or SoundClip asset";

        internal Button PlayButton { get; } = new()
        {
            tooltip = SoundClipPreviewControls.PlayButtonText
        };
        internal VisualElement ProgressBar { get; } = new() { pickingMode = PickingMode.Ignore };

        internal SoundClipSourceField(
            SerializedObject serializedObject,
            Type sourceType,
            Func<Object> currentSource,
            Action<Object> assignSource,
            Func<SoundClip> currentClip,
            Func<bool> preview,
            Action sourceClicked = null,
            Func<SoundClipReference> currentReference = null)
        {
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Center;
            style.minWidth = 0;
            style.flexShrink = 1;
            style.flexBasis = 0;
            var sourceField = new ObjectField
            {
                objectType = sourceType,
                allowSceneObjects = false
            };
            sourceField.style.flexGrow = 1;
            sourceField.style.flexShrink = 1;
            sourceField.style.flexBasis = 0;
            sourceField.style.minWidth = 0;
            sourceField.style.height = EditorGUIUtility.singleLineHeight;
            sourceField.style.marginTop = sourceField.style.marginBottom = 0;
            var sourceInput = sourceField.Q(className: ObjectField.inputUssClassName);
            sourceInput.style.minWidth = 0;
            sourceInput.style.flexShrink = 1;
            PlayButton.style.flexShrink = 0;
            PlayButton.style.width = PlayButton.style.height = EditorGUIUtility.singleLineHeight;
            PlayButton.style.paddingLeft = PlayButton.style.paddingRight = 0;
            PlayButton.style.paddingTop = PlayButton.style.paddingBottom = 0;
            PlayButton.style.marginTop = PlayButton.style.marginBottom = 0;
            PlayButton.style.marginLeft = 0;
            PlayButton.style.marginRight = 4;
            PlayButton.generateVisualContent += context =>
            {
                var center = PlayButton.contentRect.center;
                var painter = context.painter2D;
                painter.fillColor = PlayButton.resolvedStyle.color;
                painter.BeginPath();
                painter.MoveTo(center + new Vector2(-3.5f, -4.5f));
                painter.LineTo(center + new Vector2(3.5f, 0));
                painter.LineTo(center + new Vector2(-3.5f, 4.5f));
                painter.ClosePath();
                painter.Fill();
            };

            ProgressBar.style.position = Position.Absolute;
            ProgressBar.style.left = ProgressBar.style.bottom = 0;
            ProgressBar.style.right = ProgressBar.style.top = 0;
            ProgressBar.style.display = DisplayStyle.None;
            var progressFill = new VisualElement { pickingMode = PickingMode.Ignore };
            progressFill.style.height = Length.Percent(100);
            progressFill.style.minWidth = 3;
            progressFill.style.maxWidth = Length.Percent(100);
            progressFill.style.backgroundColor = new Color(0.25f, 0.8f, 0.35f);
            ProgressBar.Add(progressFill);
            ulong previewId = 0;

            void RefreshProgress()
            {
                if (previewId != DialogueSoundPreviewController.CurrentPreviewId)
                    previewId = 0;
                var isOwnedPreview = previewId != 0;
                var referenceProgress = 0f;
                var hasReferenceProgress = !isOwnedPreview && currentReference != null &&
                    DialogueSoundPreviewController.TryGetReferenceProgress(currentReference(), out referenceProgress);
                var progress = isOwnedPreview ? DialogueSoundPreviewController.Progress
                    : hasReferenceProgress ? referenceProgress : 0f;
                ProgressBar.style.display = (isOwnedPreview &&
                    DialogueSoundPreviewController.HasAudioStarted && progress < 1f || hasReferenceProgress)
                    ? DisplayStyle.Flex : DisplayStyle.None;
                progressFill.style.width = Length.Percent(progress * 100f);
            }

            void StopOwnedPreview()
            {
                var wasPreviewing = previewId != 0 && DialogueSoundPreviewController.CurrentPreviewId == previewId;
                previewId = 0;
                ProgressBar.style.display = DisplayStyle.None;
                progressFill.style.width = Length.Percent(0);
                if (wasPreviewing)
                    DialogueSoundPreviewController.Stop();
            }

            void Refresh()
            {
                var source = currentSource();
                if (sourceField.value != source)
                    StopOwnedPreview();
                sourceField.SetValueWithoutNotify(source);
                PlayButton.SetEnabled(!EditorApplication.isCompiling
                    && !EditorApplication.isPlayingOrWillChangePlaymode
                    && !DialogueSoundPreviewController.IsAudioMuted
                    && (currentReference != null
                        ? DialogueSoundPreviewController.CanPreview(currentReference(), out _)
                        : DialogueSoundPreviewController.CanPreview(currentClip(), out _)));
                RefreshProgress();
            }

            void AssignSource(Object source)
            {
                if (source != null && source is not AudioClip && source is not SoundClipAsset)
                {
                    Refresh();
                    return;
                }

                StopOwnedPreview();
                serializedObject.Update();
                assignSource(source);
                serializedObject.ApplyModifiedProperties();
                Refresh();
            }

            sourceField.RegisterValueChangedCallback(evt => AssignSource(evt.newValue));
            PlayButton.clicked += () =>
            {
                serializedObject.ApplyModifiedProperties();
                if (preview())
                    previewId = DialogueSoundPreviewController.CurrentPreviewId;
                RefreshProgress();
            };

            // the mixed reference picker accepts only audio and sound clip assets
            if (sourceType == typeof(Object))
            {
                sourceField.tooltip = (MixedSourcePickerTitle + ". Click to edit this reference's settings.");
                void OpenSourcePicker()
                {
                    var context = SearchService.CreateContext(
                        "asset",
                        ("t:" + nameof(AudioClip) + " or t:" + nameof(SoundClipAsset)),
                        SearchFlags.Packages);
                    SearchService.ShowPicker(context, (item, canceled) =>
                    {
                        if (!canceled && panel != null)
                            AssignSource(item?.ToObject());
                    }, filterHandler: item => item == SearchItem.clear || item.ToObject() is AudioClip or SoundClipAsset,
                        title: MixedSourcePickerTitle);
                }

                sourceField.RegisterCallback<KeyDownEvent>(evt =>
                {
                    if (evt.keyCode != KeyCode.Space && evt.keyCode != KeyCode.Return && evt.keyCode != KeyCode.KeypadEnter)
                        return;

                    OpenSourcePicker();
                    evt.StopImmediatePropagation();
                }, TrickleDown.TrickleDown);
                sourceField.RegisterCallback<MouseDownEvent>(evt =>
                {
                    if (evt.button != 0)
                        return;

                    var target = evt.target as VisualElement;
                    while (target != null && target != sourceField)
                    {
                        if (target.ClassListContains(ObjectField.selectorUssClassName))
                        {
                            OpenSourcePicker();
                            evt.StopImmediatePropagation();
                            return;
                        }
                        target = target.parent;
                    }

                    sourceClicked?.Invoke();
                    evt.StopImmediatePropagation();
                }, TrickleDown.TrickleDown);
                sourceField.RegisterCallback<DragUpdatedEvent>(evt =>
                {
                    DragAndDrop.visualMode = DragAndDrop.objectReferences.Any(
                        source => source is AudioClip || source is SoundClipAsset)
                        ? DragAndDropVisualMode.Link
                        : DragAndDropVisualMode.Rejected;
                    evt.StopImmediatePropagation();
                }, TrickleDown.TrickleDown);
                sourceField.RegisterCallback<DragPerformEvent>(evt =>
                {
                    var source = DragAndDrop.objectReferences.FirstOrDefault(
                        candidate => candidate is AudioClip || candidate is SoundClipAsset);
                    if (source != null)
                    {
                        AssignSource(source);
                        DragAndDrop.AcceptDrag();
                    }
                    evt.StopImmediatePropagation();
                }, TrickleDown.TrickleDown);
            }

            Add(ProgressBar);
            Add(PlayButton);
            Add(sourceField);
            this.TrackSerializedObjectValue(serializedObject, _ => Refresh());
            void OnPlayModeChanged(PlayModeStateChange state)
            {
                StopOwnedPreview();
                PlayButton.SetEnabled(false);

                if (state == PlayModeStateChange.EnteredEditMode)
                    schedule.Execute(Refresh);
            }

            void OnCompilationChanged(object _) => Refresh();

            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                SoundClipEditorUI.ClipChanged += Refresh;
                DialogueSoundPreviewController.StateChanged += Refresh;
                DialogueSoundPreviewController.ProgressChanged += RefreshProgress;
                DialogueSoundPreviewController.AudioMuteChanged += Refresh;
                EditorApplication.playModeStateChanged += OnPlayModeChanged;
                CompilationPipeline.compilationStarted += OnCompilationChanged;
                CompilationPipeline.compilationFinished += OnCompilationChanged;
                Refresh();
            });
            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                SoundClipEditorUI.ClipChanged -= Refresh;
                DialogueSoundPreviewController.StateChanged -= Refresh;
                DialogueSoundPreviewController.ProgressChanged -= RefreshProgress;
                DialogueSoundPreviewController.AudioMuteChanged -= Refresh;
                EditorApplication.playModeStateChanged -= OnPlayModeChanged;
                CompilationPipeline.compilationStarted -= OnCompilationChanged;
                CompilationPipeline.compilationFinished -= OnCompilationChanged;
                StopOwnedPreview();
            });
            Refresh();
        }
    }
}
