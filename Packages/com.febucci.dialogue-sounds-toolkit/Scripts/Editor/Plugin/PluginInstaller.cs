using System;
using System.Collections.Generic;
using System.IO;
using Febucci.DialogueSounds;
using Febucci.DialogueSounds.SoundClips;
using UnityEditor;
using UnityEngine;
using PackageManagerInfo = UnityEditor.PackageManager.PackageInfo;
using PackageManagerSample = UnityEditor.PackageManager.UI.Sample;

namespace Febucci.DialogueSounds.EditorTools
{
    internal sealed class PluginInstaller
    {
        internal const string SoundLibraryPath =
            "Assets/Plugins/Febucci/Dialogue Sounds Toolkit";

        const string LastShownInstallationKeyPrefix =
            "Febucci.DialogueSounds.WelcomeWindow.LastShownInstallation";
        const string PresetsFolderName = "Presets";
        const string PackageManifestFileName = "package.json";
        const string ParentDirectorySegment = "..";
        const string AssetPathSeparator = "/";
        const string FingerprintValueSeparator = "|";

        static readonly string[] SoundLibraryFolders =
        {
            "Content",
            PresetsFolderName
        };

        string currentVersion;
        string lastShownInstallationKey;

        internal string CurrentVersion
        {
            get
            {
                if (string.IsNullOrEmpty(currentVersion))
                    currentVersion = TryFindPackage(out var version, out _)
                        ? version
                        : string.Empty;

                return currentVersion;
            }
        }

        internal bool TryGetInstallationFingerprint(out string fingerprint)
        {
            fingerprint = string.Empty;

            if (!TryFindPackage(out var version, out var packageRoot))
                return false;

            DateTime creationTime;
            try
            {
                creationTime = Directory.GetCreationTimeUtc(packageRoot);
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }

            var normalizedRoot = Path.GetFullPath(packageRoot)
                .Replace('\\', '/')
                .ToLowerInvariant();
            fingerprint = Hash128.Compute(
                $"{version}{FingerprintValueSeparator}{normalizedRoot}" +
                $"{FingerprintValueSeparator}{creationTime.Ticks}").ToString();
            return !string.IsNullOrEmpty(fingerprint);
        }

        internal bool ShouldShowWelcome(string installationFingerprint)
        {
            return !string.IsNullOrEmpty(installationFingerprint)
                   && !string.Equals(
                       EditorPrefs.GetString(LastShownInstallationKey, string.Empty),
                       installationFingerprint,
                       StringComparison.Ordinal);
        }

        internal void RecordWelcomeShown(string installationFingerprint)
        {
            if (!string.IsNullOrEmpty(installationFingerprint))
                EditorPrefs.SetString(
                    LastShownInstallationKey,
                    installationFingerprint);
        }

        internal bool TryFindSample(
            string displayName,
            out PackageManagerSample matchingSample)
        {
            matchingSample = default;

            var version = CurrentVersion;
            if (string.IsNullOrEmpty(version))
                return false;

            try
            {
                var samples = PackageManagerSample.FindByPackage(
                    DialogueSoundsToolkitMetadata.PackageId,
                    version);
                if (samples == null)
                    return false;

                foreach (var sample in samples)
                {
                    if (!string.Equals(
                            sample.displayName,
                            displayName,
                            StringComparison.Ordinal))
                        continue;

                    matchingSample = sample;
                    return true;
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    string.Format(
                        "[Dialogue Sounds] Could not inspect package samples: {0}",
                        exception.Message));
            }

            return false;
        }

        internal bool TryImportSample(PackageManagerSample sample)
        {
            try
            {
                return sample.Import();
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    string.Format(
                        "[Dialogue Sounds] Could not import sample '{0}': {1}",
                        sample.displayName,
                        exception));
                return false;
            }
        }

