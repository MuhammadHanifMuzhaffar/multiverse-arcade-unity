using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Multiverse.Games.AlpineProvingGround.EditorTools
{
    /// <summary>
    /// Mengonfigurasi pengaturan impor aset Tahap 4 (12 model .obj, 3 font SIL OFL,
    /// dan 11 audio BGM/SFX) serta memvalidasi kelengkapannya.
    /// </summary>
    public static class AlpineStage4ImportConfigurator
    {
        public const string ModelsFolder = "Assets/Games/AlpineProvingGround/Models";
        public const string FontsFolder = "Assets/Games/AlpineProvingGround/Fonts";
        public const string AudioFolder = "Assets/Games/AlpineProvingGround/Audio";

        public static readonly string[] RequiredModelNames =
        {
            "SM_AeroSled_Body.obj",
            "SM_AeroSled_Canopy.obj",
            "SM_AeroSled_Wings.obj",
            "SM_AeroSled_Hardware.obj",
            "SM_BallastCrate.obj",
            "SM_HydraulicBlastGate.obj",
            "SM_HydraulicStanchion.obj",
            "SM_RailSweeper.obj",
            "SM_TelemetryBeacon.obj",
            "SM_AeroDeflectorShell.obj",
            "SM_AlpineMassif.obj",
            "SM_NosAfterburnerPlume.obj"
        };

        public static readonly string[] RequiredFontNames =
        {
            "Barlow-Bold.ttf",
            "Barlow-SemiBold.ttf",
            "JetBrainsMono-Bold.ttf"
        };

        public static readonly string[] RequiredAudioNames =
        {
            "BGM_AlpineProvingGround.ogg",
            "SFX_TurbineLoop.wav",
            "SFX_LaneSwitch.wav",
            "SFX_BallastThud.wav",
            "SFX_TelemetryPing.wav",
            "SFX_AeroSkimNearMiss.wav",
            "SFX_OverdriveDash.wav",
            "SFX_ShieldPickup.wav",
            "SFX_ShieldAbsorb.wav",
            "SFX_FatalCrash.wav",
            "SFX_UiClick.wav"
        };

        public static void ConfigureAllStage4Assets()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ConfigureAllModels();
            ValidateAllFonts();
            ConfigureAllAudio();

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private static void ConfigureAllModels()
        {
            if (!Directory.Exists(ModelsFolder))
            {
                throw new DirectoryNotFoundException($"Folder model wajib tidak ditemukan: '{ModelsFolder}'.");
            }

            int updated = 0;
            for (int i = 0; i < RequiredModelNames.Length; i++)
            {
                string fileName = RequiredModelNames[i];
                string path = ModelsFolder + "/" + fileName;
                if (!File.Exists(path))
                {
                    throw new FileNotFoundException($"Model 3D wajib tidak ditemukan: '{path}'.", path);
                }

                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    throw new InvalidOperationException($"ModelImporter tidak tersedia untuk '{path}'.");
                }

                bool dirty = false;
                if (importer.isReadable) { importer.isReadable = false; dirty = true; }
                if (importer.meshCompression != ModelImporterMeshCompression.Medium) { importer.meshCompression = ModelImporterMeshCompression.Medium; dirty = true; }
                if (importer.importBlendShapes) { importer.importBlendShapes = false; dirty = true; }
                if (importer.importVisibility) { importer.importVisibility = false; dirty = true; }
                if (importer.importCameras) { importer.importCameras = false; dirty = true; }
                if (importer.importLights) { importer.importLights = false; dirty = true; }
                if (importer.materialImportMode != ModelImporterMaterialImportMode.None) { importer.materialImportMode = ModelImporterMaterialImportMode.None; dirty = true; }
                if (importer.generateSecondaryUV) { importer.generateSecondaryUV = false; dirty = true; }

                if (dirty)
                {
                    importer.SaveAndReimport();
                    updated++;
                }

                Mesh mesh = LoadFirstMesh(path);
                if (mesh == null || mesh.vertexCount <= 0)
                {
                    throw new InvalidOperationException($"Model '{path}' tidak menghasilkan Mesh valid.");
                }
            }

            Debug.Log($"[AlpineProvingGround] Import {RequiredModelNames.Length} model .obj dikonfigurasi ({updated} diperbarui).");
        }

        private static void ValidateAllFonts()
        {
            if (!Directory.Exists(FontsFolder))
            {
                throw new DirectoryNotFoundException($"Folder font wajib tidak ditemukan: '{FontsFolder}'.");
            }

            for (int i = 0; i < RequiredFontNames.Length; i++)
            {
                string path = FontsFolder + "/" + RequiredFontNames[i];
                if (!File.Exists(path))
                {
                    throw new FileNotFoundException($"Font SIL OFL wajib tidak ditemukan: '{path}'.", path);
                }

                Font font = AssetDatabase.LoadAssetAtPath<Font>(path);
                if (font == null)
                {
                    throw new InvalidOperationException($"Font '{path}' gagal dimuat oleh AssetDatabase.");
                }
            }
        }

        private static void ConfigureAllAudio()
        {
            if (!Directory.Exists(AudioFolder))
            {
                throw new DirectoryNotFoundException($"Folder audio wajib tidak ditemukan: '{AudioFolder}'.");
            }

            int updated = 0;
            for (int i = 0; i < RequiredAudioNames.Length; i++)
            {
                string fileName = RequiredAudioNames[i];
                string path = AudioFolder + "/" + fileName;
                if (!File.Exists(path))
                {
                    throw new FileNotFoundException($"Klip audio wajib tidak ditemukan: '{path}'.", path);
                }

                AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null)
                {
                    throw new InvalidOperationException($"AudioImporter tidak tersedia untuk '{path}'.");
                }

                bool isBgm = fileName.StartsWith("BGM_", StringComparison.OrdinalIgnoreCase);
                AudioClip existingClip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                float clipLength = existingClip != null ? existingClip.length : 0f;

                bool desiredLoadInBg = isBgm;
                bool desiredForceToMono = !isBgm;

                AudioClipLoadType desiredLoadType = isBgm
                    ? AudioClipLoadType.Streaming
                    : AudioClipLoadType.DecompressOnLoad;

                AudioCompressionFormat desiredFormat;
                if (isBgm)
                {
                    desiredFormat = AudioCompressionFormat.Vorbis;
                }
                else
                {
                    bool useAdpcm = clipLength >= 0.45f ||
                        fileName.IndexOf("TurbineLoop", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        fileName.IndexOf("FatalCrash", StringComparison.OrdinalIgnoreCase) >= 0;
                    desiredFormat = useAdpcm ? AudioCompressionFormat.ADPCM : AudioCompressionFormat.PCM;
                }

                bool desiredPreload = !isBgm;
                AudioImporterSampleSettings sampleSettings = importer.defaultSampleSettings;
                bool dirty = false;

                if (importer.loadInBackground != desiredLoadInBg)
                {
                    importer.loadInBackground = desiredLoadInBg;
                    dirty = true;
                }

                if (importer.forceToMono != desiredForceToMono)
                {
                    importer.forceToMono = desiredForceToMono;
                    dirty = true;
                }

                if (sampleSettings.loadType != desiredLoadType)
                {
                    sampleSettings.loadType = desiredLoadType;
                    dirty = true;
                }

                if (sampleSettings.compressionFormat != desiredFormat)
                {
                    sampleSettings.compressionFormat = desiredFormat;
                    dirty = true;
                }

                if (isBgm && Mathf.Abs(sampleSettings.quality - 0.70f) > 0.01f)
                {
                    sampleSettings.quality = 0.70f;
                    dirty = true;
                }

                if (sampleSettings.sampleRateSetting != AudioSampleRateSetting.PreserveSampleRate)
                {
                    sampleSettings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                    dirty = true;
                }

                if (sampleSettings.preloadAudioData != desiredPreload)
                {
                    sampleSettings.preloadAudioData = desiredPreload;
                    dirty = true;
                }

                if (dirty)
                {
                    importer.defaultSampleSettings = sampleSettings;
                    importer.SaveAndReimport();
                    updated++;
                }
            }

            Debug.Log($"[AlpineProvingGround] Import 11 klip audio dikonfigurasi ({updated} diperbarui).");
        }

        public static Mesh LoadFirstMesh(string assetPath)
        {
            Mesh direct = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (direct != null) return direct;

            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (subAssets != null)
            {
                for (int i = 0; i < subAssets.Length; i++)
                {
                    if (subAssets[i] is Mesh subMesh)
                    {
                        return subMesh;
                    }
                }
            }

            return null;
        }
    }
}
