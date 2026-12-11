using Febucci.DialogueSounds;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Febucci.DialogueSounds.EditorTools
{
    internal sealed class WelcomePanel
    {
        const string IconPath =
            DialogueSoundsToolkitMetadata.PackageAssetsRoot +
            "/Scripts/Editor/Icons/DST-colored.png";
        const string DialogTitleText = "Dialogue Sounds";
        const string ConfirmationButtonText = "OK";

        static readonly Color MainBackground = new Color32(31, 31, 31, 255);
        static readonly Color SectionBackground = new Color32(47, 47, 47, 255);
        static readonly Color PrimaryText = new Color32(235, 235, 235, 255);
        static readonly Color SecondaryText = new Color32(185, 185, 185, 255);
        static readonly Color MutedText = new Color32(145, 145, 145, 255);
        static readonly Color Accent = new Color32(227, 119, 57, 255);
        static readonly Color AccentHover = new Color32(244, 142, 83, 255);
        static readonly Color SecondaryButton = new Color32(67, 67, 67, 255);
        static readonly Color SecondaryButtonHover = new Color32(82, 82, 82, 255);

        readonly PluginInstaller installer;
        VisualElement root;

        internal WelcomePanel(PluginInstaller installer)
        {
            this.installer = installer;
        }

        internal void CreateUI(VisualElement targetRoot)
        {
            root = targetRoot;
            root.Clear();
            root.style.backgroundColor = MainBackground;

            var scrollView = new ScrollView();
            scrollView.style.flexGrow = 1;

            var mainContainer = new VisualElement();
            mainContainer.style.flexDirection = FlexDirection.Row;
            mainContainer.style.flexGrow = 1;
            mainContainer.style.paddingTop = 18;
            mainContainer.style.paddingBottom = 18;
            mainContainer.style.paddingLeft = 20;
            mainContainer.style.paddingRight = 20;

            var leftColumn = CreateLeftColumn();
            leftColumn.style.width = 420;
            leftColumn.style.flexShrink = 0;
            leftColumn.style.paddingRight = 20;

            var rightColumn = CreateRightColumn();
            rightColumn.style.flexGrow = 1;
            rightColumn.style.minWidth = 380;

            mainContainer.Add(leftColumn);
            mainContainer.Add(rightColumn);
            scrollView.Add(mainContainer);
            root.Add(scrollView);
        }

        VisualElement CreateLeftColumn()
        {
            var column = new VisualElement();
            column.Add(CreateHeader());
            column.Add(Spacing(18));
            column.Add(CreateResourcesSection());
            column.Add(Spacing(18));
            column.Add(CreateIncludedContentSection());
            column.Add(Spacing(18));
            column.Add(CreateSamplesSection());
            column.Add(Spacing(16));
            column.Add(CreateFooter());
            return column;
        }

        VisualElement CreateRightColumn()
        {

            var column = new VisualElement();
            column.style.paddingTop = 10;
            column.style.paddingLeft = 32;
            column.style.paddingRight = 32;

            var title = new Label("Documentation");
            title.style.fontSize = 24;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.color = PrimaryText;
            title.style.unityTextAlign = TextAnchor.MiddleCenter;

            var subtitle = new Label("Learn how to use Dialogue Sounds Toolkit for Unity!");
            subtitle.style.fontSize = 12;
            subtitle.style.color = SecondaryText;
            subtitle.style.unityTextAlign = TextAnchor.MiddleCenter;
            subtitle.style.marginTop = 6;
            subtitle.style.marginBottom = 20;

            column.Add(title);
            column.Add(subtitle);
            column.Add(CreateDocumentationButton(
                "Install and Quick Start",
                "https://tools.febucci.com/tools/dialogue-sounds-toolkit-unity/docs/1.x/quick-start/install-and-quick-start"));
            column.Add(CreateDocumentationButton(
                "Playing Sounds",
                "https://tools.febucci.com/tools/dialogue-sounds-toolkit-unity/docs/1.x/player/playing-sounds"));
            column.Add(CreateDocumentationButton(
                "Configuring Settings",
                "https://tools.febucci.com/tools/dialogue-sounds-toolkit-unity/docs/1.x/player/configuring-settings"));
            column.Add(CreateDocumentationButton(
                "Creating a Sound Clip",
                "https://tools.febucci.com/tools/dialogue-sounds-toolkit-unity/docs/1.x/clips/creating-a-sound-clip"));
            column.Add(CreateDocumentationButton(
                "Adding Effects",
                "https://tools.febucci.com/tools/dialogue-sounds-toolkit-unity/docs/1.x/effects/adding-effects"));
            column.Add(CreateDocumentationButton(
                "Using Character Conditions",
                "https://tools.febucci.com/tools/dialogue-sounds-toolkit-unity/docs/1.x/player/using-character-conditions"));
            column.Add(Spacing(18));
            column.Add(CreateSectionTitle(
                "Few line of code...",
                "Dialogue Sounds is independent from the text renderer and can be triggered by any script."));
            column.Add(CreateCodeExample());
            return column;
        }

        VisualElement CreateHeader()
        {

            var container = new VisualElement();
            container.style.alignItems = Align.Center;
            container.style.paddingTop = 10;

            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);

            if (texture == null)
            {
                Debug.LogWarning(string.Format(
                    "Welcome window icon is missing at '{0}'.",
                    IconPath));

                var missingIcon = new Label("Icon unavailable");
                missingIcon.style.color = SecondaryText;
                missingIcon.style.marginBottom = 10;
                container.Add(missingIcon);
            }
            else
            {
                var icon = new Image
                {
                    image = texture,
                    scaleMode = ScaleMode.ScaleToFit
                };
                icon.style.width = 300;
                icon.style.height = 152;
                icon.style.marginBottom = 16;
                container.Add(icon);
            }

            var title = new Label("Welcome to\nDialogue Sounds Toolkit 1.X");
            title.style.fontSize = 24;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.color = PrimaryText;
            title.style.unityTextAlign = TextAnchor.MiddleCenter;

            var subtitle = new Label("by Febucci");
            subtitle.style.fontSize = 14;
            subtitle.style.color = MutedText;
            subtitle.style.unityTextAlign = TextAnchor.MiddleCenter;

            var description = new Label("Build reusable dialogue blips, typewriter sounds and layered voice-like palettes.");
            description.style.fontSize = 12;
            description.style.color = SecondaryText;
            description.style.unityTextAlign = TextAnchor.MiddleCenter;
            description.style.whiteSpace = WhiteSpace.Normal;
            description.style.marginTop = 12;

            container.Add(title);
            container.Add(subtitle);
            container.Add(description);
            return container;
        }

        VisualElement CreateResourcesSection()
        {

            var container = CreateSectionTitle(
                "Online resources",
                "Useful links for help, updates and the community.");

            var buttons = new VisualElement();
            buttons.style.flexDirection = FlexDirection.Row;
            buttons.Add(CreateLinkButton(
                "Website",
                "https://febucci.com/tools/dialogue-sounds-toolkit-unity"));
            buttons.Add(CreateLinkButton(
                "Support",
                "https://febucci.com/support?from=dialogue-sounds-toolkit-unity"));
            buttons.Add(CreateLinkButton(
                "Discord",
                "https://discord.com/invite/j4pySDa5rU"));
            container.Add(buttons);
            return container;
        }

        VisualElement CreateIncludedContentSection()
        {

            var container = CreateSectionTitle(
                "Included sound library",
                "Import the bundled Beeps, Bubble, Buttons, Handwriting, Keyboard, Pops, Ticks and Typewriter sounds into your project's Assets folder.");

            var button = CreateButton(
                "Import Sound Library",
                SecondaryButton,
                SecondaryButtonHover);
            button.clicked += ImportSoundLibrary;
            container.Add(button);
            return container;
        }

        void ImportSoundLibrary()
        {
            if (!installer.TryImportSoundLibrary(out var error))
            {
                EditorUtility.DisplayDialog(
                    DialogTitleText,
                    error,
                    ConfirmationButtonText);
                return;
            }

            var importedLibrary = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(
                PluginInstaller.SoundLibraryPath);
            Selection.activeObject = importedLibrary;
            EditorGUIUtility.PingObject(importedLibrary);
        }

        VisualElement CreateSamplesSection()
        {

            var container = CreateSectionTitle(
                "Optional samples",
                "Import only the example content you need.");

            foreach (var definition in SampleContent.Definitions)
            {
                container.Add(CreateSampleEntry(definition));
                container.Add(Spacing(6));
            }

            return container;
        }

        VisualElement CreateSampleEntry(SampleContent.Definition definition)
        {

            var row = CreateCard();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;

            var info = new VisualElement();
            info.style.flexGrow = 1;
            info.style.paddingRight = 8;

            var name = new Label(definition.DisplayName);
            name.style.fontSize = 12;
            name.style.unityFontStyleAndWeight = FontStyle.Bold;
            name.style.color = PrimaryText;

            var description = new Label(definition.Description);
            description.style.fontSize = 10;
            description.style.color = MutedText;
            description.style.whiteSpace = WhiteSpace.Normal;

            info.Add(name);
            info.Add(description);
            row.Add(info);

            if (!installer.TryFindSample(definition.DisplayName, out var sample))
            {
                var unavailableButton = CreateButton(
                    "Coming Soon",
                    SecondaryButton,
                    SecondaryButtonHover);
                unavailableButton.style.width = 105;
                unavailableButton.SetEnabled(false);
                row.Add(unavailableButton);
                return row;
            }

            if (sample.isImported)
            {
                var revealButton = CreateButton(
                    "Show Sample",
                    Accent,
                    AccentHover);
                revealButton.style.width = 105;
                revealButton.clicked += () => SampleContent.Reveal(sample);
                row.Add(revealButton);
                return row;
            }

            var importButton = CreateButton(
                "Import Sample",
                Accent,
                AccentHover);
            importButton.style.width = 105;
            importButton.clicked += () =>
            {
                if (!installer.TryImportSample(sample))
                {
                    EditorUtility.DisplayDialog(
                        DialogTitleText,
                        string.Format(
                            "The sample '{0}' could not be imported. Try importing it from Window > Package Manager.",
                            definition.DisplayName),
                        ConfirmationButtonText);
                    return;
                }

                AssetDatabase.Refresh();
                CreateUI(root);
            };
            row.Add(importButton);
            return row;
        }

        VisualElement CreateSectionTitle(string title, string description)
        {
            var container = new VisualElement();

            var titleLabel = new Label(title);
            titleLabel.style.fontSize = 18;
            titleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            titleLabel.style.color = Accent;
            titleLabel.style.marginBottom = 4;

            var descriptionLabel = new Label(description);
            descriptionLabel.style.fontSize = 11;
            descriptionLabel.style.color = SecondaryText;
            descriptionLabel.style.whiteSpace = WhiteSpace.Normal;
            descriptionLabel.style.marginBottom = 10;

            container.Add(titleLabel);
            container.Add(descriptionLabel);
            return container;
        }

        VisualElement CreateCard()
        {
            var card = new VisualElement();
            card.style.backgroundColor = SectionBackground;
            card.style.paddingTop = 10;
            card.style.paddingBottom = 10;
            card.style.paddingLeft = 12;
            card.style.paddingRight = 12;
            card.style.borderTopLeftRadius = 5;
            card.style.borderTopRightRadius = 5;
            card.style.borderBottomLeftRadius = 5;
            card.style.borderBottomRightRadius = 5;
            return card;
        }

        VisualElement CreateCodeExample()
        {

            var container = new VisualElement();
            container.style.backgroundColor = (Color)new Color32(24, 24, 24, 255);
            container.style.color = (Color)new Color32(205, 220, 225, 255);
            container.style.paddingTop = 12;
            container.style.paddingBottom = 12;
            container.style.paddingLeft = 14;
            container.style.paddingRight = 14;
            container.style.borderTopLeftRadius = 4;
            container.style.borderTopRightRadius = 4;
            container.style.borderBottomLeftRadius = 4;
            container.style.borderBottomRightRadius = 4;

            var playerField = new Label("<color=#6DD6E8>DialogueSoundPlayer</color> player;");
            playerField.enableRichText = true;

            var signature = new Label("<color=#82B9FF>public void</color> <color=#E7C47D>OnCharacterVisible</color>(<color=#82B9FF>char</color> character) {");
            signature.enableRichText = true;

            var playCall = new Label("player.<color=#6DD6E8>Play</color>();");
            playCall.enableRichText = true;
            playCall.style.marginLeft = 24;

            var playCharacterCall = new Label("<color=#8A8A8A>// player.Play(character);</color>");
            playCharacterCall.enableRichText = true;
            playCharacterCall.style.marginLeft = 24;

            container.Add(playerField);
            container.Add(signature);
            container.Add(playCall);
            container.Add(playCharacterCall);
            container.Add(new Label("}"));
            return container;
        }

        Button CreateLinkButton(string text, string url)
        {
            return CreateLinkButton(text, url, Accent, AccentHover);
        }

        Button CreateLinkButton(string text, string url, Color normalColor, Color hoverColor)
        {
            var button = CreateButton(text, normalColor, hoverColor);
            button.style.flexGrow = 1;
            button.style.marginLeft = 2;
            button.style.marginRight = 2;
            button.clicked += () => Application.OpenURL(url);
            return button;
        }

        Button CreateDocumentationButton(string text, string url)
        {
            var button = CreateLinkButton(text, url, SecondaryButton, AccentHover);
            button.style.height = 40;
            button.style.flexGrow = 0;
            button.style.marginLeft = 0;
            button.style.marginRight = 0;
            button.style.marginBottom = 9;
            return button;
        }

        Button CreateButton(string text, Color normalColor, Color hoverColor)
        {
            var button = new Button { text = text };
            button.style.height = 28;
            button.style.backgroundColor = normalColor;
            button.style.color = Color.white;
            button.style.borderTopWidth = 0;
            button.style.borderBottomWidth = 0;
            button.style.borderLeftWidth = 0;
            button.style.borderRightWidth = 0;
            button.style.borderTopLeftRadius = 4;
            button.style.borderTopRightRadius = 4;
            button.style.borderBottomLeftRadius = 4;
            button.style.borderBottomRightRadius = 4;
            button.RegisterCallback<PointerEnterEvent>(
                _ => button.style.backgroundColor = hoverColor);
            button.RegisterCallback<PointerLeaveEvent>(
                _ => button.style.backgroundColor = normalColor);
            return button;
        }

        VisualElement CreateFooter()
        {
            var footer = new Label("Cheers! @febucci");
            footer.style.fontSize = 10;
            footer.style.color = MutedText;
            footer.style.unityTextAlign = TextAnchor.MiddleCenter;
            return footer;
        }

        static VisualElement Spacing(float height)
        {
            var spacing = new VisualElement();
            spacing.style.height = height;
            spacing.style.flexShrink = 0;
            return spacing;
        }

    }
}