        internal bool TryImportSoundLibrary(out string error)
        {
            error = string.Empty;
            var foldersToImport = new List<string>();

            foreach (var folder in SoundLibraryFolders)
            {
                var sourcePath = GetPackageAssetPath(folder);
                if (!AssetDatabase.IsValidFolder(sourcePath))
                {
                    error = string.Format(
                        "The package folder '{0}' could not be found.",
                        sourcePath);
                    return false;
                }

                var destinationPath = GetSoundLibraryAssetPath(folder);
                if (AssetDatabase.IsValidFolder(destinationPath))
                    continue;

                if (AssetDatabase.LoadMainAssetAtPath(destinationPath) != null)
                {
                    error = string.Format(
                        "An asset already exists at '{0}'.",
                        destinationPath);
                    return false;
                }

                foldersToImport.Add(folder);
            }

            if (foldersToImport.Count == 0)
            {
                error = string.Format(
                    "The sound library is already present at '{0}'.",
                    SoundLibraryPath);
                return false;
            }

            if (!TryCreateAssetFolder(SoundLibraryPath, out error))
                return false;

            try
            {
                foreach (var folder in foldersToImport)
                {
                    var sourcePath = GetPackageAssetPath(folder);
                    var destinationPath = GetSoundLibraryAssetPath(folder);
                    if (AssetDatabase.CopyAsset(sourcePath, destinationPath))
                        continue;

                    DeleteImportedFolders(foldersToImport);
                    error = string.Format(
                        "Unity could not copy '{0}' to '{1}'.",
                        folder,
                        SoundLibraryPath);
                    return false;
                }

                AssetDatabase.Refresh();

                if (foldersToImport.Contains(PresetsFolderName)
                    && !TryRemapImportedPresetReferences(out error))
                {
                    DeleteImportedFolders(foldersToImport);
                    return false;
                }

                return true;
            }
            catch (Exception exception)
            {
                DeleteImportedFolders(foldersToImport);
                error = string.Format(
                    "The sound library could not be imported: {0}",
                    exception.Message);
                return false;
            }
        }

        string LastShownInstallationKey
        {
            get
            {
                if (!string.IsNullOrEmpty(lastShownInstallationKey))
                    return lastShownInstallationKey;

                var projectRoot = Path.GetFullPath(
                        Path.Combine(Application.dataPath, ParentDirectorySegment))
                    .Replace('\\', '/')
                    .ToLowerInvariant();
                var projectId = Hash128.Compute(projectRoot).ToString();
                lastShownInstallationKey =
                    $"{LastShownInstallationKeyPrefix}" +
                    $"{"."}{projectId}";
                return lastShownInstallationKey;
            }
        }

        static bool TryFindPackage(out string version, out string packageRoot)
        {
            version = string.Empty;
            packageRoot = string.Empty;

            var packageInfo = PackageManagerInfo.FindForAssetPath(
                GetPackageAssetPath(PackageManifestFileName));
            if (packageInfo != null
                && string.Equals(
                    packageInfo.name,
                    DialogueSoundsToolkitMetadata.PackageId,
                    StringComparison.Ordinal)
                && !string.IsNullOrEmpty(packageInfo.version)
                && Directory.Exists(packageInfo.resolvedPath))
            {
                version = packageInfo.version;
                packageRoot = packageInfo.resolvedPath;
                return true;
            }

            packageRoot = Path.GetFullPath(
                Path.Combine(
                    Application.dataPath,
                    ParentDirectorySegment,
                    "Packages",
                    DialogueSoundsToolkitMetadata.PackageId));
            var manifestPath = Path.Combine(
                packageRoot,
                PackageManifestFileName);
            return Directory.Exists(packageRoot)
                   && TryReadManifestFile(manifestPath, out version);
        }

