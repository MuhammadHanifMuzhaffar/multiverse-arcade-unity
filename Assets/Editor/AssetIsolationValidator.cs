using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

namespace Multiverse.EditorTools
{
    /// <summary>
    /// Memeriksa aturan "100% Isolasi Aset" dari PRD:
    ///  1. Aset di dalam folder sebuah game TIDAK BOLEH bergantung pada aset di luar folder game itu
    ///     (kecuali kode infrastruktur Hub di Assets/Hub/Scripts/, mis. ReturnToHub).
    ///  2. Tidak boleh ada file aset berisi identik (hash sama) yang muncul di dua game berbeda
    ///     (mencegah salin-tempel / ganti nama file).
    /// Jalankan lewat menu Tools > Multiverse > Validate Asset Isolation,
    /// atau headless: Unity -batchmode -quit -projectPath . -executeMethod Multiverse.EditorTools.AssetIsolationValidator.ValidateFromCommandLine
    /// </summary>
    public static class AssetIsolationValidator
    {
        private const string GamesRoot = "Assets/Games";

        private static readonly string[] GameFolders =
        {
            GamesRoot + "/AlpineProvingGround",
            GamesRoot + "/DragonHunter",
            GamesRoot + "/CozyFruitCatcher",
            GamesRoot + "/DeepSeaExplorer",
            GamesRoot + "/SkyGlider"
        };

        // Kode infrastruktur Hub yang boleh dirujuk dari scene game.
        private static readonly string[] AllowedSharedPrefixes =
        {
            "Assets/Hub/Scripts/"
        };

        // Berkas teks/kode: kemiripan isinya wajar dan bukan aset konten.
        private static readonly string[] HashIgnoredExtensions =
        {
            ".cs", ".md", ".asmdef", ".asmref", ".txt", ".json", ".meta"
        };

        [MenuItem("Tools/Multiverse/Validate Asset Isolation", false, 20)]
        public static void ValidateFromMenu()
        {
            List<string> issues = Validate();
            if (issues.Count == 0)
            {
                Debug.Log("[Multiverse] Validasi isolasi aset: LULUS (tidak ada pelanggaran).");
                EditorUtility.DisplayDialog("Validasi Isolasi Aset", "LULUS. Tidak ada aset yang dibagi antar-game.", "OK");
                return;
            }

            foreach (string issue in issues) Debug.LogError("[Multiverse] " + issue);
            EditorUtility.DisplayDialog(
                "Validasi Isolasi Aset: GAGAL",
                issues.Count + " pelanggaran ditemukan. Lihat detail di Console.",
                "OK");
        }

        // Untuk CI / batchmode: exit code 1 jika ada pelanggaran.
        public static void ValidateFromCommandLine()
        {
            List<string> issues = Validate();
            foreach (string issue in issues) Debug.LogError("[Multiverse] " + issue);
            Debug.Log("[Multiverse] Validasi isolasi aset selesai. Pelanggaran: " + issues.Count);
            EditorApplication.Exit(issues.Count == 0 ? 0 : 1);
        }

        public static List<string> Validate()
        {
            List<string> issues = new List<string>();
            Dictionary<string, string> hashOwner = new Dictionary<string, string>();

            foreach (string gameFolder in GameFolders)
            {
                if (!AssetDatabase.IsValidFolder(gameFolder)) continue;

                string[] guids = AssetDatabase.FindAssets(string.Empty, new[] { gameFolder });
                foreach (string guid in guids)
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                    if (AssetDatabase.IsValidFolder(assetPath)) continue;

                    CheckDependencies(gameFolder, assetPath, issues);
                    CheckDuplicateContent(gameFolder, assetPath, hashOwner, issues);
                }
            }

            return issues;
        }

        private static void CheckDependencies(string gameFolder, string assetPath, List<string> issues)
        {
            string[] dependencies = AssetDatabase.GetDependencies(assetPath, true);
            foreach (string dependency in dependencies)
            {
                // Hanya aset proyek yang dihitung; Packages/ dan resource bawaan Unity diabaikan.
                if (!dependency.StartsWith("Assets/", StringComparison.Ordinal)) continue;
                if (IsInside(dependency, gameFolder)) continue;
                if (IsAllowedShared(dependency)) continue;

                issues.Add($"'{assetPath}' bergantung pada '{dependency}' yang berada di luar folder game '{gameFolder}'.");
            }
        }

        private static void CheckDuplicateContent(
            string gameFolder, string assetPath, Dictionary<string, string> hashOwner, List<string> issues)
        {
            string extension = Path.GetExtension(assetPath).ToLowerInvariant();
            if (Array.IndexOf(HashIgnoredExtensions, extension) >= 0) return;
            if (!File.Exists(assetPath)) return;

            string hash = ComputeHash(assetPath);
            if (hash == null) return;

            if (hashOwner.TryGetValue(hash, out string firstPath))
            {
                string firstGame = GameFolderOf(firstPath);
                if (firstGame != null && firstGame != gameFolder)
                {
                    issues.Add($"Isi file identik di dua game berbeda: '{firstPath}' dan '{assetPath}'.");
                }
            }
            else
            {
                hashOwner[hash] = assetPath;
            }
        }

        private static string ComputeHash(string filePath)
        {
            try
            {
                using (MD5 md5 = MD5.Create())
                using (FileStream stream = File.OpenRead(filePath))
                {
                    if (stream.Length == 0) return null;
                    return BitConverter.ToString(md5.ComputeHash(stream));
                }
            }
            catch (IOException)
            {
                return null;
            }
        }

        private static string GameFolderOf(string assetPath)
        {
            foreach (string gameFolder in GameFolders)
            {
                if (IsInside(assetPath, gameFolder)) return gameFolder;
            }

            return null;
        }

        private static bool IsInside(string assetPath, string folder)
        {
            return assetPath.StartsWith(folder + "/", StringComparison.Ordinal);
        }

        private static bool IsAllowedShared(string assetPath)
        {
            foreach (string prefix in AllowedSharedPrefixes)
            {
                if (assetPath.StartsWith(prefix, StringComparison.Ordinal)) return true;
            }

            return false;
        }
    }
}
