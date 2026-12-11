using Febucci.DialogueSounds.SoundClips;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Febucci.DialogueSounds.Drawers
{
    internal static class SoundClipEditorUI
    {
        internal const string SoundClipTypeSuffix = "SoundClip";

        static readonly IReadOnlyList<Type> ClipTypes = new[]
        {
            typeof(ParallelSoundClip),
            typeof(SelectorSoundClip)
        };

        internal static event Action ClipChanged;

        internal static VisualElement CreateManagedClipField(
            SerializedProperty clipProperty,
            string settingsTitle = PlaySettingsDataPropertyDrawer.SettingsTitle)
        {
            var serializedObject = clipProperty.serializedObject;
            var propertyPath = clipProperty.propertyPath;
            var root = new VisualElement();
            UIToolkitUtils.RemoveFoldoutIndent(root);
            EnsureClipExists(clipProperty);
            var toggles = new List<Toggle>();
            var settingsContainer = new VisualElement();
            var typeInput = new VisualElement();
            typeInput.style.flexDirection = FlexDirection.Row;
            var content = new VisualElement();
            var displayedReferenceId = clipProperty.managedReferenceId;
            var displayedType = clipProperty.managedReferenceFullTypename;

            void RefreshTypeButtons(int selectedIndex)
            {
                for (var i = 0; i < toggles.Count; i++)
                {
                    toggles[i].SetValueWithoutNotify(i == selectedIndex);
                    toggles[i].style.backgroundColor = i == selectedIndex
                        ? new Color(0.46f, 0.46f, 0.46f)
                        : new Color(0.28f, 0.28f, 0.28f);
                }
            }

            void RebuildContent()
            {
                settingsContainer.Unbind();
                settingsContainer.Clear();
                content.Unbind();
                content.Clear();
                serializedObject.UpdateIfRequiredOrScript();
                var currentProperty = serializedObject.FindProperty(propertyPath);
                if (currentProperty == null)
                    return;

                displayedReferenceId = currentProperty.managedReferenceId;
                displayedType = currentProperty.managedReferenceFullTypename;
                var currentIndex = currentProperty.managedReferenceValue == null
                    ? -1
                    : GetTypeIndex(currentProperty);
                RefreshTypeButtons(currentIndex);
                if (currentIndex < 0)
                    return;

                var settingsField = PlaySettingsDataPropertyDrawer.CreateEditor(
                    currentProperty.FindPropertyRelative(nameof(SoundClip.settings)),
                    settingsTitle);
                settingsContainer.Add(settingsField);
                settingsField.Bind(serializedObject);
                AddClipFields(content, currentProperty);
            }

            for (var i = 0; i < ClipTypes.Count; i++)
            {
                var index = i;
                var toggle = new Toggle { text = GetTypeLabel(ClipTypes[i]) };
                toggle.style.flexGrow = 1;
                toggle.style.flexBasis = 0;
                toggle.style.height = 22;
                toggle.style.marginLeft = toggle.style.marginRight = 1;
                toggle.style.borderTopWidth = toggle.style.borderBottomWidth = 0;
                toggle.style.borderLeftWidth = toggle.style.borderRightWidth = 0;
                toggle.style.borderTopLeftRadius = toggle.style.borderTopRightRadius = 3;
                toggle.style.borderBottomLeftRadius = toggle.style.borderBottomRightRadius = 3;
                toggle.Q(className: UIToolkitUtils.ToggleCheckmarkClassName)
                    .style.display = DisplayStyle.None;
                var toggleInput = toggle.Q(
                    className: "unity-toggle__input");
                toggleInput.style.justifyContent = Justify.Center;
                toggleInput.style.backgroundColor = Color.clear;
                toggleInput.style.borderTopWidth = toggleInput.style.borderBottomWidth = 0;
                toggleInput.style.borderLeftWidth = toggleInput.style.borderRightWidth = 0;
                var toggleText = toggle.Q<Label>(
                    className: "unity-toggle__text");
                toggleText.style.marginLeft = toggleText.style.marginRight = 0;
                toggleText.style.flexGrow = 1;
                toggleText.style.alignSelf = Align.Stretch;
                toggleText.style.unityTextAlign = TextAnchor.MiddleCenter;
                toggle.RegisterValueChangedCallback(evt =>
                {
                    serializedObject.Update();
                    var currentProperty = serializedObject.FindProperty(propertyPath);
                    if (!evt.newValue || GetTypeIndex(currentProperty) == index)
                    {
                        RefreshTypeButtons(GetTypeIndex(currentProperty));
                        return;
                    }

                    var settings = currentProperty.FindPropertyRelative(
                        nameof(SoundClip.settings))?.boxedValue;
                    var clips = CaptureClips(currentProperty);
                    currentProperty.managedReferenceValue = Activator.CreateInstance(ClipTypes[index]);
                    if (settings != null)
                        currentProperty.FindPropertyRelative(
                            nameof(SoundClip.settings)).boxedValue = settings;
                    RestoreClips(currentProperty, clips);
                    serializedObject.ApplyModifiedProperties();
                    root.schedule.Execute(RebuildContent).ExecuteLater(0);
                });
                toggles.Add(toggle);
                typeInput.Add(toggle);
            }

            root.TrackSerializedObjectValue(serializedObject, _ =>
            {
                var currentProperty = serializedObject.FindProperty(propertyPath);
                if (currentProperty != null &&
                    (currentProperty.managedReferenceId != displayedReferenceId ||
                     currentProperty.managedReferenceFullTypename != displayedType))
                {
                    RebuildContent();
                }
                ClipChanged?.Invoke();
            });
            root.Add(UIToolkitUtils.CreateAlignedField("Clip type", typeInput));
            root.Add(content);
            root.Add(settingsContainer);
            RebuildContent();
            return root;
        }

        static void EnsureClipExists(SerializedProperty clipProperty)
        {
            if (clipProperty.managedReferenceValue != null)
                return;

            clipProperty.managedReferenceValue = new ParallelSoundClip();
            clipProperty.serializedObject.ApplyModifiedProperties();
        }

        static void AddClipFields(
            VisualElement content,
            SerializedProperty clipProperty)
        {
            var settingsProperty = clipProperty.FindPropertyRelative(
                nameof(SoundClip.settings));
            var clipsProperty =
                clipProperty.managedReferenceValue is MultiSoundClip
                    ? clipProperty.FindPropertyRelative(nameof(MultiSoundClip.clips))
                    : null;
            var weightsProperty =
                clipProperty.managedReferenceValue is SelectorSoundClip
                    ? clipProperty.FindPropertyRelative(
                        nameof(SelectorSoundClip.clipWeights))
                    : null;
            var endProperty = clipProperty.GetEndProperty();
            var property = clipProperty.Copy();
            var enterChildren = true;

            while (property.NextVisible(enterChildren) &&
                   !SerializedProperty.EqualContents(property, endProperty))
            {
                enterChildren = false;
                if (property.depth != clipProperty.depth + 1 ||
                    property.propertyPath == settingsProperty.propertyPath ||
                    property.propertyPath == weightsProperty?.propertyPath)
                {
                    continue;
                }

                if (property.propertyPath == clipsProperty?.propertyPath)
                {
                    continue;
                }

                var propertyField = new PropertyField(property.Copy(),
                    property.name == nameof(SelectorSoundClip.mode)
                        ? "Selection mode"
                        : property.displayName);
                content.Add(propertyField);
                propertyField.Bind(clipProperty.serializedObject);
            }

            if (clipsProperty != null)
                content.Add(new SoundClipListField(clipsProperty, weightsProperty));
        }

        static int GetTypeIndex(SerializedProperty property)
        {
            var value = property.managedReferenceValue;
            var currentType = value?.GetType();
            for (var i = 0; i < ClipTypes.Count; i++)
            {
                if (ClipTypes[i] == currentType)
                    return i;
            }

            return -1;
        }

        static List<SoundClipReference> CaptureClips(SerializedProperty clipProperty)
        {
            var clipsProperty = clipProperty.FindPropertyRelative(
                nameof(MultiSoundClip.clips));
            if (clipsProperty == null)
                return null;

            var clips = new List<SoundClipReference>(clipsProperty.arraySize);
            for (var i = 0; i < clipsProperty.arraySize; i++)
            {
                clips.Add(clipsProperty.GetArrayElementAtIndex(i).boxedValue as SoundClipReference);
            }

            return clips;
        }

        static void RestoreClips(
            SerializedProperty clipProperty,
            IReadOnlyList<SoundClipReference> clips)
        {
            if (clips == null)
                return;

            var clipsProperty = clipProperty.FindPropertyRelative(
                nameof(MultiSoundClip.clips));
            clipsProperty.arraySize = clips.Count;
            for (var i = 0; i < clips.Count; i++)
                clipsProperty.GetArrayElementAtIndex(i).boxedValue = clips[i];
        }

        static string GetTypeLabel(Type type)
        {
            var name = type.Name.EndsWith(SoundClipTypeSuffix, StringComparison.Ordinal)
                ? type.Name.Substring(0, type.Name.Length - SoundClipTypeSuffix.Length)
                : type.Name;
            return ObjectNames.NicifyVariableName(name);
        }

        sealed class SoundClipListField : VisualElement
        {
            readonly SerializedObject serializedObject;
            readonly string clipsPropertyPath;
            readonly string weightsPropertyPath;
            readonly List<int> listItems = new();
            readonly ListView clipsList;
            bool isRefreshing;

            internal SoundClipListField(
                SerializedProperty clipsProperty,
                SerializedProperty weightsProperty)
            {
                serializedObject = clipsProperty.serializedObject;
                clipsPropertyPath = clipsProperty.propertyPath;
                weightsPropertyPath = weightsProperty?.propertyPath;
                tooltip = clipsProperty.tooltip;

                SynchronizeWeights();
                RefreshListItems();

                clipsList = new ListView
                {
                    itemsSource = listItems,
                    makeItem = () => new PropertyField(),
                    bindItem = BindItem,
                    unbindItem = (element, _) => element.Unbind(),
                    reorderable = true,
                    reorderMode = ListViewReorderMode.Simple,
                    selectionType = SelectionType.Single,
                    virtualizationMethod =
                        CollectionVirtualizationMethod.DynamicHeight,
                    showFoldoutHeader = false,
                    showAddRemoveFooter = true,
                    showAlternatingRowBackgrounds =
                        AlternatingRowBackground.ContentOnly
                };
                clipsList.itemsAdded += AddItems;
                clipsList.itemsRemoved += RemoveItems;
                clipsList.itemIndexChanged += ReorderItem;
                clipsList.RegisterCallback<DragUpdatedEvent>(
                    HandleDragUpdated);
                clipsList.RegisterCallback<DragPerformEvent>(
                    HandleDragPerform);
                Add(clipsList);
                RegisterCallback<ReferenceExpansionEvent>(evt =>
                {
                    var current = serializedObject.FindProperty(evt.PropertyPath);
                    SetExpandedReference(!evt.Expand && current.isExpanded ? null : evt.PropertyPath);
                    evt.StopPropagation();
                });
                RegisterCallback<AttachToPanelEvent>(_ => Undo.undoRedoPerformed += HandleUndoRedo);
                RegisterCallback<DetachFromPanelEvent>(_ => Undo.undoRedoPerformed -= HandleUndoRedo);

                string expandedPath = null;
                for (var i = 0; i < clipsProperty.arraySize; i++)
                {
                    var clip = clipsProperty.GetArrayElementAtIndex(i);
                    if (clip.isExpanded && expandedPath == null)
                        expandedPath = clip.propertyPath;
                }
                SetExpandedReference(expandedPath);

                this.TrackPropertyValue(clipsProperty, current =>
                {
                    if (current.arraySize != listItems.Count)
                        ScheduleRefresh();
                });
                if (weightsProperty != null)
                {
                    this.TrackPropertyValue(
                        weightsProperty,
                        current =>
                        {
                            if (current.arraySize != listItems.Count)
                                ScheduleRefresh();
                        });
                }
            }

            void SetExpandedReference(string propertyPath)
            {
                var clips = FindClipsProperty();
                for (var i = 0; i < clips.arraySize; i++)
                {
                    var clip = clips.GetArrayElementAtIndex(i);
                    clip.isExpanded = clip.propertyPath == propertyPath;
                }
                clipsList.Query<ExpandableReferenceField>()
                    .ForEach(field => field.RefreshExpansion());
            }

            void HandleUndoRedo()
            {
                serializedObject.UpdateIfRequiredOrScript();
                ScheduleRefresh();
            }

            void BindItem(VisualElement element, int index)
            {
                element.Unbind();
                var clipsProperty = FindClipsProperty();
                if (index < 0 || index >= clipsProperty.arraySize)
                    return;

                ((PropertyField)element).BindProperty(clipsProperty.GetArrayElementAtIndex(index));
            }

            void AddItems(IEnumerable<int> addedIndices)
            {
                if (isRefreshing)
                    return;

                serializedObject.Update();
                var clipsProperty = FindClipsProperty();
                var weightsProperty = FindWeightsProperty();
                foreach (var index in addedIndices.OrderBy(value => value))
                {
                    var insertIndex = Mathf.Clamp(
                        index,
                        0,
                        clipsProperty.arraySize);
                    InsertClip(clipsProperty, weightsProperty, insertIndex, null);
                }

                serializedObject.ApplyModifiedProperties();
                ScheduleRefresh();
            }

            void HandleDragUpdated(DragUpdatedEvent evt)
            {
                if (!DragAndDrop.objectReferences.Any(
                        reference => reference is AudioClip ||
                                     reference is SoundClipAsset))
                {
                    return;
                }

                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                evt.StopPropagation();
            }

            void HandleDragPerform(DragPerformEvent evt)
            {
                var clipReferences = DragAndDrop.objectReferences
                    .Where(reference => reference is AudioClip ||
                                        reference is SoundClipAsset)
                    .ToArray();
                if (clipReferences.Length == 0)
                    return;

                DragAndDrop.AcceptDrag();
                AppendClips(clipReferences);
                evt.StopPropagation();
            }

            void AppendClips(IEnumerable<UnityEngine.Object> clipReferences)
            {
                serializedObject.Update();
                var clipsProperty = FindClipsProperty();
                var weightsProperty = FindWeightsProperty();
                foreach (var clipReference in clipReferences)
                {
                    var index = clipsProperty.arraySize;
                    InsertClip(clipsProperty, weightsProperty, index, clipReference);
                }

                serializedObject.ApplyModifiedProperties();
                ScheduleRefresh();
            }

            static void InsertClip(
                SerializedProperty clipsProperty,
                SerializedProperty weightsProperty,
                int index,
                UnityEngine.Object clipReference)
            {
                clipsProperty.InsertArrayElementAtIndex(index);
                var clipProperty = clipsProperty.GetArrayElementAtIndex(index);
                switch (clipReference)
                {
                    case AudioClip audioClip:
                        InitializeReference(
                            clipProperty,
                            nameof(SoundClipReference.audioClip),
                            audioClip);
                        break;
                    case SoundClipAsset sharedClip:
                        InitializeReference(
                            clipProperty,
                            nameof(SoundClipReference.sharedClip),
                            sharedClip);
                        break;
                    case null:
                        InitializeReference(
                            clipProperty,
                            nameof(SoundClipReference.audioClip),
                            null);
                        break;
                }

                if (weightsProperty != null)
                {
                    weightsProperty.InsertArrayElementAtIndex(index);
                    weightsProperty.GetArrayElementAtIndex(index).floatValue = 1f;
                }
            }

            static void InitializeReference(
                SerializedProperty clipDataProperty,
                string sourcePropertyName,
                UnityEngine.Object source)
            {
                clipDataProperty.boxedValue = new SoundClipReference();
                clipDataProperty.FindPropertyRelative(sourcePropertyName)
                    .objectReferenceValue = source;
                clipDataProperty.isExpanded = false;
            }

            void RemoveItems(IEnumerable<int> removedIndices)
            {
                if (isRefreshing)
                    return;

                serializedObject.Update();
                var clipsProperty = FindClipsProperty();
                var weightsProperty = FindWeightsProperty();
                foreach (var index in removedIndices.OrderByDescending(
                             value => value))
                {
                    if (index < 0 || index >= clipsProperty.arraySize)
                        continue;

                    clipsProperty.DeleteArrayElementAtIndex(index);
                    if (weightsProperty != null &&
                        index < weightsProperty.arraySize)
                    {
                        weightsProperty.DeleteArrayElementAtIndex(index);
                    }
                }

                serializedObject.ApplyModifiedProperties();
                ScheduleRefresh();
            }

            void ReorderItem(int oldIndex, int newIndex)
            {
                if (isRefreshing || oldIndex == newIndex)
                    return;

                serializedObject.Update();
                var clipsProperty = FindClipsProperty();
                var weightsProperty = FindWeightsProperty();
                clipsProperty.MoveArrayElement(oldIndex, newIndex);
                weightsProperty?.MoveArrayElement(oldIndex, newIndex);
                serializedObject.ApplyModifiedProperties();
                ScheduleRefresh();
            }

            void ScheduleRefresh()
            {
                if (isRefreshing)
                    return;

                isRefreshing = true;
                schedule.Execute(() =>
                {
                    serializedObject.UpdateIfRequiredOrScript();
                    SynchronizeWeights();
                    SetExpandedReference(null);
                    RefreshListItems();
                    clipsList.RefreshItems();
                    isRefreshing = false;
                }).ExecuteLater(0);
            }

            void SynchronizeWeights()
            {
                var weightsProperty = FindWeightsProperty();
                if (weightsProperty == null)
                    return;

                serializedObject.Update();
                var clipsProperty = FindClipsProperty();
                var changed = false;
                while (weightsProperty.arraySize < clipsProperty.arraySize)
                {
                    var index = weightsProperty.arraySize;
                    weightsProperty.InsertArrayElementAtIndex(index);
                    weightsProperty.GetArrayElementAtIndex(index).floatValue = 1f;
                    changed = true;
                }

                while (weightsProperty.arraySize > clipsProperty.arraySize)
                {
                    weightsProperty.DeleteArrayElementAtIndex(
                        weightsProperty.arraySize - 1);
                    changed = true;
                }

                if (changed)
                    serializedObject.ApplyModifiedProperties();
            }

            void RefreshListItems()
            {
                listItems.Clear();
                var clipsProperty = FindClipsProperty();
                for (var i = 0; i < clipsProperty.arraySize; i++)
                    listItems.Add(i);
            }

            SerializedProperty FindClipsProperty()
            {
                return serializedObject.FindProperty(clipsPropertyPath);
            }

            SerializedProperty FindWeightsProperty()
            {
                return string.IsNullOrEmpty(weightsPropertyPath)
                    ? null
                    : serializedObject.FindProperty(weightsPropertyPath);
            }

        }
    }
}
