using UnityEditor;
using UnityEngine;

namespace Febucci.DialogueSounds.EditorTools
{
    public sealed class DialogueSoundsWindow : EditorWindow
    {
        const string SessionInstallationKey =
            "Febucci.DialogueSounds.WelcomeWindow.CheckedInstallation";
        const int MaxInstallCheckAttempts = 300;

        static readonly PluginInstaller Installer = new PluginInstaller();
        static int remainingInstallCheckAttempts;
        WelcomePanel welcomePanel;

        [InitializeOnLoadMethod]
        static void TryShowAfterInstallOrUpdate()
        {
            if (Application.isBatchMode)
                return;

            EditorApplication.delayCall += BeginInstallCheck;
        }

        static void BeginInstallCheck()
        {
            EditorApplication.update -= CheckInstallation;
            remainingInstallCheckAttempts = MaxInstallCheckAttempts;
            EditorApplication.update += CheckInstallation;
        }

        static void CheckInstallation()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;

            if (!Installer.TryGetInstallationFingerprint(
                    out var installationFingerprint))
            {
                remainingInstallCheckAttempts--;
                if (remainingInstallCheckAttempts <= 0)
                    EditorApplication.update -= CheckInstallation;
                return;
            }

            EditorApplication.update -= CheckInstallation;

            if (string.Equals(
                    SessionState.GetString(SessionInstallationKey, string.Empty),
                    installationFingerprint,
                    System.StringComparison.Ordinal))
                return;

            SessionState.SetString(
                SessionInstallationKey,
                installationFingerprint);

            if (Installer.ShouldShowWelcome(installationFingerprint))
                ShowWindow();
        }

        [MenuItem("Tools/Febucci/Dialogue Sounds/Welcome", priority = 100)]
        public static void ShowWindow()
        {
            var window = GetWindow<DialogueSoundsWindow>(
                true,
                "Dialogue Sounds Toolkit",
                true);

            window.minSize = new Vector2(900, 620);
            window.Show();

            if (Installer.TryGetInstallationFingerprint(
                    out var installationFingerprint))
                Installer.RecordWelcomeShown(installationFingerprint);
        }

        void CreateGUI()
        {
            welcomePanel ??= new WelcomePanel(Installer);
            welcomePanel.CreateUI(rootVisualElement);
        }
    }
}
