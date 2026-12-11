using Febucci.DialogueSounds;
using Febucci.DialogueSounds.EditorTools;
using Febucci.DialogueSounds.SoundClips;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using SelectionMode = Febucci.DialogueSounds.SoundClips.SelectionMode;

namespace Febucci.DialogueSounds.Drawers
{
    [CustomPropertyDrawer(typeof(SoundClipReference))]
    public sealed class SoundClipReferencePropertyDrawer : PropertyDrawer
    {
        private const string ClipsArrayDataPathMarker =
            "." + nameof(MultiSoundClip.clips) + ".Array.data[";
        private const string RoundTripFloatFormat = "R";
        private static readonly string WeightIconPath =
            DialogueSoundsToolkitMetadata.PackageAssetsRoot +
            "/Scripts/Editor/Icons/Weight.png";

        static Texture2D WeightIcon =>
            AssetDatabase.LoadAssetAtPath<Texture2D>(WeightIconPath);

        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var serializedObject = property.serializedObject;
            var propertyPath = property.propertyPath;
            var arrayMarker = propertyPath.LastIndexOf(
                ClipsArrayDataPathMarker,
                System.StringComparison.Ordinal);
            var indexStart = arrayMarker + ClipsArrayDataPathMarker.Length;
            var index = int.Parse(propertyPath.Substring(indexStart, propertyPath.Length - indexStart - 1));
            var ownerPath = propertyPath.Substring(0, arrayMarker);
            var root = new ExpandableReferenceField(property);
            UIToolkitUtils.RemoveFoldoutIndent(root);
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.height = EditorGUIUtility.singleLineHeight;
            row.style.minWidth = 0;
            var delayProperty = property.FindPropertyRelative(
                nameof(SoundClipReference.delay));
            row.Add(CreateCompactFloatField(
                delayProperty,
                value => value.ToString(RoundTripFloatFormat) + " " + L10n.Tr("s delay"),
                value => Mathf.Clamp(
                    value,
                    SoundClipReference.MinimumDelaySeconds,
                    SoundClipReference.MaximumDelaySeconds)));

            var weights = serializedObject.FindProperty(
                ownerPath + "." + nameof(SelectorSoundClip.clipWeights));
            if (weights != null && index < weights.arraySize)
            {
                var mode = serializedObject.FindProperty(
                    ownerPath + "." + nameof(SelectorSoundClip.mode));
                var weightContainer = CreateCompactFloatField(
                    weights.GetArrayElementAtIndex(index),
                    value => value.ToString(RoundTripFloatFormat),
                    width: 60,
                    icon: WeightIcon);

                void RefreshWeightVisibility(SerializedProperty currentMode)
                {
                    weightContainer.style.display = currentMode.intValue ==
                        (int)SelectionMode.RANDOM_WEIGHTED
                            ? DisplayStyle.Flex
                            : DisplayStyle.None;
                }

                weightContainer.TrackPropertyValue(mode, RefreshWeightVisibility);
                RefreshWeightVisibility(mode);
                row.Add(weightContainer);
            }

            SoundClipReference CurrentReference()
            {
                var owner = serializedObject.FindProperty(ownerPath)?.managedReferenceValue as MultiSoundClip;
                return index < owner?.Clips.Count ? owner.Clips[index] : null;
            }

            var sourceField = new SoundClipSourceField(
                serializedObject,
                typeof(Object),
                () =>
                {
                    var current = serializedObject.FindProperty(propertyPath);
                    var shared = current?.FindPropertyRelative(
                        nameof(SoundClipReference.sharedClip)).objectReferenceValue;
                    return shared != null ? shared : current?.FindPropertyRelative(
                        nameof(SoundClipReference.audioClip)).objectReferenceValue;
                },
                source =>
                {
                    var current = serializedObject.FindProperty(propertyPath);
                    current.FindPropertyRelative(
                        nameof(SoundClipReference.audioClip)).objectReferenceValue = source as AudioClip;
                    current.FindPropertyRelative(
                        nameof(SoundClipReference.sharedClip)).objectReferenceValue = source as SoundClipAsset;
                },
                () => CurrentReference()?.SharedClip?.GetClip(),
                () =>
                {
                    var reference = CurrentReference();
                    return reference != null && DialogueSoundPreviewController.Preview(reference);
                },
                () => root.RequestExpansion(true),
                CurrentReference);
            sourceField.style.flexGrow = 1;
            row.Insert(0, sourceField.PlayButton);
            row.Add(sourceField);
            row.Add(root.EditToggle);
            sourceField.ProgressBar.style.bottom = StyleKeyword.Auto;
            sourceField.ProgressBar.style.height = EditorGUIUtility.singleLineHeight + 8;
            root.Add(sourceField.ProgressBar);
            root.Add(row);

