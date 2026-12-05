using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace UnDFight.Editor
{
    /// <summary>
    /// Phase 21 idempotent Editor setup: configures Samba_de_Luta_completo.wav import settings
    /// (stereo, CompressedInMemory, Vorbis 0.75) and creates/updates Resources/Audio/BgmMusicCatalog.asset.
    /// </summary>
    public static class AudioMusicSetupEditor
    {
        public const string CustomBgmAssetPath = "Assets/UnDFight/Art/Audio/Music/Samba_de_Luta_completo.wav";
        public const string CatalogAssetPath = "Assets/UnDFight/Resources/Audio/BgmMusicCatalog.asset";

        [MenuItem("UnDFight/Setup/Phase 21 - Setup Custom BGM Music")]
        public static void SetupCustomBgmMusicMenu()
        {
            string summary = SetupCustomBgmMusic();
            Debug.Log("[AudioMusicSetupEditor] " + summary);
        }

        public static string SetupCustomBgmMusic()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            if (!File.Exists(CustomBgmAssetPath))
            {
                throw new FileNotFoundException($"Custom BGM audio file not found at '{CustomBgmAssetPath}'.", CustomBgmAssetPath);
            }

            var importer = AssetImporter.GetAtPath(CustomBgmAssetPath) as AudioImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(CustomBgmAssetPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                importer = AssetImporter.GetAtPath(CustomBgmAssetPath) as AudioImporter;
            }
            if (importer == null)
            {
                throw new InvalidOperationException($"AudioImporter not found for '{CustomBgmAssetPath}'.");
            }

            bool reimportNeeded = false;

            if (importer.forceToMono)
            {
                importer.forceToMono = false;
                reimportNeeded = true;
            }

            if (importer.loadInBackground)
            {
                importer.loadInBackground = false;
                reimportNeeded = true;
            }

            AudioImporterSampleSettings sampleSettings = importer.defaultSampleSettings;
            if (sampleSettings.loadType != AudioClipLoadType.CompressedInMemory ||
                sampleSettings.compressionFormat != AudioCompressionFormat.Vorbis ||
                Mathf.Abs(sampleSettings.quality - 0.75f) > 0.001f)
            {
                sampleSettings.loadType = AudioClipLoadType.CompressedInMemory;
                sampleSettings.compressionFormat = AudioCompressionFormat.Vorbis;
                sampleSettings.quality = 0.75f;
                importer.defaultSampleSettings = sampleSettings;
                reimportNeeded = true;
            }

            if (reimportNeeded)
            {
                importer.SaveAndReimport();
            }

            AudioClip bgmClip = AssetDatabase.LoadAssetAtPath<AudioClip>(CustomBgmAssetPath);
            if (bgmClip == null)
            {
                throw new InvalidOperationException($"Failed to load AudioClip at '{CustomBgmAssetPath}'.");
            }

            EnsureFolderExists("Assets/UnDFight/Resources/Audio");

            BgmMusicCatalog catalog = AssetDatabase.LoadAssetAtPath<BgmMusicCatalog>(CatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<BgmMusicCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
            }

            catalog.defaultTrack = bgmClip;
            catalog.menuTrack = bgmClip;
            catalog.arenaFavelaTrack = bgmClip;
            catalog.arenaUnDFTrack = bgmClip;
            catalog.arenaCadeiaBossTrack = bgmClip;
            catalog.trainingTrack = bgmClip;
            catalog.preserveOriginalPitchOnCustomTracks = true;
            catalog.restartOnMatchAndReturnToMenu = true;

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            return $"Phase 21 complete: configured '{CustomBgmAssetPath}' (channels={bgmClip.channels}, length={bgmClip.length:F2}s, Vorbis 0.75, CompressedInMemory, reimported={reimportNeeded}) and updated '{CatalogAssetPath}'.";
        }

        private static void EnsureFolderExists(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath))
            {
                return;
            }

            string parent = Path.GetDirectoryName(assetFolderPath)?.Replace('\\', '/');
            string leaf = Path.GetFileName(assetFolderPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolderExists(parent);
            }

            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
