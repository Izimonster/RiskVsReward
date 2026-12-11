using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using ObjectField = UnityEditor.UIElements.ObjectField;

namespace Febucci.DialogueSounds.Drawers
{
    internal class ExpandableReferenceField : VisualElement
    {
        protected SerializedObject SerializedObject { get; }
        protected string PropertyPath { get; }
        internal VisualElement Details { get; } = new();
        internal Button EditToggle { get; } = new()
        {
            text = UIToolkitUtils.EditButtonText
        };

        internal ExpandableReferenceField(SerializedProperty property)
        {
            SerializedObject = property.serializedObject;
            PropertyPath = property.propertyPath;
            UIToolkitUtils.ApplySubControlsBoxStyle(this);
            EditToggle.style.flexShrink = 0;
            EditToggle.style.height = EditorGUIUtility.singleLineHeight;
            EditToggle.style.marginTop = EditToggle.style.marginBottom = 0;
            EditToggle.style.marginLeft = 6;
            EditToggle.clicked += () => RequestExpansion();
            Details.style.marginTop = 4;
        }

        internal void RequestExpansion(bool expand = false)
        {
            using var expansion = ReferenceExpansionEvent.GetPooled();
            expansion.PropertyPath = PropertyPath;
            expansion.Expand = expand;
            expansion.target = this;
            SendEvent(expansion);
        }

        internal virtual void RefreshExpansion()
        {
            var property = SerializedObject.FindProperty(PropertyPath);
            var expanded = property != null && property.isExpanded;
            EditToggle.style.backgroundColor = expanded
                ? new Color(0.46f, 0.46f, 0.46f)
                : new Color(0.28f, 0.28f, 0.28f);
            Details.style.display = expanded
                ? DisplayStyle.Flex
                : DisplayStyle.None;
        }
    }

    internal sealed class ReferenceExpansionEvent :
        EventBase<ReferenceExpansionEvent>
    {
        internal string PropertyPath { get; set; }
        internal bool Expand { get; set; }

        protected override void Init()
        {
            base.Init();
            bubbles = true;
            PropertyPath = null;
            Expand = false;
        }
    }

    internal sealed class ObjectReferenceListField : VisualElement
    {
        readonly SerializedObject serializedObject;
        readonly string referencesPropertyPath;
        readonly Type referenceType;
        readonly List<int> listItems = new();
        readonly ListView referencesList;
        bool isRefreshing;

        internal ObjectReferenceListField(
            SerializedProperty referencesProperty,
            Type referenceType)
        {
            serializedObject = referencesProperty.serializedObject;
            referencesPropertyPath = referencesProperty.propertyPath;
            this.referenceType = referenceType;
            tooltip = referencesProperty.tooltip;

            RefreshListItems();

            referencesList = new ListView
            {
                itemsSource = listItems,
                makeItem = () => new VisualElement(),
                bindItem = BindItem,
                unbindItem = (element, _) => element.Clear(),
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
            referencesList.itemsAdded += AddItems;
            referencesList.itemsRemoved += RemoveItems;
            referencesList.itemIndexChanged += ReorderItem;
            referencesList.RegisterCallback<DragUpdatedEvent>(
                HandleDragUpdated);
            referencesList.RegisterCallback<DragPerformEvent>(
                HandleDragPerform);
            Add(referencesList);

            RegisterCallback<ReferenceExpansionEvent>(evt =>
            {
                var current = serializedObject.FindProperty(evt.PropertyPath);
                SetExpandedReference(
                    !evt.Expand && current.isExpanded
                        ? null
                        : evt.PropertyPath);
                evt.StopPropagation();
            });
            RegisterCallback<AttachToPanelEvent>(_ =>
                Undo.undoRedoPerformed += HandleUndoRedo);
            RegisterCallback<DetachFromPanelEvent>(_ =>
                Undo.undoRedoPerformed -= HandleUndoRedo);

            string expandedPath = null;
            for (var i = 0; i < referencesProperty.arraySize; i++)
            {
                var reference = referencesProperty.GetArrayElementAtIndex(i);
                if (reference.isExpanded && expandedPath == null)
                    expandedPath = reference.propertyPath;
            }
            SetExpandedReference(expandedPath);

            this.TrackPropertyValue(referencesProperty, current =>
            {
                if (current.arraySize != listItems.Count)
                    ScheduleRefresh();
            });
        }

        void SetExpandedReference(string propertyPath)
        {
            var references = FindReferencesProperty();
            for (var i = 0; i < references.arraySize; i++)
            {
                var reference = references.GetArrayElementAtIndex(i);
                reference.isExpanded = reference.propertyPath == propertyPath;
            }
            referencesList.Query<ExpandableReferenceField>()
                .ForEach(field => field.RefreshExpansion());
        }

        void HandleUndoRedo()
        {
            serializedObject.UpdateIfRequiredOrScript();
            ScheduleRefresh();
        }

        void BindItem(VisualElement element, int index)
        {
            element.Clear();
            var references = FindReferencesProperty();
            if (index < 0 || index >= references.arraySize)
                return;

            element.Add(new ObjectReferenceField(
                references.GetArrayElementAtIndex(index),
                referenceType));
        }

        void AddItems(IEnumerable<int> addedIndices)
        {
            if (isRefreshing)
                return;

            serializedObject.Update();
            var references = FindReferencesProperty();
            foreach (var index in addedIndices.OrderBy(value => value))
            {
                var insertIndex = Mathf.Clamp(index, 0, references.arraySize);
                references.InsertArrayElementAtIndex(insertIndex);
                references.GetArrayElementAtIndex(insertIndex)
                    .objectReferenceValue = null;
            }

            serializedObject.ApplyModifiedProperties();
            ScheduleRefresh();
        }

        void RemoveItems(IEnumerable<int> removedIndices)
        {
            if (isRefreshing)
                return;

            serializedObject.Update();
            var references = FindReferencesProperty();
            foreach (var index in removedIndices.OrderByDescending(
                         value => value))
            {
                if (index < 0 || index >= references.arraySize)
                    continue;

                var previousSize = references.arraySize;
                references.DeleteArrayElementAtIndex(index);
                if (references.arraySize == previousSize)
                    references.DeleteArrayElementAtIndex(index);
            }

            serializedObject.ApplyModifiedProperties();
            ScheduleRefresh();
        }

        void ReorderItem(int oldIndex, int newIndex)
        {
            if (isRefreshing || oldIndex == newIndex)
                return;

            serializedObject.Update();
            FindReferencesProperty().MoveArrayElement(oldIndex, newIndex);
            serializedObject.ApplyModifiedProperties();
            ScheduleRefresh();
        }

        void HandleDragUpdated(DragUpdatedEvent evt)
        {
            if (!DragAndDrop.objectReferences.Any(
                    referenceType.IsInstanceOfType))
            {
                return;
            }

            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            evt.StopPropagation();
        }

        void HandleDragPerform(DragPerformEvent evt)
        {
            var references = DragAndDrop.objectReferences
                .Where(referenceType.IsInstanceOfType)
                .ToArray();
            if (references.Length == 0)
                return;

            DragAndDrop.AcceptDrag();
            AppendReferences(references);
            evt.StopPropagation();
        }

        void AppendReferences(IEnumerable<Object> objectReferences)
        {
            serializedObject.Update();
            var references = FindReferencesProperty();
            foreach (var objectReference in objectReferences)
            {
                var index = references.arraySize;
                references.InsertArrayElementAtIndex(index);
                references.GetArrayElementAtIndex(index)
                    .objectReferenceValue = objectReference;
            }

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
                SetExpandedReference(null);
                RefreshListItems();
                referencesList.RefreshItems();
                isRefreshing = false;
            }).ExecuteLater(0);
        }