            var details = root.Details;
            details.Add(new PropertyField(
                property.FindPropertyRelative(nameof(SoundClipReference.settings)),
                ""));
            root.RefreshExpansion();
            root.Add(details);

            return root;
        }

        static VisualElement CreateCompactFloatField(
            SerializedProperty property,
            System.Func<float, string> formatValue,
            System.Func<float, float> sanitizeValue = null,
            float width = 105,
            Texture2D icon = null)
        {
            const float DragButtonWidth = 16;
            const float ElementSpacing = 1;
            var serializedObject = property.serializedObject;
            var propertyPath = property.propertyPath;
            var container = new VisualElement { tooltip = property.tooltip };
            container.style.width = width + DragButtonWidth + ElementSpacing;
            container.style.flexShrink = 0;
            container.style.flexDirection = FlexDirection.Row;
            container.style.marginRight = 4;

            var dragButton = new Button();
            dragButton.style.width = DragButtonWidth;
            dragButton.style.height = EditorGUIUtility.singleLineHeight;
            dragButton.style.flexShrink = 0;
            dragButton.style.paddingLeft = dragButton.style.paddingRight = 0;
            dragButton.style.paddingTop = dragButton.style.paddingBottom = 0;
            dragButton.style.marginLeft = dragButton.style.marginRight = 0;
            dragButton.style.marginTop = dragButton.style.marginBottom = 0;
            dragButton.style.borderTopWidth = dragButton.style.borderBottomWidth = 0;
            dragButton.style.borderLeftWidth = dragButton.style.borderRightWidth = 0;
            dragButton.style.borderTopLeftRadius = dragButton.style.borderBottomLeftRadius = 3;
            dragButton.style.borderTopRightRadius = dragButton.style.borderBottomRightRadius = 0;
            dragButton.style.backgroundColor = EditorGUIUtility.isProSkin
                ? new Color(0.28f, 0.28f, 0.28f)
                : new Color(0.7f, 0.7f, 0.7f);
            dragButton.AddToClassList(
                BaseField<float>.labelDraggerVariantUssClassName);

            var dotPattern = new VisualElement { pickingMode = PickingMode.Ignore };
            dotPattern.style.position = Position.Absolute;
            dotPattern.style.width = 6;
            dotPattern.style.height = 10;
            dotPattern.style.left = (DragButtonWidth - 6) * 0.5f;
            dotPattern.style.top = (EditorGUIUtility.singleLineHeight - 10) * 0.5f;
            dotPattern.style.flexDirection = FlexDirection.Row;
            dotPattern.style.justifyContent = Justify.SpaceBetween;
            var dotColor = EditorGUIUtility.isProSkin
                ? new Color(0.72f, 0.72f, 0.72f)
                : new Color(0.22f, 0.22f, 0.22f);
            for (var columnIndex = 0; columnIndex < 2; columnIndex++)
            {
                var dotColumn = new VisualElement { pickingMode = PickingMode.Ignore };
                dotColumn.style.width = 2;
                dotColumn.style.height = 10;
                dotColumn.style.justifyContent = Justify.SpaceBetween;
                for (var rowIndex = 0; rowIndex < 3; rowIndex++)
                {
                    var dot = new VisualElement { pickingMode = PickingMode.Ignore };
                    dot.style.width = dot.style.height = 2;
                    dot.style.borderTopLeftRadius = dot.style.borderTopRightRadius = 1;
                    dot.style.borderBottomLeftRadius = dot.style.borderBottomRightRadius = 1;
                    dot.style.backgroundColor = dotColor;
                    dotColumn.Add(dot);
                }
                dotPattern.Add(dotColumn);
            }
            dragButton.Add(dotPattern);

            var valueButton = new Button();
            valueButton.style.height = EditorGUIUtility.singleLineHeight;
            valueButton.style.flexGrow = 1;
            valueButton.style.minWidth = 0;
            valueButton.style.paddingLeft = icon == null ? 10 : 6;
            valueButton.style.paddingRight = icon == null ? 10 : 22;
            valueButton.style.paddingTop = valueButton.style.paddingBottom = 0;
            valueButton.style.marginLeft = ElementSpacing;
            valueButton.style.marginRight = 0;
            valueButton.style.marginTop = valueButton.style.marginBottom = 0;
            valueButton.style.borderTopWidth = valueButton.style.borderBottomWidth = 0;
            valueButton.style.borderLeftWidth = valueButton.style.borderRightWidth = 0;
            valueButton.style.borderTopLeftRadius = valueButton.style.borderBottomLeftRadius = 0;
            valueButton.style.borderTopRightRadius = valueButton.style.borderBottomRightRadius = 3;
            valueButton.style.unityTextAlign = TextAnchor.MiddleRight;
            if (icon != null)
            {
                var iconImage = new Image
                {
                    image = icon,
                    scaleMode = ScaleMode.ScaleToFit,
                    pickingMode = PickingMode.Ignore
                };
                iconImage.style.position = Position.Absolute;
                iconImage.style.width = iconImage.style.height = 13;
                iconImage.style.right = 5;
                iconImage.style.top =
                    (EditorGUIUtility.singleLineHeight - 13) * 0.5f;
                valueButton.Add(iconImage);
            }

            var editField = new FloatField
            {
                isDelayed = true,
                formatString = RoundTripFloatFormat
            };
            editField.style.height = EditorGUIUtility.singleLineHeight;
            editField.style.flexGrow = 1;
            editField.style.minWidth = 0;
            editField.style.marginLeft = ElementSpacing;
            editField.style.marginRight = 0;
            editField.style.marginTop = editField.style.marginBottom = 0;
            editField.style.display = DisplayStyle.None;
            editField.Q(className: "unity-base-text-field__input").style.unityTextAlign =
                TextAnchor.MiddleRight;

            var dragField = new FloatField { formatString = RoundTripFloatFormat };
            dragField.style.display = DisplayStyle.None;
            container.Add(dragButton);
            container.Add(valueButton);
            container.Add(editField);
            container.Add(dragField);

            void Refresh()
            {
                var rawValue = serializedObject.FindProperty(propertyPath).floatValue;
                var value = sanitizeValue?.Invoke(rawValue) ?? rawValue;
                valueButton.text = formatValue(value);
                editField.SetValueWithoutNotify(value);
                dragField.SetValueWithoutNotify(value);
            }

            void SetValue(float value)
            {
                serializedObject.Update();
                serializedObject.FindProperty(propertyPath).floatValue =
                    sanitizeValue?.Invoke(value) ?? value;
                serializedObject.ApplyModifiedProperties();
            }

            void BeginEditing()
            {
                valueButton.style.display = DisplayStyle.None;
                editField.style.display = DisplayStyle.Flex;
                editField.schedule.Execute(() =>
                {
                    editField.Focus();
                    editField.SelectAll();
                });
            }

            void FinishEditing()
            {
                if (editField.style.display == DisplayStyle.None)
                    return;

                editField.style.display = DisplayStyle.None;
                valueButton.style.display = DisplayStyle.Flex;
                Refresh();
            }

            valueButton.clicked += BeginEditing;
            dragButton.clickable.activators.Clear();
            var dragger = new FieldMouseDragger<float>(dragField);
            dragger.SetDragZone(dragButton);
            dragField.RegisterValueChangedCallback(evt =>
            {
                SetValue(evt.newValue);
                Refresh();
            });
            editField.RegisterValueChangedCallback(evt =>
            {
                SetValue(evt.newValue);
                FinishEditing();
            });
            editField.RegisterCallback<FocusOutEvent>(
                _ => editField.schedule.Execute(FinishEditing));
            editField.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
                    editField.schedule.Execute(FinishEditing);
            });
            container.TrackPropertyValue(property, _ => Refresh());
            Refresh();

            return container;
        }
    }

}
