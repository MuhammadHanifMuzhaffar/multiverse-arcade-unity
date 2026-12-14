using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Multiverse.Games.AlpineProvingGround.EditorTools
{
    /// <summary>
    /// Mengonfigurasi pengaturan impor seluruh tekstur PBR di folder Textures/
    /// (maks 1024 px, Read/Write mati, kompresi aktif, NormalMap, alpha, dan wrapMode).
    /// </summary>
    public static class AlpineTextureImportConfigurator
    {
        public const string TexturesFolder = "Assets/Games/AlpineProvingGround/Textures";

        public static readonly string[] RequiredTextureNames =
        {
            "T_BridgeAsphalt_Albedo.jpg",
            "T_BridgeAsphalt_Normal.png",
            "T_ConcreteDeck_Albedo.jpg",
            "T_ConcreteDeck_Normal.png",
            "T_LaneStripe_Albedo.png",
            "T_GalvanizedSteel_Albedo.jpg",
            "T_GalvanizedSteel_Normal.png",
            "T_AlpineRock_Albedo.jpg",
            "T_AlpineRock_Normal.png",
            "T_CarbonWeave_Albedo.jpg",
            "T_CarbonWeave_Normal.png",
            "T_AeroSledBody_Albedo.png",
            "T_AeroSledBody_Normal.png",
            "T_AeroBlueAnodized_Albedo.png",
            "T_BallastCrate_Albedo.png",
            "T_BallastCrate_Normal.png",
            "T_BlastGateChevron_Albedo.png",
            "T_BlastGateChevron_Normal.png",
            "T_RailSweeperAmber_Albedo.png",
            "T_TelemetryBeacon_Albedo.png",
            "T_AeroDeflector_Albedo.png",
            "T_GroundDecalCross_Albedo.png",
            "T_GroundDecalShadow_Albedo.png",
            "T_NosAfterburner_Albedo.png"
        };

        public static void ConfigureAllTextures()
        {
            if (!Directory.Exists(TexturesFolder))
            {
                throw new DirectoryNotFoundException($"Folder tekstur wajib tidak ditemukan: '{TexturesFolder}'.");
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            string[] files = Directory.GetFiles(TexturesFolder, "*.*", SearchOption.TopDirectoryOnly);
            int configuredCount = 0;

            for (int i = 0; i < files.Length; i++)
            {
                string filePath = files[i].Replace('\\', '/');
                string ext = Path.GetExtension(filePath).ToLowerInvariant();
                if (ext != ".png" && ext != ".jpg" && ext != ".jpeg") continue;

                TextureImporter importer = AssetImporter.GetAtPath(filePath) as TextureImporter;
                if (importer == null) continue;

                string fileName = Path.GetFileName(filePath);
                bool isNormal = fileName.IndexOf("_Normal.", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isTileable = IsTileableSurface(fileName);
                bool hasAlpha = !isNormal && importer.DoesSourceTextureHaveAlpha();

                TextureImporterType desiredType = isNormal
                    ? TextureImporterType.NormalMap
                    : TextureImporterType.Default;
                TextureWrapMode desiredWrap = isTileable ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                int desiredAniso = isTileable ? 4 : 1;

                bool dirty = false;
                if (importer.textureType != desiredType)
                {
                    importer.textureType = desiredType;
                    dirty = true;
                }

                if (importer.maxTextureSize != 1024)
                {
                    importer.maxTextureSize = 1024;
                    dirty = true;
                }

                if (importer.isReadable)
                {
                    importer.isReadable = false;
                    dirty = true;
                }

                if (importer.textureCompression != TextureImporterCompression.Compressed)
                {
                    importer.textureCompression = TextureImporterCompression.Compressed;
                    dirty = true;
                }

                if (!isNormal && importer.alphaIsTransparency != hasAlpha)
                {
                    importer.alphaIsTransparency = hasAlpha;
                    dirty = true;
                }

                if (importer.wrapMode != desiredWrap)
                {
                    importer.wrapMode = desiredWrap;
                    dirty = true;
                }

                if (importer.anisoLevel != desiredAniso)
                {
                    importer.anisoLevel = desiredAniso;
                    dirty = true;
                }

                if (!importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = true;
                    dirty = true;
                }

                if (dirty)
                {
                    importer.SaveAndReimport();
                    configuredCount++;
                }
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log($"[AlpineProvingGround] Import tekstur dikonfigurasi ({configuredCount} diperbarui).");
        }

        private static bool IsTileableSurface(string fileName)
        {
            return fileName.StartsWith("T_BridgeAsphalt", StringComparison.OrdinalIgnoreCase) ||
                   fileName.StartsWith("T_ConcreteDeck", StringComparison.OrdinalIgnoreCase) ||
                   fileName.StartsWith("T_GalvanizedSteel", StringComparison.OrdinalIgnoreCase) ||
                   fileName.StartsWith("T_AlpineRock", StringComparison.OrdinalIgnoreCase) ||
                   fileName.StartsWith("T_CarbonWeave", StringComparison.OrdinalIgnoreCase) ||
                   fileName.StartsWith("T_LaneStripe", StringComparison.OrdinalIgnoreCase);
        }
    }
}
