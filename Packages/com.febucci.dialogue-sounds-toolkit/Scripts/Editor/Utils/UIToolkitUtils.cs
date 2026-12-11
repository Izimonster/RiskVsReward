using System.Reflection;
using Febucci.DialogueSounds;
using Febucci.DialogueSounds.EditorTools;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Febucci.DialogueSounds.Drawers
{
    public static class UIToolkitUtils
    {
        #region Constants and Shared Styles

        public const string SingleSliderElementName = "single-slider";
        internal const string ScriptPropertyName = "m_Script";
        internal const string ToggleCheckmarkClassName = "unity-toggle__checkmark";
        internal const string EditButtonText = "Edit";
        internal const string AssetFileExtension = "asset";

        public static readonly Color ComponentBackgroundColor =
            new Color32(0x3E, 0x3E, 0x3E, 0xFF);
        public static readonly Color MainControlsBackgroundColor =
            new Color32(0x38, 0x38, 0x38, 0xFF);
        public static readonly Color SubControlsBackgroundColor =
            new Color32(0x30, 0x30, 0x30, 0xFF);

        private const string TrackerUssClassName =
            "unity-base-slider__tracker";
        private const string DraggerUssClassName =
            "unity-base-slider__dragger";
        private const string LinkedReferenceTooltip = "Using linked asset";
        private const string LocalReferenceTooltip = "Using local data";
        private const string SaveReferenceTooltip = "save this configuration as a scriptable object, that you can reuse and share with other objects";
        private const string PropertyEditorTypeName = "UnityEditor.PropertyEditor";

        private static readonly System.Type PropertyEditorType =
            typeof(EditorWindow).Assembly.GetType(PropertyEditorTypeName);
        private static readonly MethodInfo GetInspectedObjectMethod =
            PropertyEditorType.GetMethod(
                "GetInspectedObject",
                BindingFlags.Instance | BindingFlags.NonPublic);

        #endregion

        public static void ApplySubControlsBoxStyle(VisualElement root)
        {
            root.style.minWidth = 0;
            root.style.backgroundColor = SubControlsBackgroundColor;
            root.style.marginTop = root.style.marginBottom = 2;
            root.style.marginLeft = root.style.marginRight = 2;
            root.style.paddingLeft = root.style.paddingRight = 4;
            root.style.paddingTop = root.style.paddingBottom = 4;
        }

        #region Titles and Sections

        public static VisualElement CreateTitle(string titleText)
        {
            var titleLabel = new Label(titleText);
            titleLabel.style.flexGrow = 1;
            titleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            titleLabel.style.fontSize = 16;
            titleLabel.style.color = new StyleColor(new Color(0.85f, 0.85f, 0.85f));
            titleLabel.pickingMode = PickingMode.Ignore;

            return titleLabel;
        }

        private static VisualElement CreateHeader(
            string headerText,
            VisualElement trailingContent)
        {
            var container = new VisualElement();

            var header = new VisualElement();
            header.style.marginTop = 8;
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.backgroundColor =
                new StyleColor(ComponentBackgroundColor);
            header.style.paddingTop = header.style.paddingBottom = 3;
            header.style.paddingLeft = 0;
            header.style.paddingRight = 8;
            header.style.borderBottomLeftRadius = header.style.borderBottomRightRadius
                = header.style.borderTopRightRadius = header.style.borderTopLeftRadius = 3;

            var headerLabel = new Label(headerText);
            headerLabel.style.flexGrow = 1;
            headerLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            headerLabel.style.fontSize = 12;
            headerLabel.style.color = new StyleColor(new Color(0.85f, 0.85f, 0.85f));
            headerLabel.pickingMode = PickingMode.Ignore;
            header.Add(headerLabel);

            if (trailingContent != null)
                header.Add(trailingContent);

            container.Add(header);

            return container;
        }

        public static VisualElement CreateSection(
            string headerText,
            VisualElement headerContent,
            params VisualElement[] content)
        {
            var section = new VisualElement();
            section.Add(CreateHeader(headerText, headerContent));

            var contentContainer = new VisualElement();

            foreach (var element in content)
                contentContainer.Add(element);

            section.Add(contentContainer);
            return section;
        }

        public static VisualElement CreateDivider()
        {
            var divider = new VisualElement();
            divider.style.height = 1;
            divider.style.flexShrink = 0;
            divider.style.backgroundColor =
                new StyleColor(SubControlsBackgroundColor);
            return divider;
        }

        #endregion

        #region Sliders

        public static VisualElement RandomFloatSlider(
            string title,
            float lowValue,
            float middleValue,
            float highValue,
            SerializedProperty valueProperty,
            SerializedProperty randomProperty,
            SerializedProperty minProperty,
            SerializedProperty maxProperty)
        {
            var input = new VisualElement();
            var singleSlider = CreateSingleSlider(
                lowValue, middleValue, highValue, valueProperty.floatValue, valueProperty);
            var rangeSlider = CreateDoubleSlider(
                lowValue, middleValue, highValue, minProperty.floatValue, maxProperty.floatValue,
                minProperty, maxProperty);
            input.Add(singleSlider);
            input.Add(rangeSlider);

            var field = new AlignedVisualElementField(title, input);
            input.style.flexGrow = 1;
            input.style.minWidth = 0;
            field.labelElement.text = string.Empty;
            field.labelElement.style.flexDirection = FlexDirection.Row;
            field.labelElement.style.alignItems = Align.Center;
            var titleLabel = new Label(title);
            titleLabel.style.marginLeft = titleLabel.style.marginRight = 0;
            titleLabel.style.flexGrow = 1;
            titleLabel.style.flexShrink = 1;
            titleLabel.style.minWidth = 0;
            field.labelElement.Add(titleLabel);

            var randomToggle = new Toggle { tooltip = randomProperty.tooltip };
            randomToggle.style.marginLeft = 4;
            randomToggle.style.marginRight = 0;
            randomToggle.style.flexShrink = 0;
            randomToggle.Q(className: ToggleCheckmarkClassName).style.display = DisplayStyle.None;
            var dice = new VisualElement { pickingMode = PickingMode.Ignore };
            dice.style.width = dice.style.height = 14;
            dice.style.rotate = new Rotate(-15);
            randomToggle.Add(dice);
            dice.generateVisualContent += context =>
            {
                var painter = context.painter2D;
                painter.strokeColor = randomToggle.value
                    ? new Color(0.9f, 0.9f, 0.9f)
                    : new Color(0.3f, 0.3f, 0.3f);
                painter.fillColor = painter.strokeColor;
                painter.lineWidth = 1.5f;
                painter.BeginPath();
                painter.MoveTo(new Vector2(1, 1));
                painter.LineTo(new Vector2(13, 1));
                painter.LineTo(new Vector2(13, 13));
                painter.LineTo(new Vector2(1, 13));
                painter.ClosePath();
                painter.Stroke();
                for (var i = 0; i < 3; i++)
                {
                    painter.BeginPath();
                    painter.Arc(new Vector2(4 + i * 3, 4 + i * 3), 1, 0, 360);
                    painter.Fill();
                }
            };
            field.labelElement.Add(randomToggle);
            randomToggle.BindProperty(randomProperty);

            void Refresh(bool random)
            {
                singleSlider.style.display = random ? DisplayStyle.None : DisplayStyle.Flex;
                rangeSlider.style.display = random ? DisplayStyle.Flex : DisplayStyle.None;
                dice.MarkDirtyRepaint();
            }

            randomToggle.RegisterValueChangedCallback(evt => Refresh(evt.newValue));
            field.TrackPropertyValue(randomProperty, property => Refresh(property.boolValue));
            Refresh(randomProperty.boolValue);
            return field;
        }

        public static VisualElement CreateSingleSlider(
            float lowValue,
            float middleValue,
            float highValue,
            float currentValue,
            SerializedProperty property = null)
        {
            var container = new VisualElement();
            if (property != null)
                container.tooltip = property.tooltip;
            container.style.flexDirection = FlexDirection.Row;
            container.style.alignItems = Align.Center;

            var slider = new Slider(0f, 1f)
            {
                name = SingleSliderElementName
            };
            slider.style.flexGrow = 1;
            slider.style.marginRight = 4;

            var tracker = slider.Q(className: TrackerUssClassName);
            var handle = slider.Q(className: DraggerUssClassName);
            var selectedRange = CreateSelectedRange(tracker);

            var valueField = CreateValueField();

            void RefreshSelectedRange() =>
                UpdateSelectedRange(tracker, selectedRange, handle);

            void Refresh(float value)
            {
                value = Mathf.Clamp(value, lowValue, highValue);
                slider.SetValueWithoutNotify(ValueToSliderPosition(
                    value, lowValue, middleValue, highValue));
                valueField.SetValueWithoutNotify(value);
                RefreshSelectedRange();
            }

            void SetValue(float value)
            {
                value = Mathf.Clamp(value, lowValue, highValue);
                Refresh(value);

                if (property == null)
                    return;

                property.floatValue = value;
                property.serializedObject.ApplyModifiedProperties();
            }

            slider.RegisterValueChangedCallback(evt => SetValue(SliderPositionToValue(
                evt.newValue, lowValue, middleValue, highValue)));
            valueField.RegisterValueChangedCallback(evt => SetValue(evt.newValue));

            if (property != null)
            {
                container.TrackPropertyValue(property, trackedProperty =>
                {
                    var trackedValue = trackedProperty.floatValue;
                    container.schedule.Execute(() => Refresh(trackedValue));
                });
            }

            container.Add(slider);
            container.Add(valueField);

            container.RegisterCallback<GeometryChangedEvent>(
                _ => RefreshSelectedRange());

            Refresh(currentValue);
            return container;
        }


        public static VisualElement CreateDoubleSlider(
            float lowValue,
            float middleValue,
            float highValue,
            float currentMinValue,
            float currentMaxValue,
            SerializedProperty minProperty = null,
            SerializedProperty maxProperty = null)
        {
            var container = new VisualElement();
            container.style.flexDirection = FlexDirection.Row;
            container.style.alignItems = Align.Center;

            var minValueField = CreateValueField();
            var maxValueField = CreateValueField();
            var slider = new MinMaxSlider(0f, 1f, 0f, 1f);
            slider.style.flexGrow = 1;
            slider.style.minWidth = 0;
            slider.style.marginLeft = slider.style.marginRight = 4;

            var currentMin = Mathf.Clamp(currentMinValue, lowValue, highValue);
            var currentMax = Mathf.Clamp(currentMaxValue, currentMin, highValue);

            void RefreshDisplay()
            {
                slider.SetValueWithoutNotify(new Vector2(
                    ValueToSliderPosition(currentMin, lowValue, middleValue, highValue),
                    ValueToSliderPosition(currentMax, lowValue, middleValue, highValue)));
                minValueField.SetValueWithoutNotify(currentMin);
                maxValueField.SetValueWithoutNotify(currentMax);
            }

            void Refresh()
            {
                currentMin = Mathf.Clamp(minProperty?.floatValue ?? currentMin, lowValue, highValue);
                currentMax = Mathf.Clamp(maxProperty?.floatValue ?? currentMax, currentMin, highValue);
                RefreshDisplay();
            }

            void SetRange(float min, float max)
            {
                currentMin = Mathf.Clamp(min, lowValue, highValue);
                currentMax = Mathf.Clamp(max, currentMin, highValue);
                RefreshDisplay();

                if (minProperty != null)
                    minProperty.floatValue = currentMin;
                if (maxProperty != null)
                    maxProperty.floatValue = currentMax;
                minProperty?.serializedObject.ApplyModifiedProperties();
                if (maxProperty != null && maxProperty.serializedObject != minProperty?.serializedObject)
                    maxProperty.serializedObject.ApplyModifiedProperties();
            }

            slider.RegisterValueChangedCallback(evt => SetRange(
                SliderPositionToValue(evt.newValue.x, lowValue, middleValue, highValue),
                SliderPositionToValue(evt.newValue.y, lowValue, middleValue, highValue)));
            minValueField.RegisterValueChangedCallback(evt =>
                SetRange(Mathf.Min(evt.newValue, currentMax), currentMax));
            maxValueField.RegisterValueChangedCallback(evt =>
                SetRange(currentMin, Mathf.Max(evt.newValue, currentMin)));

            if (minProperty != null)
                container.TrackPropertyValue(minProperty, _ => Refresh());
            if (maxProperty != null)
                container.TrackPropertyValue(maxProperty, _ => Refresh());

            container.Add(minValueField);
            container.Add(slider);
            container.Add(maxValueField);
            Refresh();

            return container;
        }

        private static float SliderPositionToValue(
            float sliderPosition,
            float lowValue,
            float middleValue,
            float highValue)
        {
            var normalizedMiddle = Mathf.InverseLerp(lowValue, highValue, middleValue);
            var exponent = Mathf.Log(normalizedMiddle, 0.5f);
            return Mathf.Lerp(lowValue, highValue, Mathf.Pow(sliderPosition, exponent));
        }

        private static float ValueToSliderPosition(
            float value,
            float lowValue,
            float middleValue,
            float highValue)
        {
            var normalizedMiddle = Mathf.InverseLerp(lowValue, highValue, middleValue);
            var exponent = Mathf.Log(normalizedMiddle, 0.5f);
            var normalizedValue = Mathf.InverseLerp(lowValue, highValue, value);
            return Mathf.Pow(normalizedValue, 1f / exponent);
        }


        private static VisualElement CreateSelectedRange(
            VisualElement tracker)
        {
            var selectedRange = new VisualElement
            {
                pickingMode = PickingMode.Ignore
            };
            selectedRange.style.position = Position.Absolute;
            selectedRange.style.top = 0;
            selectedRange.style.bottom = 0;
            selectedRange.style.backgroundColor = new Color(0.49f, 0.49f, 0.49f);
            tracker.Add(selectedRange);
            return selectedRange;
        }

        private static void UpdateSelectedRange(
            VisualElement tracker,
            VisualElement selectedRange,
            VisualElement handle)
        {
            var handlePosition = tracker.WorldToLocal(handle.worldBound.center).x;

            var left = Mathf.Clamp(
                Mathf.Min(0, handlePosition),
                0,
                tracker.layout.width);
            var right = Mathf.Clamp(
                Mathf.Max(0, handlePosition),
                0,
                tracker.layout.width);

            selectedRange.style.left = left;
            selectedRange.style.width = right - left;
        }

        private static FloatField CreateValueField(bool isReadOnly = false)
        {
            var field = new FloatField();
            field.isReadOnly = isReadOnly;
            field.style.width = 50;
            field.style.flexShrink = 0;
            return field;
        }

        #endregion

        #region Fields and Property Binding

        public static void RemoveFoldoutIndent(VisualElement root)
        {
            root.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(
                (DialogueSoundsToolkitMetadata.PackageAssetsRoot + "/Scripts/Editor/Utils/FlatInspector.uss")));
        }

        public static VisualElement CreateAlignedField(
            string labelText,
            VisualElement input,
            string tooltip = null)
        {
            input.style.flexGrow = 1;
            input.style.flexShrink = 1;

            return new AlignedVisualElementField(labelText, input)
            {
                tooltip = tooltip
            };
        }

        public static Toggle CreateToggle(
            string labelText,
            SerializedProperty property = null)
        {
            var toggle = new Toggle(labelText);
            if (property != null)
                toggle.tooltip = property.tooltip;
            toggle.AddToClassList(BaseField<bool>.alignedFieldUssClassName);
            if (property != null)
                toggle.BindProperty(property);

            return toggle;
        }

        public static VisualElement CreateReferenceHeader(
            string title,
            SerializedProperty referenceProperty,
            System.Type referenceType,
            VisualElement referenceInput = null,
            System.Action saveLocal = null,
            System.Func<bool> canSaveLocal = null)
        {
            var referenceField = referenceInput;
            if (referenceField == null)
            {
                var objectField = new ObjectField
                {
                    objectType = referenceType,
                    allowSceneObjects = false,
                    tooltip = referenceProperty.tooltip
                };
                objectField.BindProperty(referenceProperty);
                referenceField = objectField;
            }

            var referenceControls = new VisualElement();
            referenceControls.style.flexDirection = FlexDirection.Row;
            referenceControls.style.alignItems = Align.Center;
            referenceControls.style.width = Length.Percent(50);
            referenceControls.style.minWidth = 0;
            referenceControls.style.flexShrink = 1;
            referenceField.style.flexGrow = 1;
            referenceField.style.flexShrink = 1;
            referenceField.style.minWidth = 0;
            referenceField.style.marginLeft = referenceField.style.marginRight = 0;
            referenceControls.Add(referenceField);
            var serializedObject = referenceProperty.serializedObject;
            var referencePath = referenceProperty.propertyPath;
            var editButton = new Button(() =>
            {
                var asset = serializedObject.FindProperty(referencePath).objectReferenceValue;
                if (asset == null || IsPropertyEditorOpen(asset))
                    return;

                EditorUtility.OpenPropertyEditor(asset);
            }) { text = EditButtonText };
            editButton.style.flexShrink = 0;
            editButton.style.height = EditorGUIUtility.singleLineHeight;
            editButton.style.marginTop = editButton.style.marginBottom = 0;
            referenceControls.Add(editButton);
            Button saveButton = null;
            if (saveLocal != null)
            {
                saveButton = new Button(saveLocal)
                {
                    tooltip = L10n.Tr(SaveReferenceTooltip)
                };
                var saveIcon = new Image { image = EditorGUIUtility.IconContent("SaveAs").image };
                saveIcon.style.width = saveIcon.style.height = 14;
                saveButton.Add(saveIcon);
                saveButton.style.flexShrink = 0;
                saveButton.style.width = saveButton.style.height = EditorGUIUtility.singleLineHeight;
                saveButton.style.paddingLeft = saveButton.style.paddingRight = 0;
                saveButton.style.paddingTop = saveButton.style.paddingBottom = 0;
                saveButton.style.marginTop = saveButton.style.marginBottom = 0;
                referenceControls.Add(saveButton);
            }

            var header = CreateHeader(title, referenceControls);
            var row = header[0];
            row.style.justifyContent = Justify.SpaceBetween;
            var label = row.Q<Label>();
            label.style.flexGrow = 0;
            label.style.flexShrink = 1;
            label.style.minWidth = 0;
            label.style.marginLeft = label.style.marginRight = 0;

            var statusBadge = new Label();
            statusBadge.style.marginLeft = statusBadge.style.marginRight = 4;
            statusBadge.style.paddingLeft = statusBadge.style.paddingRight = 6;
            statusBadge.style.paddingTop = statusBadge.style.paddingBottom = 2;
            statusBadge.style.borderTopLeftRadius = statusBadge.style.borderTopRightRadius
                = statusBadge.style.borderBottomLeftRadius = statusBadge.style.borderBottomRightRadius = 4;
            statusBadge.style.unityTextAlign = TextAnchor.MiddleCenter;
            statusBadge.style.unityFontStyleAndWeight = FontStyle.Bold;
            statusBadge.style.fontSize = 11;
            statusBadge.style.flexShrink = 0;
            row.Insert(1, statusBadge);

            var spacer = new VisualElement();
            spacer.style.flexGrow = 1;
            spacer.style.minWidth = 0;
            row.Insert(2, spacer);

            void Refresh(SerializedProperty property)
            {
                var hasReference = property.objectReferenceValue != null;
                statusBadge.text = hasReference
                    ? "linked"
                    : "local";
                statusBadge.style.backgroundColor = hasReference
                    ? new StyleColor(new Color32(0xE3, 0x77, 0x39, 0xFF))
                    : new StyleColor(new Color32(0x6C, 0x75, 0x7D, 0xFF));
                statusBadge.style.color = hasReference
                    ? new StyleColor(new Color32(0x21, 0x21, 0x21, 0xFF))
                    : new StyleColor(Color.white);
                statusBadge.tooltip = hasReference
                    ? LinkedReferenceTooltip
                    : LocalReferenceTooltip;
                editButton.style.display = hasReference ? DisplayStyle.Flex : DisplayStyle.None;
                if (saveButton != null)
                {
                    saveButton.style.display = hasReference ? DisplayStyle.None : DisplayStyle.Flex;
                    saveButton.SetEnabled(!hasReference && (canSaveLocal?.Invoke() ?? true));
                }
            }

            header.TrackPropertyValue(referenceProperty, Refresh);
            Refresh(referenceProperty);
            return header;
        }

        private static bool IsPropertyEditorOpen(Object asset)
        {
            foreach (var propertyEditor in Resources.FindObjectsOfTypeAll(PropertyEditorType))
            {
                var inspectedObject = GetInspectedObjectMethod.Invoke(
                    propertyEditor,
                    null) as Object;
                if (inspectedObject == asset)
                    return true;
            }

            return false;
        }

        public static VisualElement CreateReferenceWithNullFallback(
            string title,
            SerializedProperty referenceProperty,
            System.Type referenceType,
            SerializedProperty fallbackProperty,
            string referenceDataPropertyName,
            VisualElement fallbackHiddenElement = null)
        {
            var container = new VisualElement();
            var fallbackField = new PropertyField(fallbackProperty);
            fallbackField.tooltip = fallbackProperty.tooltip;
            RemoveFoldoutIndent(container);
            var serializedObject = referenceProperty.serializedObject;
            var referencePath = referenceProperty.propertyPath;
            var fallbackPath = fallbackProperty.propertyPath;
            container.Add(CreateReferenceHeader(title, referenceProperty, referenceType,
                saveLocal: () => SaveLocalReference(serializedObject, referencePath,
                    fallbackPath, referenceType, referenceDataPropertyName, title)));
            container.Add(fallbackField);
            if (fallbackHiddenElement != null)
                container.Add(fallbackHiddenElement);

            void Refresh(SerializedProperty property)
            {
                var useFallback = property.objectReferenceValue == null;
                fallbackField.style.display = useFallback ? DisplayStyle.Flex : DisplayStyle.None;
                if (fallbackHiddenElement != null)
                    fallbackHiddenElement.style.display = useFallback ? DisplayStyle.None : DisplayStyle.Flex;
            }

            container.TrackPropertyValue(referenceProperty, Refresh);
            Refresh(referenceProperty);
            return container;
        }

        static void SaveLocalReference(
            SerializedObject serializedObject,
            string referencePath,
            string fallbackPath,
            System.Type referenceType,
            string referenceDataPropertyName,
            string title)
        {
            var path = EditorUtility.SaveFilePanelInProject(
                string.Format(L10n.Tr("Save {0}"), title),
                $"{title}.{AssetFileExtension}",
                AssetFileExtension,
                string.Format(L10n.Tr("Choose where to save the reusable {0}."), title));
            if (string.IsNullOrEmpty(path))
                return;

            serializedObject.ApplyModifiedProperties();
            var asset = ScriptableObject.CreateInstance(referenceType);
            AssetDatabase.CreateAsset(asset, path);
            var assetSerializedObject = new SerializedObject(asset);
            assetSerializedObject.FindProperty(referenceDataPropertyName).boxedValue =
                serializedObject.FindProperty(fallbackPath).boxedValue;
            assetSerializedObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);

            serializedObject.FindProperty(referencePath).objectReferenceValue = asset;
            serializedObject.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            EditorGUIUtility.PingObject(asset);
        }

        private sealed class AlignedVisualElementField : BaseField<bool>
        {
            public AlignedVisualElementField(
                string labelText,
                VisualElement input)
                : base(labelText, input)
            {
                AddToClassList(alignedFieldUssClassName);
            }
        }

        #endregion

        #region Information Boxes

        public static VisualElement CreatePreviewMuteWarning()
        {
            var warning = CreateWarningBox(L10n.Tr(
                DialogueSoundPreviewController.AudioMuteWarningText));
            void Refresh() => warning.style.display = DialogueSoundPreviewController.IsAudioMuted
                ? DisplayStyle.Flex : DisplayStyle.None;

            warning.RegisterCallback<AttachToPanelEvent>(_ =>
            {
                DialogueSoundPreviewController.AudioMuteChanged += Refresh;
                Refresh();
            });
            warning.RegisterCallback<DetachFromPanelEvent>(_ =>
                DialogueSoundPreviewController.AudioMuteChanged -= Refresh);
            Refresh();
            return warning;
        }

        public static VisualElement CreateInfoBox(string text)
        {
            return CreateMessageBox(
                text,
                SubControlsBackgroundColor,
                new Color(0.7f, 0.7f, 0.7f),
                verticalPadding: 4,
                cornerRadius: 2,
                wrapText: false);
        }

        public static VisualElement CreateWarningBox(string text)
        {
            return CreateMessageBox(
                text,
                new Color(0.65f, 0.39f, 0.04f),
                new Color(0.95f, 0.86f, 0.67f),
                verticalPadding: 5,
                cornerRadius: 3,
                wrapText: true);
        }

        private static VisualElement CreateMessageBox(
            string text,
            Color backgroundColor,
            Color textColor,
            float verticalPadding,
            float cornerRadius,
            bool wrapText)
        {
            var label = new Label(text);
            label.style.backgroundColor = new StyleColor(backgroundColor);
            label.style.color = new StyleColor(textColor);
            if (wrapText)
                label.style.whiteSpace = WhiteSpace.Normal;
            label.style.paddingTop = verticalPadding;
            label.style.paddingBottom = verticalPadding;
            label.style.paddingLeft = 6;
            label.style.paddingRight = 6;
            label.style.borderTopLeftRadius = cornerRadius;
            label.style.borderTopRightRadius = cornerRadius;
            label.style.borderBottomLeftRadius = cornerRadius;
            label.style.borderBottomRightRadius = cornerRadius;
            return label;
        }

        #endregion
    }
}
