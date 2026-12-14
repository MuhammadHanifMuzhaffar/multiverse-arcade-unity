using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using Multiverse.EditorTools;
using Multiverse.Hub;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Multiverse.Games.AlpineProvingGround.EditorTools
{
    /// <summary>
    /// Verifikator menyeluruh Tahap 5 (audit lintas Tahap 1-5, kesiapan Play Mode langsung di Unity Editor,
    /// persiapan Hub MainMenu + EditorBuildSettings lokal, siklus Hub <-> AlpineProvingGround <-> Hub 3x,
    /// ketahanan 60 detik zero-expansion pool, dan capture tangkapan layar Hub).
    /// </summary>
    public static class AlpineProvingGroundStage5Verifier
    {
        private const string GameFolder = AlpineProvingGroundSceneBuilder.GameFolder;
        private const string ScenePath = AlpineProvingGroundSceneBuilder.ScenePath;
        private const string HubScenePath = SceneCatalog.HubScenePath;
        private const string ManifestPath = GameFolder + "/README_ASSET_MANIFEST.md";

        private sealed class PlayerPrefsBackup
        {
            public bool HasHubBest;
            public float HubBest;
            public bool HasBestScore;
            public int BestScore;
            public bool HasBestDistance;
            public float BestDistance;
        }

        [MenuItem("Tools/Multiverse/AlpineProvingGround/Prepare Local Play Mode (Hub + Build Settings)", false, 46)]
        public static void PrepareLocalPlayMode()
        {
            Sprint1SceneBuilder.BuildHubOnly();

            Assert(File.Exists(HubScenePath), $"Scene Hub '{HubScenePath}' gagal dibangun.");
            Assert(File.Exists(ScenePath), $"Scene game '{ScenePath}' tidak ditemukan.");

            List<EditorBuildSettingsScene> orderedScenes = new List<EditorBuildSettingsScene>(6);
            HashSet<string> added = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            AddBuildSceneIfImported(HubScenePath, orderedScenes, added);
            AddBuildSceneIfImported(ScenePath, orderedScenes, added);

            for (int i = 0; i < SceneCatalog.Games.Length; i++)
            {
                string reqPath = SceneCatalog.Games[i].ScenePath;
                if (File.Exists(reqPath))
                {
                    AddBuildSceneIfImported(reqPath, orderedScenes, added);
                }
            }

            EditorBuildSettings.scenes = orderedScenes.ToArray();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log($"[Stage5Verify] Local Play Mode siap: {orderedScenes.Count} scene terdaftar di EditorBuildSettings (index 0 = MainMenu).");
        }

        public static void PreparePlayModeFromCommandLine()
        {
            try
            {
                PrepareLocalPlayMode();
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("Tools/Multiverse/AlpineProvingGround/Run Stage 5 Full Verification (Stages 1-5)", false, 47)]
        public static void RunFromMenu()
        {
            int failed = RunAllSuites(out int passed);
            Debug.Log($"[Stage5Verify] SUMMARY: {passed} PASS, {failed} FAIL");
        }

        public static void RunFromCommandLine()
        {
            int failed = 1;
            try
            {
                failed = RunAllSuites(out int passed);
                Debug.Log($"[Stage5Verify] SUMMARY: {passed} PASS, {failed} FAIL");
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
                AudioListener.volume = 1f;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            EditorApplication.Exit(failed == 0 ? 0 : 1);
        }

        public static void CaptureHubScreenshotFromCommandLine()
        {
            PlayerPrefsBackup backup = BackupPrefs();
            try
            {
                string captureDir = ParseCaptureDirArg() ?? Path.Combine("Temp", "Stage5Captures");
                Directory.CreateDirectory(captureDir);

                Assert(File.Exists(HubScenePath), $"Scene Hub '{HubScenePath}' tidak ditemukan.");
                ClearScorePrefs();
                MultiverseScores.Submit(ScoreTracker.GameFolder, 1150f, true);

                Scene hubScene = EditorSceneManager.OpenScene(HubScenePath, OpenSceneMode.Single);
                Camera cam = FindInScene<Camera>(hubScene);
                Canvas canvas = FindInScene<Canvas>(hubScene);
                Assert(cam != null && canvas != null, "Kamera atau Canvas pada MainMenu.unity tidak ditemukan.");

                HubRecordLabel[] labels = canvas.GetComponentsInChildren<HubRecordLabel>(true);
                for (int i = 0; i < labels.Length; i++)
                {
                    labels[i].Refresh();
                }

                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1.0f;

                RenderCameraToPng(cam, canvas, 1920, 1080, Path.Combine(captureDir, "stage5_hub_1920x1080.png"));
                RenderCameraToPng(cam, canvas, 1366, 768, Path.Combine(captureDir, "stage5_hub_1366x768.png"));

                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                Debug.Log($"[Stage5Verify] Screenshot Hub disimpan ke: {captureDir}");
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
            finally
            {
                RestorePrefs(backup);
            }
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
                RunSuite("1_Stage1_Foundation_Isolation_MissingScripts_MetaParity", TestStage1FoundationAndIntegrity, ref passed, ref failed);
                RunSuite("2_Stage2_CoreScripts_PhysicsTriggers_And_Bindings", TestStage2CoreScriptsAndPhysics, ref passed, ref failed);
                RunSuite("3_Stage3_Scene_PBR_Prefabs_And_HudReadiness", TestStage3ScenePbrAndHud, ref passed, ref failed);
                RunSuite("4_Stage4_Models_Fonts_Audio_And_Manifest", TestStage4ModelsFontsAudioManifest, ref passed, ref failed);
                RunSuite("5_Stage5_Hub_3x_Cycle_RecordSync_And_StateReset", TestStage5Hub3xCycleAndStateReset, ref passed, ref failed);
                RunSuite("6_Stage5_60s_Endurance_ZeroExpansion_And_Budget", TestStage5Endurance60sAndBudget, ref passed, ref failed);
            }
            finally
            {
                RestorePrefs(backup);
                Time.timeScale = originalTimeScale;
                AudioListener.pause = originalAudioPause;
                AudioListener.volume = 1f;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                if (File.Exists(ScenePath))
                {
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                }
            }

            return failed;
        }

        private static void RunSuite(string suiteName, Action action, ref int passed, ref int failed)
        {
            try
            {
                action();
                passed++;
                Debug.Log($"[Stage5Verify] PASS | {suiteName}");
            }
            catch (Exception ex)
            {
                failed++;
                Debug.LogError($"[Stage5Verify] FAIL | {suiteName} | {ex.Message}\n{ex.StackTrace}");
            }
        }

        // ------------------------------------------------------------------ Suite 1 (Tahap 1)

        private static void TestStage1FoundationAndIntegrity()
        {
            Assert(Application.unityVersion == "2022.3.62f3",
                $"Versi Unity wajib 2022.3.62f3, aktual='{Application.unityVersion}'.");

            string manifestJsonPath = "Packages/manifest.json";
            Assert(File.Exists(manifestJsonPath), "Packages/manifest.json tidak ditemukan.");
            string pkgJson = File.ReadAllText(manifestJsonPath);
            string[] forbiddenPackages =
            {
                "com.unity.postprocessing",
                "com.unity.inputsystem",
                "com.unity.textmeshpro",
                "com.unity.render-pipelines.universal",
                "com.unity.render-pipelines.high-definition"
            };
            for (int i = 0; i < forbiddenPackages.Length; i++)
            {
                Assert(!pkgJson.Contains(forbiddenPackages[i]),
                    $"Paket UPM terlarang terdeteksi di Packages/manifest.json: '{forbiddenPackages[i]}'.");
            }

            string[] requiredFolders =
            {
                "Scenes", "Scripts", "Editor", "Models", "Materials",
                "Textures", "Audio", "Fonts", "Prefabs"
            };
            for (int i = 0; i < requiredFolders.Length; i++)
            {
                string dir = GameFolder + "/" + requiredFolders[i];
                Assert(AssetDatabase.IsValidFolder(dir), $"Sub-folder wajib hilang: '{dir}'.");
            }

            Assert(File.Exists(ManifestPath), $"Manifest aset hilang: '{ManifestPath}'.");

            // Paritas .meta di seluruh folder game
            int missingMeta = 0;
            int orphanMeta = 0;
            string[] entries = Directory.GetFileSystemEntries(GameFolder, "*", SearchOption.AllDirectories);
            for (int i = 0; i < entries.Length; i++)
            {
                string entry = entries[i];
                string fileName = Path.GetFileName(entry);
                if (fileName == ".gitkeep") continue;

                if (entry.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                {
                    string target = entry.Substring(0, entry.Length - 5);
                    if (!File.Exists(target) && !Directory.Exists(target))
                    {
                        orphanMeta++;
                    }
                }
                else
                {
                    if (!File.Exists(entry + ".meta"))
                    {
                        missingMeta++;
                    }
                }
            }

            Assert(missingMeta == 0 && orphanMeta == 0,
                $"Paritas .meta gagal di {GameFolder}: missing={missingMeta}, orphan={orphanMeta}.");

            // Validator Isolasi Aset
            List<string> isolationIssues = AssetIsolationValidator.Validate();
            Assert(isolationIssues.Count == 0,
                $"AssetIsolationValidator menemukan {isolationIssues.Count} pelanggaran: " +
                (isolationIssues.Count > 0 ? isolationIssues[0] : string.Empty));

            // Cek 0 Missing Script pada scene game, scene Hub, dan seluruh 7 prefab
            Scene gameScene = OpenSceneRequired(ScenePath);
            AssertNoMissingScriptsInScene(gameScene, ScenePath);

            Scene hubScene = OpenSceneRequired(HubScenePath);
            AssertNoMissingScriptsInScene(hubScene, HubScenePath);

            string[] prefabPaths =
            {
                GameFolder + "/Prefabs/P_TrackSegment.prefab",
                GameFolder + "/Prefabs/P_BallastCrate.prefab",
                GameFolder + "/Prefabs/P_GroundDecal.prefab",
                GameFolder + "/Prefabs/P_HydraulicBlastGate.prefab",
                GameFolder + "/Prefabs/P_MotorizedRailSweeper.prefab",
                GameFolder + "/Prefabs/P_TelemetryBeacon.prefab",
                GameFolder + "/Prefabs/P_AeroDeflectorPickup.prefab"
            };

            for (int i = 0; i < prefabPaths.Length; i++)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPaths[i]);
                Assert(prefab != null, $"Prefab hilang: '{prefabPaths[i]}'.");
                AssertNoMissingScriptsInHierarchy(prefab, prefabPaths[i]);
            }
        }

        // ------------------------------------------------------------------ Suite 2 (Tahap 2)

        private static void TestStage2CoreScriptsAndPhysics()
        {
            string scriptsDir = GameFolder + "/Scripts";
            string editorDir = GameFolder + "/Editor";

            string[] runtimeFiles = Directory.GetFiles(scriptsDir, "*.cs", SearchOption.TopDirectoryOnly);
            string[] editorFiles = Directory.GetFiles(editorDir, "*.cs", SearchOption.TopDirectoryOnly);
            Assert(runtimeFiles.Length >= 25, $"Skrip runtime terlalu sedikit: {runtimeFiles.Length}.");
            Assert(editorFiles.Length >= 6, $"Skrip Editor terlalu sedikit: {editorFiles.Length}.");

            for (int i = 0; i < runtimeFiles.Length; i++)
            {
                string file = runtimeFiles[i];
                string fileName = Path.GetFileNameWithoutExtension(file);
                string content = File.ReadAllText(file);
                Assert(content.Contains("namespace Multiverse.Games.AlpineProvingGround"),
                    $"Namespace runtime tidak sesuai di '{file}'.");
                Assert(!content.Contains("DontDestroyOnLoad"),
                    $"DontDestroyOnLoad terlarang ditemukan di '{file}'.");

                MatchCollection matches = Regex.Matches(content, @"\bclass\s+([A-Za-z_][A-Za-z0-9_]*)\s*:\s*([^{]+)");
                int mbCount = 0;
                for (int m = 0; m < matches.Count; m++)
                {
                    string cls = matches[m].Groups[1].Value;
                    string bases = matches[m].Groups[2].Value;
                    if (Regex.IsMatch(bases, @"\b(MonoBehaviour|ObstacleBase)\b"))
                    {
                        mbCount++;
                        Assert(cls == fileName,
                            $"Aturan 1-MonoBehaviour-per-file dilanggar di '{file}': '{cls}' != '{fileName}'.");
                    }
                }

                Assert(mbCount <= 1, $"Lebih dari 1 MonoBehaviour di '{file}'.");
            }

            // Cek pairing Trigger Collider + Kinematic Rigidbody agar OnTriggerEnter pasti berjalan di Play Mode
            Scene gameScene = OpenSceneRequired(ScenePath);
            AeroSledController sled = FindInScene<AeroSledController>(gameScene);
            Assert(sled != null, "AeroSledController tidak ditemukan di scene.");
            AssertTriggerAndKinematicBody(sled.gameObject, "AeroSled");

            string[] interactivePrefabs =
            {
                GameFolder + "/Prefabs/P_BallastCrate.prefab",
                GameFolder + "/Prefabs/P_HydraulicBlastGate.prefab",
                GameFolder + "/Prefabs/P_MotorizedRailSweeper.prefab",
                GameFolder + "/Prefabs/P_TelemetryBeacon.prefab",
                GameFolder + "/Prefabs/P_AeroDeflectorPickup.prefab"
            };
            for (int i = 0; i < interactivePrefabs.Length; i++)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(interactivePrefabs[i]);
                Assert(prefab != null, $"Prefab interaktif hilang: '{interactivePrefabs[i]}'.");
                AssertTriggerAndKinematicBody(prefab, prefab.name);
            }

            // Cek semua komponen inti terpasang & saling tertaut
            Assert(FindInScene<AlpineProvingGroundManager>(gameScene) != null, "AlpineProvingGroundManager hilang.");
            Assert(FindInScene<PoolManager>(gameScene) != null, "PoolManager hilang.");
            Assert(FindInScene<ProvingGroundSpawner>(gameScene) != null, "ProvingGroundSpawner hilang.");
            Assert(FindInScene<TrackPoolScroller>(gameScene) != null, "TrackPoolScroller hilang.");
            Assert(FindInScene<AlpineCameraRig>(gameScene) != null, "AlpineCameraRig hilang.");
            Assert(FindInScene<AlpineHudController>(gameScene) != null, "AlpineHudController hilang.");
            Assert(FindInScene<AlpineAudioController>(gameScene) != null, "AlpineAudioController hilang.");
            Assert(FindInScene<ReturnToHub>(gameScene) != null, "ReturnToHub hilang.");
            Assert(FindInScene<PauseMenu>(gameScene) != null, "PauseMenu hilang.");
            Assert(FindInScene<StartCountdown>(gameScene) != null, "StartCountdown hilang.");
        }

        // ------------------------------------------------------------------ Suite 3 (Tahap 3)

        private static void TestStage3ScenePbrAndHud()
        {
            Assert(AlpineTextureImportConfigurator.RequiredTextureNames.Length == 24,
                "Jumlah tekstur PBR/Unlit wajib harus 24.");
            for (int i = 0; i < AlpineTextureImportConfigurator.RequiredTextureNames.Length; i++)
            {
                string path = AlpineTextureImportConfigurator.TexturesFolder + "/" + AlpineTextureImportConfigurator.RequiredTextureNames[i];
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert(tex != null && imp != null && !imp.isReadable && tex.width <= 1024 && tex.height <= 1024,
                    $"Tekstur PBR '{path}' gagal syarat ukuran/ReadWrite.");
            }

            Scene gameScene = OpenSceneRequired(ScenePath);
            Assert(CountInScene<Camera>(gameScene) == 1, "Scene game harus memiliki tepat 1 Camera.");
            Assert(CountInScene<AudioListener>(gameScene) == 1, "Scene game harus memiliki tepat 1 AudioListener.");
            Assert(CountInScene<EventSystem>(gameScene) == 1, "Scene game harus memiliki tepat 1 EventSystem.");
            Assert(CountInScene<Light>(gameScene) == 1, "Scene game harus memiliki tepat 1 Directional Light.");
            Assert(CountInScene<ReflectionProbe>(gameScene) == 0, "ReflectionProbe dilarang di scene game.");
            Assert(CountInScene<MeshCollider>(gameScene) == 0, "MeshCollider dilarang di scene game.");
            Assert(RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear, "Linear Fog wajib aktif.");

            Canvas canvas = FindInScene<Canvas>(gameScene);
            Assert(canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay,
                "Canvas scene tersimpan wajib ber-mode ScreenSpaceOverlay agar tampil bersih di Game View.");

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            Assert(scaler != null &&
                   scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize &&
                   Mathf.Approximately(scaler.referenceResolution.x, 1920f) &&
                   Mathf.Approximately(scaler.referenceResolution.y, 1080f) &&
                   scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.MatchWidthOrHeight &&
                   Mathf.Approximately(scaler.matchWidthOrHeight, 0.5f),
                "Konfigurasi CanvasScaler wajib 1920x1080 MatchWidthOrHeight 0.5.");

            Button[] buttons = canvas.GetComponentsInChildren<Button>(true);
            Assert(buttons.Length == 6, $"Scene game harus memiliki 6 tombol UI, aktual={buttons.Length}.");
            for (int i = 0; i < buttons.Length; i++)
            {
                Image img = buttons[i].GetComponent<Image>();
                Assert(img != null && img.color == Color.white,
                    $"SCN-010 dilanggar pada tombol '{buttons[i].name}'.");
            }

            Transform pausePanel = canvas.transform.Find("PausePanel");
            Transform overPanel = canvas.transform.Find("GameOverPanel");
            Transform countdown = canvas.transform.Find("TopSafeOverlay/Countdown");
            Assert(pausePanel != null && !pausePanel.gameObject.activeSelf, "PausePanel harus nonaktif awal.");
            Assert(overPanel != null && !overPanel.gameObject.activeSelf, "GameOverPanel harus nonaktif awal.");
            Assert(countdown != null && countdown.gameObject.activeSelf, "Countdown harus aktif awal.");
        }

        // ------------------------------------------------------------------ Suite 4 (Tahap 4)

        private static void TestStage4ModelsFontsAudioManifest()
        {
            Assert(AlpineStage4ImportConfigurator.RequiredModelNames.Length == 12, "Harus ada 12 model .obj.");
            Assert(AlpineStage4ImportConfigurator.RequiredFontNames.Length == 3, "Harus ada 3 font OFL.");
            Assert(AlpineStage4ImportConfigurator.RequiredAudioNames.Length == 11, "Harus ada 11 klip audio.");

            Assert(File.Exists(AlpineStage4ImportConfigurator.FontsFolder + "/OFL_Barlow.txt"), "Lisensi OFL_Barlow.txt hilang.");
            Assert(File.Exists(AlpineStage4ImportConfigurator.FontsFolder + "/OFL_JetBrainsMono.txt"), "Lisensi OFL_JetBrainsMono.txt hilang.");

            int combinedObjTris = 0;
            for (int i = 0; i < AlpineStage4ImportConfigurator.RequiredModelNames.Length; i++)
            {
                string path = AlpineStage4ImportConfigurator.ModelsFolder + "/" + AlpineStage4ImportConfigurator.RequiredModelNames[i];
                ModelImporter mi = AssetImporter.GetAtPath(path) as ModelImporter;
                Mesh mesh = AlpineStage4ImportConfigurator.LoadFirstMesh(path);
                Assert(mi != null && !mi.isReadable && mi.materialImportMode == ModelImporterMaterialImportMode.None && mesh != null,
                    $"Pengaturan impor model .obj tidak sesuai pada '{path}'.");
                int tris = CountMeshTris(mesh);
                Assert(tris > 0 && tris < 10000, $"Jumlah tris invalid pada '{path}': {tris}.");
                combinedObjTris += tris;
            }

            Assert(combinedObjTris > 0 && combinedObjTris <= 5000,
                $"Total gabungan 11 model .obj di luar ekspektasi: {combinedObjTris}.");

            Scene gameScene = OpenSceneRequired(ScenePath);
            Canvas canvas = FindInScene<Canvas>(gameScene);
            Text[] texts = canvas.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                string fontPath = AssetDatabase.GetAssetPath(texts[i].font);
                Assert(fontPath.StartsWith(AlpineStage4ImportConfigurator.FontsFolder + "/", StringComparison.Ordinal),
                    $"Text '{texts[i].name}' tidak memakai font SIL OFL game.");
                Assert(texts[i].fontSize >= 28, $"Ukuran font '{texts[i].name}' < 28 px.");
            }

            AlpineAudioController audioCtrl = FindInScene<AlpineAudioController>(gameScene);
            Assert(audioCtrl != null && audioCtrl.AllClipsAssigned && audioCtrl.SfxPoolCount >= 6,
                "AlpineAudioController belum terkonfigurasi penuh.");
            Assert(audioCtrl.EffectiveBgmRelativeDb >= -12.5f && audioCtrl.EffectiveBgmRelativeDb <= -11.5f,
                $"Level BGM relatif SFX harus ~-12 dB, aktual={audioCtrl.EffectiveBgmRelativeDb:F2} dB.");

            string manifest = File.ReadAllText(ManifestPath);
            for (int i = 0; i < AlpineTextureImportConfigurator.RequiredTextureNames.Length; i++)
                Assert(manifest.Contains(AlpineTextureImportConfigurator.RequiredTextureNames[i]), "Manifest kurang tekstur.");
            for (int i = 0; i < AlpineStage4ImportConfigurator.RequiredModelNames.Length; i++)
                Assert(manifest.Contains(AlpineStage4ImportConfigurator.RequiredModelNames[i]), "Manifest kurang model.");
            for (int i = 0; i < AlpineStage4ImportConfigurator.RequiredFontNames.Length; i++)
                Assert(manifest.Contains(AlpineStage4ImportConfigurator.RequiredFontNames[i]), "Manifest kurang font.");
            for (int i = 0; i < AlpineStage4ImportConfigurator.RequiredAudioNames.Length; i++)
                Assert(manifest.Contains(AlpineStage4ImportConfigurator.RequiredAudioNames[i]), "Manifest kurang audio.");
        }

        // ------------------------------------------------------------------ Suite 5 (Tahap 5: Hub 3x Cycle)

        private static void TestStage5Hub3xCycleAndStateReset()
        {
            // 1. Cek EditorBuildSettings memuat MainMenu (index 0) & AlpineProvingGround_Main (aktif)
            EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
            Assert(buildScenes != null && buildScenes.Length >= 2,
                $"EditorBuildSettings minimal harus mendaftarkan MainMenu dan AlpineProvingGround_Main agar Restart & Hub berjalan di Play Mode, aktual={buildScenes?.Length ?? 0}.");
            Assert(buildScenes[0].enabled && string.Equals(buildScenes[0].path, HubScenePath, StringComparison.OrdinalIgnoreCase),
                $"Scene index 0 di EditorBuildSettings harus '{HubScenePath}', aktual='{buildScenes[0].path}'.");

            bool hasGameSceneInBuild = false;
            for (int i = 0; i < buildScenes.Length; i++)
            {
                if (buildScenes[i].enabled && string.Equals(buildScenes[i].path, ScenePath, StringComparison.OrdinalIgnoreCase))
                {
                    hasGameSceneInBuild = true;
                    break;
                }
            }
            Assert(hasGameSceneInBuild, $"'{ScenePath}' belum aktif di EditorBuildSettings.");

            // 2. Cek integritas scene Hub MainMenu.unity
            Scene hubScene = OpenSceneRequired(HubScenePath);
            Assert(CountInScene<Camera>(hubScene) == 1, "MainMenu harus memiliki tepat 1 Camera.");
            Assert(CountInScene<AudioListener>(hubScene) == 1, "MainMenu harus memiliki tepat 1 AudioListener.");
            Assert(CountInScene<EventSystem>(hubScene) == 1, "MainMenu harus memiliki tepat 1 EventSystem.");

            HubManager hubManager = FindInScene<HubManager>(hubScene);
            HubExitDialog exitDialog = FindInScene<HubExitDialog>(hubScene);
            Assert(hubManager != null && exitDialog != null, "HubManager atau HubExitDialog hilang dari MainMenu.");

            Canvas hubCanvas = FindInScene<Canvas>(hubScene);
            Transform cardTr = hubCanvas.transform.Find("Card_AlpineProvingGround");
            Assert(cardTr != null, "Kartu 'Card_AlpineProvingGround' tidak ditemukan di MainMenu.");

            Button cardBtn = cardTr.GetComponent<Button>();
            Assert(cardBtn != null && cardBtn.onClick.GetPersistentEventCount() >= 1,
                "Card_AlpineProvingGround harus memiliki persistent listener.");
            Assert(cardBtn.onClick.GetPersistentTarget(0) == hubManager &&
                   cardBtn.onClick.GetPersistentMethodName(0) == nameof(HubManager.LoadAlpineProvingGround),
                "Card_AlpineProvingGround wajib memanggil HubManager.LoadAlpineProvingGround.");

            HubRecordLabel alpineRecordLabel = cardTr.GetComponentInChildren<HubRecordLabel>(true);
            Assert(alpineRecordLabel != null, "HubRecordLabel hilang dari Card_AlpineProvingGround.");

            // Verifikasi thumbnail 16:9 milik Hub terpasang bersih tanpa menabrak judul game
            Transform thumbFrameTr = cardTr.Find("ThumbFrame");
            Transform thumbTr = thumbFrameTr != null ? thumbFrameTr.Find("Thumb") : cardTr.Find("Thumb");
            Transform nameTr = cardTr.Find("Name");
            Assert(thumbTr != null && nameTr != null, "Thumb atau Name hilang dari Card_AlpineProvingGround.");
            Image thumbImg = thumbTr.GetComponent<Image>();
            Assert(thumbImg != null && thumbImg.sprite != null,
                "Card_AlpineProvingGround wajib memakai Sprite thumbnail dari Assets/Hub/Textures/.");
            string thumbAssetPath = AssetDatabase.GetAssetPath(thumbImg.sprite);
            Assert(thumbAssetPath.StartsWith("Assets/Hub/Textures/", StringComparison.Ordinal),
                $"Thumbnail Hub harus berada di Assets/Hub/Textures/ (isolasi aset), aktual='{thumbAssetPath}'.");
            if (thumbFrameTr is RectTransform tfRt && nameTr is RectTransform nmRt)
            {
                float thumbBottom = tfRt.anchoredPosition.y - tfRt.sizeDelta.y;
                float nameTop = nmRt.anchoredPosition.y;
                Assert(nameTop <= thumbBottom - 10f,
                    $"Judul kartu menabrak/terlalu dekat dengan thumbnail: nameTop={nameTop}, thumbBottom={thumbBottom}.");
            }
            Text nameText = nameTr.GetComponent<Text>();
            Assert(nameText != null && nameText.horizontalOverflow == HorizontalWrapMode.Wrap,
                "Teks judul kartu Hub wajib mengaktifkan HorizontalWrapMode.Wrap agar tidak meluber keluar kartu.");

            ClearScorePrefs();
            alpineRecordLabel.Refresh();
            Text initialLabelText = alpineRecordLabel.GetComponent<Text>();
            Assert(initialLabelText.text == "Belum ada rekor",
                $"Label rekor awal sebelum main harus 'Belum ada rekor', aktual='{initialLabelText.text}'.");

            // 3. Simulasi 3 siklus penuh berturut-turut: Hub -> AlpineProvingGround -> GameOver -> ReturnToHub -> Hub
            float[] cycleTargetMeters = { 250f, 620f, 1150f };
            for (int cycle = 0; cycle < 3; cycle++)
            {
                // Masuk ke game dari Hub
                Scene gameScene = OpenSceneRequired(ScenePath);
                Assert(CountInScene<AudioListener>(gameScene) == 1, $"Siklus {cycle + 1}: AudioListener game harus 1.");
                Assert(CountInScene<EventSystem>(gameScene) == 1, $"Siklus {cycle + 1}: EventSystem game harus 1.");

                AlpineProvingGroundManager manager = FindInScene<AlpineProvingGroundManager>(gameScene);
                AeroSledController sled = FindInScene<AeroSledController>(gameScene);
                PoolManager pool = FindInScene<PoolManager>(gameScene);
                AlpineCameraRig camRig = FindInScene<AlpineCameraRig>(gameScene);
                AlpineHudController hud = FindInScene<AlpineHudController>(gameScene);
                AlpineAudioController audioCtrl = FindInScene<AlpineAudioController>(gameScene);

                manager.ResetRunState(100 + cycle);
                manager.BeginRun();
                manager.AddBonusDistance(cycleTargetMeters[cycle]);

                for (int step = 0; step < 30; step++)
                {
                    manager.TickGameplay(0.05f);
                    sled.TickController(0.05f);
                    camRig.TickCamera(0.05f);
                }

                // Uji Dash, Shield, Near-Miss, Pause, Resume
                Assert(sled.TryActivateDash(), $"Siklus {cycle + 1}: Overdrive Dash gagal aktif.");
                Assert(sled.GrantShield(), $"Siklus {cycle + 1}: Aero-Deflector Shield gagal aktif.");
                manager.RegisterNearMiss();
                manager.SetPaused(true);
                Assert(manager.CurrentState == GameRunState.Paused, $"Siklus {cycle + 1}: Gagal masuk state Paused.");
                manager.SetPaused(false);
                Assert(manager.CurrentState == GameRunState.Playing, $"Siklus {cycle + 1}: Gagal kembali Playing.");

                if (cycle == 2)
                {
                    Assert(manager.ClearSurge.IsSurgeActive, "Siklus 3 (>= 1150 m) wajib mengaktifkan Clear Surge.");
                }

                // Trigger Game Over -> simpan rekor ke MultiverseScores & PlayerPrefs
                manager.TriggerGameOver();
                manager.TickUnscaled(0.55f);
                hud.SyncHud(0.05f);
                Assert(manager.IsGameOverPanelVisible, $"Siklus {cycle + 1}: Panel Game Over wajib muncul setelah 0,5 dtk.");
                Assert(pool.RuntimeExpansionCount == 0,
                    $"Siklus {cycle + 1}: PoolManager ekspansi={pool.RuntimeExpansionCount} (harus 0).");

                float recordedMeters = MultiverseScores.Load(ScoreTracker.GameFolder, 0f);
                Assert(recordedMeters >= cycleTargetMeters[cycle],
                    $"Siklus {cycle + 1}: MultiverseScores harus >= {cycleTargetMeters[cycle]}, aktual={recordedMeters}.");

                // Simulasi pembersihan ReturnToHub (stop audio, normalisasi TimeScale, AudioListener, Cursor)
                audioCtrl.StopAllAudio();
                Time.timeScale = 1f;
                AudioListener.pause = false;
                AudioListener.volume = 1f;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;

                AudioSource[] allSources = Object.FindObjectsOfType<AudioSource>(true);
                for (int s = 0; s < allSources.Length; s++)
                {
                    Assert(!allSources[s].isPlaying, $"Siklus {cycle + 1}: AudioSource '{allSources[s].name}' masih memutar saat keluar ke Hub.");
                }

                // Kembali ke Hub & cek sinkronisasi rekor + state global bersih
                hubScene = OpenSceneRequired(HubScenePath);
                Assert(CountInScene<AudioListener>(hubScene) == 1, $"Siklus {cycle + 1}: AudioListener di Hub harus 1.");
                Assert(Mathf.Approximately(Time.timeScale, 1f), $"Siklus {cycle + 1}: Time.timeScale di Hub harus 1.");
                Assert(!AudioListener.pause && Mathf.Approximately(AudioListener.volume, 1f),
                    $"Siklus {cycle + 1}: State AudioListener di Hub harus bersih.");
                Assert(Cursor.visible && Cursor.lockState == CursorLockMode.None,
                    $"Siklus {cycle + 1}: Kursor di Hub harus terlihat dan tidak terkunci.");

                Canvas refreshedHubCanvas = FindInScene<Canvas>(hubScene);
                HubRecordLabel refreshedLabel = refreshedHubCanvas.transform.Find("Card_AlpineProvingGround")
                    .GetComponentInChildren<HubRecordLabel>(true);
                refreshedLabel.Refresh();

                string expectedFormatted = string.Format("Rekor: {0:0} m", recordedMeters);
                string actualFormatted = refreshedLabel.GetComponent<Text>().text;
                Assert(actualFormatted == expectedFormatted,
                    $"Siklus {cycle + 1}: Teks HubRecordLabel harus '{expectedFormatted}', aktual='{actualFormatted}'.");

                Debug.Log($"[Stage5Verify] INFO | Siklus Hub #{cycle + 1}/3 terverifikasi: '{actualFormatted}', TimeScale=1, Audio=bersih.");
            }
        }

        // ------------------------------------------------------------------ Suite 6 (Tahap 5: Endurance 60 dtk & Budget)

        private static void TestStage5Endurance60sAndBudget()
        {
            Scene gameScene = OpenSceneRequired(ScenePath);
            AlpineProvingGroundManager manager = FindInScene<AlpineProvingGroundManager>(gameScene);
            AeroSledController sled = FindInScene<AeroSledController>(gameScene);
            PoolManager pool = FindInScene<PoolManager>(gameScene);
            TrackPoolScroller trackScroller = FindInScene<TrackPoolScroller>(gameScene);
            AlpineCameraRig camRig = FindInScene<AlpineCameraRig>(gameScene);
            AlpineHudController hud = FindInScene<AlpineHudController>(gameScene);
            AlpineAudioController audioCtrl = FindInScene<AlpineAudioController>(gameScene);

            ClearScorePrefs();
            manager.ResetRunState(2026);
            manager.BeginRun();

            // Simulasi penuh 60,0 detik gameplay kontinu (1.200 frame @ 20 Hz = 60 dtk)
            const float dt = 0.05f;
            int surgeActivations = 0;
            bool wasSurge = false;
            for (int i = 0; i < 1200; i++)
            {
                if (i % 45 == 10) sled.RequestLaneSwitch((i % 90 == 10) ? -1 : 1);
                if (i % 150 == 60) sled.TryActivateDash();

                manager.TickGameplay(dt);
                sled.TickController(dt);
                camRig.TickCamera(dt);
                hud.SyncHud(dt);

                bool nowSurge = manager.ClearSurge.IsSurgeActive;
                if (nowSurge && !wasSurge) surgeActivations++;
                wasSurge = nowSurge;
            }

            Assert(manager.CurrentSpeed >= 39.99f && manager.CurrentSpeed <= 40.01f,
                $"Setelah 60 detik, kecepatan harus mencapai puncak 40 m/s, aktual={manager.CurrentSpeed:F2}.");
            Assert(manager.DistanceMeters >= 1500f,
                $"Setelah 60 detik, jarak tempuh harus >= 1500 m, aktual={manager.DistanceMeters:F1} m.");
            Assert(surgeActivations >= 1,
                $"Clear Surge wajib aktif minimal 1x dalam sesi 60 detik (>= 1000 m), aktual={surgeActivations}.");
            Assert(trackScroller.RecycleCount >= 70,
                $"TrackPoolScroller harus me-recycle segmen secara kontinu (>= 70x), aktual={trackScroller.RecycleCount}.");
            Assert(pool.RuntimeExpansionCount == 0,
                $"PoolManager tidak boleh melakukan ekspansi runtime dalam 60 detik penuh, aktual={pool.RuntimeExpansionCount}.");
            Assert(camRig.CurrentFov >= 73.5f,
                $"FOV kamera pada kecepatan puncak harus ~74°, aktual={camRig.CurrentFov:F2}°.");
            Assert(audioCtrl.CurrentTurbinePitch > 1.40f,
                $"Pitch turbin pada kecepatan puncak harus > 1.40, aktual={audioCtrl.CurrentTurbinePitch:F2}.");

            // Budget segitiga: setelah ResetRunState, seluruh objek prewarm pool sudah berada di bawah Systems.
            // Maka CountSceneTris(gameScene, false) = total worst-case (statis + semua objek pool),
            // sedangkan CountSceneTris(gameScene, true) = total aktif yang sedang dirender pada frame ke-1200.
            int totalWorstCaseTris = CountSceneTris(gameScene, activeOnly: false);
            int activeRenderedTris = CountSceneTris(gameScene, activeOnly: true);
            int pooledTris = CountPrewarmedPoolTris(pool);
            int staticSceneTris = totalWorstCaseTris - pooledTris;
            Assert(totalWorstCaseTris < 50000,
                $"Budget tris terburuk (scene + seluruh pool) harus < 50.000, aktual={totalWorstCaseTris} (statis={staticSceneTris}, pool={pooledTris}).");

            // Budget ukuran folder game efisien (< 50 MB)
            long totalBytes = 0;
            string[] allFiles = Directory.GetFiles(GameFolder, "*", SearchOption.AllDirectories);
            for (int i = 0; i < allFiles.Length; i++)
            {
                totalBytes += new FileInfo(allFiles[i]).Length;
            }
            double totalMb = totalBytes / (1024.0 * 1024.0);
            Assert(totalMb < 50.0, $"Ukuran folder game melebihi batas efisiensi 50 MB: {totalMb:F2} MB.");

            Debug.Log($"[Stage5Verify] INFO | Endurance 60s PASS: jarak={manager.DistanceMeters:F1} m, speed={manager.CurrentSpeed:F1} m/s, " +
                      $"trackRecycles={trackScroller.RecycleCount}, clearSurges={surgeActivations}, poolExpansions={pool.RuntimeExpansionCount}, " +
                      $"activeTris={activeRenderedTris}, worstCaseTris={totalWorstCaseTris} (statis={staticSceneTris}, pool={pooledTris}), folderSize={totalMb:F2} MB.");
        }

        // ------------------------------------------------------------------ Helpers

        private static void AddBuildSceneIfImported(
            string scenePath,
            List<EditorBuildSettingsScene> target,
            HashSet<string> added)
        {
            if (added.Contains(scenePath)) return;
            string guid = AssetDatabase.AssetPathToGUID(scenePath);
            Assert(!string.IsNullOrEmpty(guid), $"Scene '{scenePath}' belum memiliki GUID di AssetDatabase.");
            target.Add(new EditorBuildSettingsScene(scenePath, true));
            added.Add(scenePath);
        }

        private static Scene OpenSceneRequired(string path)
        {
            Assert(File.Exists(path), $"Scene wajib tidak ditemukan: '{path}'.");
            return EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }

        private static void AssertNoMissingScriptsInScene(Scene scene, string label)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                AssertNoMissingScriptsInHierarchy(roots[i], label);
            }
        }

        private static void AssertNoMissingScriptsInHierarchy(GameObject root, string label)
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transforms[i].gameObject);
                Assert(missing == 0,
                    $"Missing Script ({missing}) ditemukan pada '{transforms[i].name}' di '{label}'.");
            }
        }

        private static void AssertTriggerAndKinematicBody(GameObject go, string label)
        {
            Collider col = go.GetComponent<Collider>();
            Rigidbody rb = go.GetComponent<Rigidbody>();
            Assert(col != null && col.isTrigger,
                $"'{label}' wajib memiliki Trigger Collider di root untuk OnTriggerEnter Play Mode.");
            Assert(rb != null && rb.isKinematic && !rb.useGravity,
                $"'{label}' wajib memiliki Kinematic Rigidbody (useGravity=false) di root untuk OnTriggerEnter Play Mode.");
        }

        private static int CountMeshTris(Mesh mesh)
        {
            if (mesh == null) return 0;
            int total = 0;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                total += (int)(mesh.GetIndexCount(s) / 3);
            }

            return total;
        }

        private static int CountSceneTris(Scene scene, bool activeOnly = false)
        {
            int total = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                MeshFilter[] filters = roots[i].GetComponentsInChildren<MeshFilter>(!activeOnly);
                for (int f = 0; f < filters.Length; f++)
                {
                    if (activeOnly && !filters[f].gameObject.activeInHierarchy) continue;
                    total += CountMeshTris(filters[f].sharedMesh);
                }
            }

            return total;
        }

        private static int CountPrewarmedPoolTris(PoolManager pool)
        {
            if (pool == null) return 0;
            int total = 0;
            SerializedObject so = new SerializedObject(pool);
            SerializedProperty entries = so.FindProperty("prewarmEntries");
            if (entries != null && entries.isArray)
            {
                for (int i = 0; i < entries.arraySize; i++)
                {
                    SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                    GameObject prefab = entry.FindPropertyRelative("Prefab").objectReferenceValue as GameObject;
                    int count = entry.FindPropertyRelative("Count").intValue;
                    if (prefab == null || count <= 0) continue;

                    MeshFilter[] filters = prefab.GetComponentsInChildren<MeshFilter>(true);
                    int prefabTris = 0;
                    for (int f = 0; f < filters.Length; f++)
                    {
                        prefabTris += CountMeshTris(filters[f].sharedMesh);
                    }

                    total += prefabTris * count;
                }
            }

            return total;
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

        private static int CountInScene<T>(Scene scene) where T : Component
        {
            int count = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                count += roots[i].GetComponentsInChildren<T>(true).Length;
            }

            return count;
        }

        private static void RenderCameraToPng(Camera cam, Canvas canvas, int width, int height, string outputPath)
        {
            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture prevTarget = cam.targetTexture;
            try
            {
                cam.targetTexture = rt;
                cam.aspect = (float)width / height;
                RenderTexture.active = rt;
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(canvas.GetComponent<RectTransform>());
                cam.Render();

                Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply(false, false);
                File.WriteAllBytes(outputPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            finally
            {
                cam.ResetAspect();
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                rt.Release();
                Object.DestroyImmediate(rt);
            }
        }

        private static string ParseCaptureDirArg()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-captureDir" && !string.IsNullOrEmpty(args[i + 1]))
                {
                    return args[i + 1];
                }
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