        void RefreshListItems()
        {
            listItems.Clear();
            var references = FindReferencesProperty();
            for (var i = 0; i < references.arraySize; i++)
                listItems.Add(i);
        }

        SerializedProperty FindReferencesProperty()
        {
            return serializedObject.FindProperty(referencesPropertyPath);
        }
    }

    internal sealed class ObjectReferenceField : ExpandableReferenceField
    {
        readonly Type referenceType;
        Object displayedReference;

        internal ObjectReferenceField(
            SerializedProperty property,
            Type referenceType)
            : base(property)
        {
            this.referenceType = referenceType;

            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.height = EditorGUIUtility.singleLineHeight;
            row.style.minWidth = 0;

            var referenceField = new ObjectField
            {
                objectType = referenceType,
                allowSceneObjects = false
            };
            referenceField.style.flexGrow = 1;
            referenceField.style.flexShrink = 1;
            referenceField.style.minWidth = 0;
            referenceField.style.height = EditorGUIUtility.singleLineHeight;
            referenceField.style.marginTop = referenceField.style.marginBottom = 0;
            referenceField.SetValueWithoutNotify(property.objectReferenceValue);
            referenceField.RegisterValueChangedCallback(evt =>
                AssignReference(evt.newValue));

            row.Add(referenceField);
            row.Add(EditToggle);
            Add(row);
            Add(Details);
            RefreshReference();
        }

        void AssignReference(Object reference)
        {
            if (reference != null && !referenceType.IsInstanceOfType(reference))
                return;

            SerializedObject.Update();
            var property = SerializedObject.FindProperty(PropertyPath);
            property.objectReferenceValue = reference;
            if (reference == null)
                property.isExpanded = false;
            SerializedObject.ApplyModifiedProperties();
            RefreshReference();
        }

        void RefreshReference()
        {
            var property = SerializedObject.FindProperty(PropertyPath);
            var reference = property?.objectReferenceValue;
            EditToggle.SetEnabled(reference != null);
            RefreshExpansion();
        }

        internal override void RefreshExpansion()
        {
            base.RefreshExpansion();

            var property = SerializedObject.FindProperty(PropertyPath);
            var reference = property?.objectReferenceValue;
            if (reference == null || !property.isExpanded)
            {
                displayedReference = null;
                Details.Clear();
                return;
            }

            if (displayedReference == reference && Details.childCount > 0)
                return;

            displayedReference = reference;
            Details.Clear();
            var inspector = new InspectorElement(reference);
            Details.Add(inspector);
            inspector.RegisterCallback<AttachToPanelEvent>(_ =>
                inspector.schedule.Execute(() =>
                    HideScriptFields(inspector)));
        }

        static void HideScriptFields(VisualElement inspector)
        {
            inspector.Query<PropertyField>().ForEach(field =>
            {
                if (field.bindingPath == UIToolkitUtils.ScriptPropertyName)
                    field.style.display = DisplayStyle.None;
            });
        }
    }
}