        static bool TryReadManifestFile(string path, out string version)
        {
            version = string.Empty;

            try
            {
                return File.Exists(path)
                    && TryReadManifestVersion(File.ReadAllText(path), out version);
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        static bool TryReadManifestVersion(string json, out string version)
        {
            version = string.Empty;
            if (string.IsNullOrEmpty(json))
                return false;

            PackageManifest manifest;
            try
            {
                manifest = JsonUtility.FromJson<PackageManifest>(json);
            }
            catch (ArgumentException)
            {
                return false;
            }

            if (manifest == null
                || !string.Equals(
                    manifest.name,
                    DialogueSoundsToolkitMetadata.PackageId,
                    StringComparison.Ordinal)
                || string.IsNullOrEmpty(manifest.version))
                return false;

            version = manifest.version;
            return true;
        }

        static bool TryRemapImportedPresetReferences(out string error)
        {
            error = string.Empty;
            var presetPath = GetSoundLibraryAssetPath(PresetsFolderName);
            var presetGuids = AssetDatabase.FindAssets(
                ("t:" + nameof(SoundClipAsset)),
                new[] { presetPath });

            foreach (var presetGuid in presetGuids)
            {
                var importedPresetPath = AssetDatabase.GUIDToAssetPath(presetGuid);
                var importedPreset = AssetDatabase.LoadMainAssetAtPath(importedPresetPath);
                if (importedPreset == null)
                    continue;

                var serializedPreset = new SerializedObject(importedPreset);
                var property = serializedPreset.GetIterator();
                var changed = false;

                while (property.Next(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference
                        || property.objectReferenceValue == null)
                        continue;

                    var sourcePath = AssetDatabase.GetAssetPath(property.objectReferenceValue);
                    if (!TryGetImportedAssetPath(sourcePath, out var importedAssetPath))
                        continue;

                    var importedReference = AssetDatabase.LoadMainAssetAtPath(importedAssetPath);
                    if (importedReference == null)
                    {
                        error = string.Format(
                            "The imported asset '{0}' could not be loaded.",
                            importedAssetPath);
                        return false;
                    }

                    property.objectReferenceValue = importedReference;
                    changed = true;
                }

                if (changed)
                    serializedPreset.ApplyModifiedPropertiesWithoutUndo();
            }

            AssetDatabase.SaveAssets();
            return true;
        }

        static bool TryGetImportedAssetPath(string sourcePath, out string importedPath)
        {
            importedPath = string.Empty;

            foreach (var folder in SoundLibraryFolders)
            {
                var sourceFolder = GetPackageAssetPath(folder) + AssetPathSeparator;
                if (!sourcePath.StartsWith(sourceFolder, StringComparison.Ordinal))
                    continue;

                importedPath = GetSoundLibraryAssetPath(folder) + AssetPathSeparator +
                               sourcePath.Substring(sourceFolder.Length);
                return true;
            }

            return false;
        }

        static bool TryCreateAssetFolder(string path, out string error)
        {
            error = string.Empty;
            var currentPath = "Assets";
            var folderNames = path.Split('/');

            for (var index = 1; index < folderNames.Length; index++)
            {
                var folderName = folderNames[index];
                var nextPath = currentPath + AssetPathSeparator + folderName;
                if (!AssetDatabase.IsValidFolder(nextPath)
                    && string.IsNullOrEmpty(AssetDatabase.CreateFolder(currentPath, folderName)))
                {
                    error = string.Format(
                        "Unity could not create the folder '{0}'.",
                        nextPath);
                    return false;
                }

                currentPath = nextPath;
            }

            return true;
        }

        static void DeleteImportedFolders(IEnumerable<string> folders)
        {
            foreach (var folder in folders)
                AssetDatabase.DeleteAsset(GetSoundLibraryAssetPath(folder));

            AssetDatabase.Refresh();
        }

        static string GetPackageAssetPath(string relativePath)
        {
            return DialogueSoundsToolkitMetadata.PackageAssetsRoot + AssetPathSeparator + relativePath;
        }

        static string GetSoundLibraryAssetPath(string relativePath)
        {
            return SoundLibraryPath + AssetPathSeparator + relativePath;
        }

        [Serializable]
        sealed class PackageManifest
        {
            public string name = string.Empty;
            public string version = string.Empty;
        }
    }
}
