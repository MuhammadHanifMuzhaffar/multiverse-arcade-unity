using System;
using System.IO;
using Multiverse.Hub;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Multiverse.Games.AlpineProvingGround.EditorTools
{
    /// <summary>
    /// Verifikator otomatis Tahap 4 (11 model .obj & anggaran poligon, 3 font SIL OFL tanpa font bawaan,
    /// 11 klip audio & keseimbangan -12 dB, limiter SFX 3x/100ms + variasi pitch +-5% + turbin dinamis,
    /// serta kelengkapan manifest & kebersihan rendering).
    /// </summary>
    public static class AlpineProvingGroundStage4Verifier
    {
        private const string ScenePath = AlpineProvingGroundSceneBuilder.ScenePath;
        private const string ManifestPath = AlpineProvingGroundSceneBuilder.GameFolder + "/README_ASSET_MANIFEST.md";

        private sealed class PlayerPrefsBackup
        {
            public bool HasHubBest;
            public float HubBest;
            public bool HasBestScore;
            public int BestScore;
            public bool HasBestDistance;
            public float BestDistance;
        }

        [MenuItem("Tools/Multiverse/AlpineProvingGround/Run Stage 4 Verification", false, 45)]
        public static void RunFromMenu()
        {
            int failed = RunAllSuites(out int passed);
            Debug.Log($"[Stage4Verify] SUMMARY: {passed} PASS, {failed} FAIL");
        }

        public static void RunFromCommandLine()
        {
            int failed = 1;
            try
            {
                failed = RunAllSuites(out int passed);
                Debug.Log($"[Stage4Verify] SUMMARY: {passed} PASS, {failed} FAIL");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                failed = 1;
            }
            finally
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
            }

            EditorApplication.Exit(failed == 0 ? 0 : 1);
        }

        private static int RunAllSuites(out int passed)
        {
            passed = 0;
            int failed = 0;
            PlayerPrefsBackup backup = BackupPrefs();
            float originalTimeScale = Time.timeScale;
            bool originalAudioPause = AudioListener.pause;

            try
            {
                RunSuite("1_Models_PolyBudget_And_ImportSettings", TestModelsPolyBudgetAndImportSettings, ref passed, ref failed);
                RunSuite("2_Fonts_OFL_And_NoBuiltinFonts", TestFontsOflAndNoBuiltinFonts, ref passed, ref failed);
                RunSuite("3_Audio_Clips_ImportSettings_And_Wiring", TestAudioClipsImportAndWiring, ref passed, ref failed);
                RunSuite("4_Audio_Runtime_Limiter_Pitch_And_Turbine", TestAudioRuntimeLimiterPitchAndTurbine, ref passed, ref failed);
                RunSuite("5_Manifest_Rendering_And_Cleanliness", TestManifestRenderingAndCleanliness, ref passed, ref failed);
            }
            finally
            {
                RestorePrefs(backup);
                Time.timeScale = originalTimeScale;
                AudioListener.pause = originalAudioPause;
            }

            return failed;
        }

        private static void RunSuite(string suiteName, Action action, ref int passed, ref int failed)
        {
            try
            {
                action();
                passed++;
                Debug.Log($"[Stage4Verify] PASS | {suiteName}");
            }
            catch (Exception ex)
            {
                failed++;
                Debug.LogError($"[Stage4Verify] FAIL | {suiteName} | {ex.Message}\n{ex.StackTrace}");
            }
        }

        // ------------------------------------------------------------------ Suite 1

        private static void TestModelsPolyBudgetAndImportSettings()
        {
            Assert(!File.Exists(AlpineStage4ImportConfigurator.ModelsFolder + "/Mesh_AlpinePeak.asset"),
                "Mesh sementara Mesh_AlpinePeak.asset harus sudah dihapus.");
            Assert(!File.Exists(AlpineStage4ImportConfigurator.ModelsFolder + "/Mesh_AeroWedge.asset"),
                "Mesh sementara Mesh_AeroWedge.asset harus sudah dihapus.");

            for (int i = 0; i < AlpineStage4ImportConfigurator.RequiredModelNames.Length; i++)
            {
                string modelName = AlpineStage4ImportConfigurator.RequiredModelNames[i];
                string path = AlpineStage4ImportConfigurator.ModelsFolder + "/" + modelName;
                Assert(File.Exists(path), $"Model wajib hilang: '{path}'.");

                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                Assert(importer != null, $"ModelImporter null untuk '{path}'.");
                Assert(!importer.isReadable, $"Read/Write Enabled harus mati pada '{modelName}'.");

                Mesh mesh = AlpineStage4ImportConfigurator.LoadFirstMesh(path);
                Assert(mesh != null, $"Mesh tidak dapat dimuat dari '{path}'.");
                int tris = mesh.triangles.Length / 3;
                Assert(tris > 0 && tris < 10000,
                    $"Jumlah segitiga '{modelName}' harus > 0 dan < 10.000, aktual={tris}.");
            }

            Scene scene = OpenMainScene();
            GameObject[] roots = scene.GetRootGameObjects();
            int sceneTris = 0;
            int meshColliders = 0;
            int aeroSledTris = 0;
            PoolManager poolManager = null;

            for (int r = 0; r < roots.Length; r++)
            {
                GameObject root = roots[r];
                if (root.GetComponentInChildren<MeshCollider>(true) != null)
                {
                    meshColliders += root.GetComponentsInChildren<MeshCollider>(true).Length;
                }

                MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
                int rootTris = 0;
                for (int f = 0; f < filters.Length; f++)
                {
                    Mesh m = filters[f].sharedMesh;
                    if (m != null)
                    {
                        rootTris += m.triangles.Length / 3;
                    }
                }

                sceneTris += rootTris;
                if (root.name == "AeroSled")
                {
                    aeroSledTris = rootTris;
                }
                else if (root.name == "Systems")
                {
                    poolManager = root.GetComponent<PoolManager>();
                }
            }

            Assert(aeroSledTris > 0 && aeroSledTris < 5000,
                $"Tris gabungan AeroSled harus > 0 dan < 5.000, aktual={aeroSledTris}.");
            Assert(meshColliders == 0, $"MeshCollider tidak boleh ada di scene, aktual={meshColliders}.");

            int pooledTris = 0;
            if (poolManager != null)
            {
                SerializedObject so = new SerializedObject(poolManager);
                SerializedProperty entries = so.FindProperty("prewarmEntries");
                if (entries != null && entries.isArray)
                {
                    for (int i = 0; i < entries.arraySize; i++)
                    {
                        SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                        GameObject prefab = entry.FindPropertyRelative("Prefab").objectReferenceValue as GameObject;
                        int count = entry.FindPropertyRelative("Count").intValue;
                        if (prefab == null) continue;

                        Assert(prefab.GetComponentsInChildren<MeshCollider>(true).Length == 0,
                            $"Prefab '{prefab.name}' dilarang memakai MeshCollider.");

                        MeshFilter[] pFilters = prefab.GetComponentsInChildren<MeshFilter>(true);
                        int pTris = 0;
                        for (int j = 0; j < pFilters.Length; j++)
                        {
                            if (pFilters[j].sharedMesh != null)
                            {
                                pTris += pFilters[j].sharedMesh.triangles.Length / 3;
                            }
                        }

                        pooledTris += pTris * Mathf.Max(0, count);
                    }
                }
            }

            int totalWorstCaseTris = sceneTris + pooledTris;
            Assert(totalWorstCaseTris < 50000,
                $"Total segitiga aktif + pooled scene harus < 50.000, aktual={totalWorstCaseTris} (scene={sceneTris}, pooled={pooledTris}).");
        }

        // ------------------------------------------------------------------ Suite 2

        private static void TestFontsOflAndNoBuiltinFonts()
        {
            for (int i = 0; i < AlpineStage4ImportConfigurator.RequiredFontNames.Length; i++)
            {
                string fontName = AlpineStage4ImportConfigurator.RequiredFontNames[i];
                string path = AlpineStage4ImportConfigurator.FontsFolder + "/" + fontName;
                Assert(File.Exists(path), $"Font SIL OFL wajib tidak ditemukan: '{path}'.");
                Font f = AssetDatabase.LoadAssetAtPath<Font>(path);
                Assert(f != null, $"Font '{path}' gagal dimuat.");
            }

            Scene scene = OpenMainScene();
            Canvas canvas = FindCanvas(scene);
            Assert(canvas != null, "Canvas tidak ditemukan di scene.");

            Text[] texts = canvas.GetComponentsInChildren<Text>(true);
            Assert(texts.Length >= 10, $"Minimal 10 komponen Text diharapkan, ditemukan {texts.Length}.");

            for (int i = 0; i < texts.Length; i++)
            {
                Text txt = texts[i];
                Assert(txt.font != null, $"Text '{txt.name}' tidak memiliki Font.");

                string fontPath = AssetDatabase.GetAssetPath(txt.font);
                Assert(fontPath.StartsWith(AlpineStage4ImportConfigurator.FontsFolder + "/", StringComparison.Ordinal),
                    $"Text '{txt.name}' memakai font non-OFL/bawaan ('{txt.font.name}' -> '{fontPath}').");
                Assert(txt.fontSize >= 28,
                    $"Font size Text '{txt.name}' harus >= 28 px, aktual={txt.fontSize}.");
            }
        }

        // ------------------------------------------------------------------ Suite 3

        private static void TestAudioClipsImportAndWiring()
        {
            for (int i = 0; i < AlpineStage4ImportConfigurator.RequiredAudioNames.Length; i++)
            {
                string audioName = AlpineStage4ImportConfigurator.RequiredAudioNames[i];
                string path = AlpineStage4ImportConfigurator.AudioFolder + "/" + audioName;
                Assert(File.Exists(path), $"Berkas audio wajib hilang: '{path}'.");

                AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
                Assert(importer != null, $"AudioImporter null untuk '{path}'.");

                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                Assert(clip != null, $"AudioClip gagal dimuat: '{path}'.");

                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                if (audioName.StartsWith("BGM_", StringComparison.OrdinalIgnoreCase))
                {
                    Assert(settings.loadType == AudioClipLoadType.Streaming,
                        $"BGM '{audioName}' harus Streaming, aktual={settings.loadType}.");
                    Assert(settings.compressionFormat == AudioCompressionFormat.Vorbis,
                        $"BGM '{audioName}' harus Vorbis, aktual={settings.compressionFormat}.");
                    Assert(settings.quality >= 0.65f && settings.quality <= 0.75f,
                        $"Kualitas Vorbis BGM '{audioName}' harus ~0.70, aktual={settings.quality}.");
                    Assert(!settings.preloadAudioData,
                        $"BGM '{audioName}' harus preloadAudioData = false.");
                    Assert(clip.length >= 45f,
                        $"Durasi BGM '{audioName}' minimal 45 detik, aktual={clip.length:F2}s.");
                }
                else
                {
                    Assert(settings.loadType == AudioClipLoadType.DecompressOnLoad,
                        $"SFX '{audioName}' harus DecompressOnLoad, aktual={settings.loadType}.");
                    Assert(settings.compressionFormat == AudioCompressionFormat.PCM ||
                           settings.compressionFormat == AudioCompressionFormat.ADPCM,
                        $"SFX '{audioName}' harus PCM atau ADPCM, aktual={settings.compressionFormat}.");
                    Assert(settings.preloadAudioData,
                        $"SFX '{audioName}' harus preloadAudioData = true.");
                    Assert(clip.length > 0.05f,
                        $"Durasi SFX '{audioName}' terlalu pendek: {clip.length:F3}s.");
                }
            }

            Scene scene = OpenMainScene();
            AlpineAudioController audioCtrl = FindInScene<AlpineAudioController>(scene);
            Assert(audioCtrl != null, "AlpineAudioController tidak ditemukan di scene.");
            Assert(audioCtrl.AllClipsAssigned, "Tidak semua 11 klip audio terpasang pada AlpineAudioController.");
            Assert(audioCtrl.SfxPoolCount >= 6, $"SFX pool minimal 6 kanal, aktual={audioCtrl.SfxPoolCount}.");
            Assert(audioCtrl.BgmSource != null && audioCtrl.TurbineSource != null,
                "BgmSource dan TurbineSource wajib terpasang.");

            float bgmGain = audioCtrl.EffectiveBgmLinearGain;
            float bgmDb = audioCtrl.EffectiveBgmRelativeDb;
            Assert(bgmGain > 0.20f && bgmGain <= 0.26f,
                $"Gain linear BGM harus ~0.2512 (-12 dB relatif SFX), aktual={bgmGain:F4}.");
            Assert(bgmDb >= -12.5f && bgmDb <= -11.5f,
                $"Level BGM relatif SFX harus ~-12 dB, aktual={bgmDb:F2} dB.");

            Canvas canvas = FindCanvas(scene);
            Button[] buttons = canvas.GetComponentsInChildren<Button>(true);
            Assert(buttons.Length >= 6, "Minimal 6 tombol UI diharapkan.");
            for (int i = 0; i < buttons.Length; i++)
            {
                Button btn = buttons[i];
                bool hasUiClick = false;
                int count = btn.onClick.GetPersistentEventCount();
                for (int e = 0; e < count; e++)
                {
                    if (btn.onClick.GetPersistentTarget(e) == audioCtrl &&
                        btn.onClick.GetPersistentMethodName(e) == nameof(AlpineAudioController.PlayUiClick))
                    {
                        hasUiClick = true;
                        break;
                    }
                }

                Assert(hasUiClick, $"Button '{btn.name}' wajib memiliki persistent listener PlayUiClick.");
            }
        }

        // ------------------------------------------------------------------ Suite 4

        private static void TestAudioRuntimeLimiterPitchAndTurbine()
        {
            Scene scene = OpenMainScene();
            AlpineProvingGroundManager manager = FindInScene<AlpineProvingGroundManager>(scene);
            AeroSledController sled = FindInScene<AeroSledController>(scene);
            AlpineAudioController audioCtrl = FindInScene<AlpineAudioController>(scene);

            Assert(manager != null && sled != null && audioCtrl != null,
                "Komponen runtime manager/sled/audioController tidak lengkap.");

            ClearScorePrefs();
            manager.ResetRunState(42);
            manager.BeginRun();

            // 1. Pembatas anti-tumpuk <= 3 kali per 100 ms
            Assert(audioCtrl.TryPlayFeedbackSfx(ImpactFeedbackKind.NearMiss, 10.00f), "Panggilan SFX ke-1 harus diputar.");
            Assert(audioCtrl.TryPlayFeedbackSfx(ImpactFeedbackKind.NearMiss, 10.02f), "Panggilan SFX ke-2 harus diputar.");
            Assert(audioCtrl.TryPlayFeedbackSfx(ImpactFeedbackKind.NearMiss, 10.05f), "Panggilan SFX ke-3 harus diputar.");
            Assert(!audioCtrl.TryPlayFeedbackSfx(ImpactFeedbackKind.NearMiss, 10.08f),
                "Panggilan SFX ke-4 dalam <100 ms wajib ditahan anti-stack limiter.");
            Assert(audioCtrl.TryPlayFeedbackSfx(ImpactFeedbackKind.NearMiss, 10.20f),
                "Panggilan SFX ke-5 setelah >100 ms harus diputar kembali.");

            // 2. Variasi pitch acak ketat di [0.95f, 1.05f]
            for (int i = 0; i < 20; i++)
            {
                float ts = 20.0f + i * 0.25f;
                Assert(audioCtrl.TryPlayFeedbackSfx(ImpactFeedbackKind.BeaconCollected, ts),
                    $"Panggilan beacon SFX ke-{i} gagal.");
                Assert(audioCtrl.LastPlayedPitch >= 0.95f && audioCtrl.LastPlayedPitch <= 1.05f,
                    $"Variasi pitch SFX harus di [0.95, 1.05], aktual={audioCtrl.LastPlayedPitch}.");
            }

            // 3. Pitch turbin naik monoton 15 -> 40 m/s dan naik saat Overdrive Dash
            audioCtrl.TickAudio(1.0f, 30.0f);
            float pitchAt15 = audioCtrl.CurrentTurbinePitch;

            for (int i = 0; i < 200; i++)
            {
                manager.TickGameplay(0.1f); // 20 detik -> 25 m/s
            }
            audioCtrl.TickAudio(1.0f, 31.0f);
            float pitchAtMid = audioCtrl.CurrentTurbinePitch;
            Assert(pitchAtMid > pitchAt15,
                $"Pitch turbin pada kecepatan menengah harus > awal ({pitchAtMid} vs {pitchAt15}).");

            for (int i = 0; i < 400; i++)
            {
                manager.TickGameplay(0.1f); // mencapai cap 40 m/s
            }
            audioCtrl.TickAudio(1.0f, 32.0f);
            float pitchAt40 = audioCtrl.CurrentTurbinePitch;
            Assert(pitchAt40 > pitchAtMid,
                $"Pitch turbin pada 40 m/s harus > kecepatan menengah ({pitchAt40} vs {pitchAtMid}).");

            Assert(sled.TryActivateDash(), "Overdrive Dash harus bisa diaktifkan.");
            audioCtrl.TickAudio(1.0f, 33.0f);
            float pitchDash = audioCtrl.CurrentTurbinePitch;
            Assert(pitchDash > pitchAt40,
                $"Pitch turbin saat Overdrive Dash harus > kecepatan maksimum normal ({pitchDash} vs {pitchAt40}).");

            // 4. StopAllAudio menghentikan semua sumber
            audioCtrl.StopAllAudio();
            Assert(!audioCtrl.BgmSource.isPlaying, "BGM tidak boleh masih memutar setelah StopAllAudio.");
            Assert(!audioCtrl.TurbineSource.isPlaying, "TurbineLoop tidak boleh masih memutar setelah StopAllAudio.");

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        // ------------------------------------------------------------------ Suite 5

        private static void TestManifestRenderingAndCleanliness()
        {
            Assert(File.Exists(ManifestPath), $"Manifest wajib hilang: '{ManifestPath}'.");
            string manifest = File.ReadAllText(ManifestPath);

            for (int i = 0; i < AlpineTextureImportConfigurator.RequiredTextureNames.Length; i++)
            {
                string texName = AlpineTextureImportConfigurator.RequiredTextureNames[i];
                Assert(manifest.Contains(texName), $"Manifest belum mencatat tekstur '{texName}'.");
            }

            for (int i = 0; i < AlpineStage4ImportConfigurator.RequiredModelNames.Length; i++)
            {
                string modelName = AlpineStage4ImportConfigurator.RequiredModelNames[i];
                Assert(manifest.Contains(modelName), $"Manifest belum mencatat model '{modelName}'.");
            }

            for (int i = 0; i < AlpineStage4ImportConfigurator.RequiredFontNames.Length; i++)
            {
                string fontName = AlpineStage4ImportConfigurator.RequiredFontNames[i];
                Assert(manifest.Contains(fontName), $"Manifest belum mencatat font '{fontName}'.");
            }

            for (int i = 0; i < AlpineStage4ImportConfigurator.RequiredAudioNames.Length; i++)
            {
                string audioName = AlpineStage4ImportConfigurator.RequiredAudioNames[i];
                Assert(manifest.Contains(audioName), $"Manifest belum mencatat audio '{audioName}'.");
            }

            Scene scene = OpenMainScene();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                Renderer[] renderers = roots[r].GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    Material[] mats = renderers[i].sharedMaterials;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        Material mat = mats[m];
                        Assert(mat != null && !mat.name.Contains("Default-Material"),
                            $"Renderer '{renderers[i].name}' memakai material invalid/Default-Material.");
                        Assert(!mat.IsKeywordEnabled("_EMISSION"),
                            $"Material '{mat.name}' mengaktifkan _EMISSION.");
                    }
                }

                Component[] comps = roots[r].GetComponentsInChildren<Component>(true);
                for (int c = 0; c < comps.Length; c++)
                {
                    Component comp = comps[c];
                    if (comp == null) continue;
                    Assert(!(comp is ReflectionProbe), "ReflectionProbe dilarang di scene.");
                    string typeName = comp.GetType().Name;
                    Assert(!typeName.Contains("PostProcess") && typeName != "Projector",
                        $"Komponen terlarang '{typeName}' ditemukan di scene.");
                }
            }

            ParticleSystem streaks = FindInScene<ParticleSystem>(scene);
            Assert(streaks != null && streaks.main.maxParticles <= 40,
                "SpeedStreaks ParticleSystem harus terpasang dengan maxParticles <= 40.");
        }

        // ------------------------------------------------------------------ Helpers

        private static Scene OpenMainScene()
        {
            Assert(File.Exists(ScenePath), $"Scene wajib tidak ditemukan: '{ScenePath}'.");
            return EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        private static Canvas FindCanvas(Scene scene)
        {
            return FindInScene<Canvas>(scene);
        }

        private static T FindInScene<T>(Scene scene) where T : Component
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                T found = roots[i].GetComponentInChildren<T>(true);
                if (found != null) return found;
            }

            return null;
        }

        private static PlayerPrefsBackup BackupPrefs()
        {
            string hubKey = MultiverseScores.KeyFor(ScoreTracker.GameFolder);
            return new PlayerPrefsBackup
            {
                HasHubBest = PlayerPrefs.HasKey(hubKey),
                HubBest = PlayerPrefs.GetFloat(hubKey, 0f),
                HasBestScore = PlayerPrefs.HasKey(ScoreTracker.BestScoreKey),
                BestScore = PlayerPrefs.GetInt(ScoreTracker.BestScoreKey, 0),
                HasBestDistance = PlayerPrefs.HasKey(ScoreTracker.BestDistanceKey),
                BestDistance = PlayerPrefs.GetFloat(ScoreTracker.BestDistanceKey, 0f)
            };
        }

        private static void ClearScorePrefs()
        {
            PlayerPrefs.DeleteKey(MultiverseScores.KeyFor(ScoreTracker.GameFolder));
            PlayerPrefs.DeleteKey(ScoreTracker.BestScoreKey);
            PlayerPrefs.DeleteKey(ScoreTracker.BestDistanceKey);
            PlayerPrefs.Save();
        }

        private static void RestorePrefs(PlayerPrefsBackup backup)
        {
            if (backup == null) return;

            string hubKey = MultiverseScores.KeyFor(ScoreTracker.GameFolder);
            if (backup.HasHubBest) PlayerPrefs.SetFloat(hubKey, backup.HubBest);
            else PlayerPrefs.DeleteKey(hubKey);

            if (backup.HasBestScore) PlayerPrefs.SetInt(ScoreTracker.BestScoreKey, backup.BestScore);
            else PlayerPrefs.DeleteKey(ScoreTracker.BestScoreKey);

            if (backup.HasBestDistance) PlayerPrefs.SetFloat(ScoreTracker.BestDistanceKey, backup.BestDistance);
            else PlayerPrefs.DeleteKey(ScoreTracker.BestDistanceKey);

            PlayerPrefs.Save();
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception(message);
            }
        }
    }
}
