using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Multiverse.EditorTools;
using Multiverse.Hub;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Multiverse.Games.AlpineProvingGround.EditorTools
{
    /// <summary>
    /// Verifikator otomatis Tahap 3 (scene, material PBR & 23 tekstur, HUD SCN-010 & 1080p/768p,
    /// integrasi Hub, simulasi alur runtime penuh, dan capture tangkapan layar batch-mode).
    /// </summary>
    public static class AlpineProvingGroundStage3Verifier
    {
        private const string ScenePath = AlpineProvingGroundSceneBuilder.ScenePath;
        private const string PrefabsFolder = AlpineProvingGroundSceneBuilder.PrefabsFolder;
        private const string MaterialsFolder = AlpineProvingGroundSceneBuilder.MaterialsFolder;

        private sealed class PlayerPrefsBackup
        {
            public bool HasHubBest;
            public float HubBest;
            public bool HasBestScore;
            public int BestScore;
            public bool HasBestDistance;
            public float BestDistance;
        }

        [MenuItem("Tools/Multiverse/AlpineProvingGround/Run Stage 3 Verification", false, 43)]
        public static void RunFromMenu()
        {
            int failed = RunAllSuites(out int passed);
            Debug.Log($"[Stage3Verify] SUMMARY: {passed} PASS, {failed} FAIL");
        }

        public static void RunFromCommandLine()
        {
            int failed = 1;
            try
            {
                failed = RunAllSuites(out int passed);
                Debug.Log($"[Stage3Verify] SUMMARY: {passed} PASS, {failed} FAIL");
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

        public static void CaptureVerificationScreenshotsFromCommandLine()
        {
            PlayerPrefsBackup backup = BackupPrefs();
            float originalTimeScale = Time.timeScale;
            bool originalAudioPause = AudioListener.pause;

            try
            {
                string captureDir = ParseCaptureDirArg() ?? Path.Combine("Temp", "Stage3Captures");
                Directory.CreateDirectory(captureDir);

                Scene scene = OpenMainScene();
                CollectSceneRefs(
                    scene,
                    out Camera mainCam,
                    out _,
                    out Canvas canvas,
                    out AlpineProvingGroundManager manager,
                    out PoolManager pool,
                    out ProvingGroundSpawner _,
                    out TrackPoolScroller _,
                    out AlpineCameraRig cameraRig,
                    out AlpineHudController hud,
                    out AeroSledController sled,
                    out GameObject _,
                    out GameObject _);

                Transform countdownTr = canvas.transform.Find("TopSafeOverlay/Countdown");
                if (countdownTr != null) countdownTr.gameObject.SetActive(false);

                manager.ResetRunState(77);
                manager.BeginRun();
                manager.AddBonusDistance(425f);
                for (int i = 0; i < 18; i++)
                {
                    manager.TickGameplay(0.05f);
                }

                sled.GrantShield();
                manager.RegisterNearMiss();

                // Tempatkan objek showcase agar 3D PBR & ground decal terlihat jelas di frame
                GameObject decalGo = pool.Spawn(PoolKey.GroundDecal, new Vector3(-3f, GroundDecalTelegraph.DecalHeightY, 18f), Quaternion.identity);
                GroundDecalTelegraph decal = decalGo != null ? decalGo.GetComponent<GroundDecalTelegraph>() : null;
                GameObject crateGo = pool.Spawn(PoolKey.BallastCrate, new Vector3(-3f, 16f, 18f), Quaternion.identity);
                if (crateGo != null && crateGo.TryGetComponent(out BallastCrateObstacle crate))
                {
                    crate.Configure(0, 3.0f, decal, pool);
                    crate.TickObstacle(0.62f, 0f); // turun di mid-frame tepat di atas reticle target oranye Y=0.02
                }

                GameObject gateGo = pool.Spawn(PoolKey.HydraulicBlastGate, new Vector3(0f, 1.0f, 36f), Quaternion.identity);
                if (gateGo != null && gateGo.TryGetComponent(out HydraulicBlastGateObstacle gate))
                {
                    gate.Configure(1, 2, 3.0f);
                }

                GameObject sweeperGo = pool.Spawn(PoolKey.MotorizedRailSweeper, new Vector3(0f, 0.8f, 54f), Quaternion.identity);
                if (sweeperGo != null && sweeperGo.TryGetComponent(out MotorizedRailSweeperObstacle sweeper))
                {
                    sweeper.Configure(0, 1, 3.0f, 1.5f, 0.4f);
                }

                GameObject beaconGo1 = pool.Spawn(PoolKey.TelemetryBeacon, new Vector3(0f, 0.7f, 12f), Quaternion.identity);
                if (beaconGo1 != null && beaconGo1.TryGetComponent(out TelemetryBeaconPickup b1)) b1.Configure(1, 3.0f);

                GameObject beaconGo2 = pool.Spawn(PoolKey.TelemetryBeacon, new Vector3(3f, 0.7f, 24f), Quaternion.identity);
                if (beaconGo2 != null && beaconGo2.TryGetComponent(out TelemetryBeaconPickup b2)) b2.Configure(2, 3.0f);

                hud.SyncHud(0.05f);
                cameraRig.TickCamera(0.25f);

                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = mainCam;
                canvas.planeDistance = 0.5f;

                RenderCameraToPng(mainCam, canvas, 1920, 1080, Path.Combine(captureDir, "stage3_gameplay_1920x1080.png"));
                RenderCameraToPng(mainCam, canvas, 1366, 768, Path.Combine(captureDir, "stage3_gameplay_1366x768.png"));

                // Tangkapan layar showcase saat Overdrive NOS aktif (~0.65 dtk pasca-aktivasi)
                Assert(sled.TryActivateDash(), "Aktivasi NOS untuk screenshot stage3_nos_active gagal.");
                for (int s = 0; s < 13; s++)
                {
                    manager.TickGameplay(0.05f);
                    sled.TickController(0.05f);
                    cameraRig.TickCamera(0.05f);
                    hud.SyncHud(0.05f);
                }
                RenderCameraToPng(mainCam, canvas, 1920, 1080, Path.Combine(captureDir, "stage3_nos_active_1920x1080.png"));

                manager.TriggerGameOver();
                manager.TickUnscaled(0.55f);
                hud.SyncHud(0.05f);
                RenderCameraToPng(mainCam, canvas, 1920, 1080, Path.Combine(captureDir, "stage3_gameover_1920x1080.png"));

                // Kembalikan scene bersih tanpa menyimpan perubahan sementara
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                Debug.Log($"[Stage3Verify] Screenshot berhasil disimpan ke: {captureDir}");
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
                Time.timeScale = originalTimeScale;
                AudioListener.pause = originalAudioPause;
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
                RunSuite("1_Scene_Camera_Audio_Lighting", TestSceneCameraAudioLighting, ref passed, ref failed);
                RunSuite("2_Realistic_PBR_Materials_And_Textures", TestRealisticPbrMaterialsAndTextures, ref passed, ref failed);
                RunSuite("3_Canvas_SCN010_And_Responsive_1080p_768p", TestCanvasScn010AndResponsive, ref passed, ref failed);
                RunSuite("4_Hub_Integration_And_PersistentListeners", TestHubIntegrationAndListeners, ref passed, ref failed);
                RunSuite("5_Full_Runtime_Flow_Simulation", TestFullRuntimeFlowSimulation, ref passed, ref failed);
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
                Debug.Log($"[Stage3Verify] PASS | {suiteName}");
            }
            catch (Exception ex)
            {
                failed++;
                Debug.LogError($"[Stage3Verify] FAIL | {suiteName} | {ex.Message}\n{ex.StackTrace}");
            }
        }

        // ------------------------------------------------------------------ Suite 1

        private static void TestSceneCameraAudioLighting()
        {
            Scene scene = OpenMainScene();
            GameObject[] roots = scene.GetRootGameObjects();

            List<Camera> cameras = new List<Camera>();
            List<AudioListener> listeners = new List<AudioListener>();
            List<Light> lights = new List<Light>();
            int reflectionProbes = 0;
            int meshColliders = 0;
            int forbiddenComponents = 0;

            for (int r = 0; r < roots.Length; r++)
            {
                Component[] comps = roots[r].GetComponentsInChildren<Component>(true);
                for (int c = 0; c < comps.Length; c++)
                {
                    Component comp = comps[c];
                    if (comp == null) continue;

                    if (comp is Camera cam) cameras.Add(cam);
                    else if (comp is AudioListener al) listeners.Add(al);
                    else if (comp is Light l) lights.Add(l);
                    else if (comp is ReflectionProbe) reflectionProbes++;
                    else if (comp is MeshCollider) meshColliders++;

                    string typeName = comp.GetType().Name;
                    if (typeName.Contains("PostProcess") || typeName == "Projector")
                    {
                        forbiddenComponents++;
                    }
                }
            }

            Assert(cameras.Count == 1, $"Harus ada tepat 1 Camera di scene, aktual={cameras.Count}.");
            Assert(listeners.Count == 1, $"Harus ada tepat 1 AudioListener di scene, aktual={listeners.Count}.");
            Assert(lights.Count == 1 && lights[0].type == LightType.Directional,
                $"Harus ada tepat 1 Directional Light, aktual={lights.Count}.");
            Assert(RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear,
                "Built-in Linear Fog harus aktif di scene.");
            Assert(reflectionProbes == 0, $"ReflectionProbe tidak boleh ada di scene, aktual={reflectionProbes}.");
            Assert(meshColliders == 0, $"MeshCollider tidak boleh ada di scene, aktual={meshColliders}.");
            Assert(forbiddenComponents == 0, "Tidak boleh ada PostProcess atau Projector di scene.");

            ParticleSystem[] particles = cameras[0].GetComponentsInChildren<ParticleSystem>(true);
            Assert(particles.Length >= 1, "SpeedStreaks ParticleSystem harus terpasang.");
            for (int i = 0; i < particles.Length; i++)
            {
                Assert(particles[i].main.maxParticles <= 40,
                    $"Partikel speed streaks maxParticles harus <= 40, aktual={particles[i].main.maxParticles}.");
            }
        }

        // ------------------------------------------------------------------ Suite 2

        private static void TestRealisticPbrMaterialsAndTextures()
        {
            // Cek semua 23 tekstur wajib
            for (int i = 0; i < AlpineTextureImportConfigurator.RequiredTextureNames.Length; i++)
            {
                string texName = AlpineTextureImportConfigurator.RequiredTextureNames[i];
                string texPath = AlpineTextureImportConfigurator.TexturesFolder + "/" + texName;
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                Assert(tex != null, $"Tekstur wajib hilang: '{texPath}'.");
                Assert(tex.width <= 1024 && tex.height <= 1024,
                    $"Resolusi tekstur '{texName}' melebihi 1024px ({tex.width}x{tex.height}).");

                TextureImporter importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
                Assert(importer != null && !importer.isReadable,
                    $"Read/Write Enabled harus mati pada '{texName}'.");
            }

            // Cek renderer di scene
            Scene scene = OpenMainScene();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                Renderer[] renderers = roots[r].GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    ValidateRendererMaterials(renderers[i], requireInstancing: false);
                }
            }

            // Cek 7 prefab di Prefabs/
            string[] prefabNames =
            {
                "P_TrackSegment.prefab",
                "P_BallastCrate.prefab",
                "P_GroundDecal.prefab",
                "P_HydraulicBlastGate.prefab",
                "P_MotorizedRailSweeper.prefab",
                "P_TelemetryBeacon.prefab",
                "P_AeroDeflectorPickup.prefab"
            };

            for (int p = 0; p < prefabNames.Length; p++)
            {
                string path = PrefabsFolder + "/" + prefabNames[p];
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert(prefab != null, $"Prefab wajib tidak ditemukan: '{path}'.");
                Assert(prefab.GetComponentsInChildren<MeshCollider>(true).Length == 0,
                    $"Prefab '{prefabNames[p]}' dilarang memakai MeshCollider.");

                Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
                Assert(renderers.Length > 0, $"Prefab '{prefabNames[p]}' harus memiliki Renderer.");
                for (int i = 0; i < renderers.Length; i++)
                {
                    ValidateRendererMaterials(renderers[i], requireInstancing: true);
                }
            }
        }

        private static void ValidateRendererMaterials(Renderer renderer, bool requireInstancing)
        {
            Material[] mats = renderer.sharedMaterials;
            Assert(mats != null && mats.Length > 0, $"Renderer '{renderer.name}' tidak memiliki material.");

            for (int m = 0; m < mats.Length; m++)
            {
                Material mat = mats[m];
                Assert(mat != null, $"Renderer '{renderer.name}' memiliki slot material null.");
                Assert(!mat.name.Contains("Default-Material"),
                    $"Renderer '{renderer.name}' dilarang memakai Default-Material.");

                string matPath = AssetDatabase.GetAssetPath(mat);
                Assert(matPath.StartsWith(MaterialsFolder + "/", StringComparison.Ordinal),
                    $"Material '{mat.name}' pada '{renderer.name}' harus berada di '{MaterialsFolder}/', aktual='{matPath}'.");

                Texture mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                Assert(mainTex != null, $"Material '{mat.name}' wajib memiliki tekstur _MainTex (tanpa warna polos).");
                string texPath = AssetDatabase.GetAssetPath(mainTex);
                Assert(texPath.StartsWith(AlpineTextureImportConfigurator.TexturesFolder + "/", StringComparison.Ordinal),
                    $"Tekstur '{mainTex.name}' pada material '{mat.name}' harus berada di folder Textures game.");

                Assert(!mat.IsKeywordEnabled("_EMISSION"),
                    $"Material '{mat.name}' dilarang mengaktifkan keyword _EMISSION.");

                if (requireInstancing)
                {
                    Assert(mat.enableInstancing, $"Material '{mat.name}' pada prefab berulang wajib mengaktifkan enableInstancing.");
                }
            }
        }

        // ------------------------------------------------------------------ Suite 3

        private static void TestCanvasScn010AndResponsive()
        {
            Scene scene = OpenMainScene();
            CollectSceneRefs(
                scene,
                out _,
                out _,
                out Canvas canvas,
                out _,
                out _,
                out _,
                out _,
                out _,
                out _,
                out _,
                out _,
                out _);

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            Assert(scaler != null, "CanvasScaler wajib terpasang pada Canvas.");
            Assert(scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize,
                "CanvasScaler harus ScaleWithScreenSize.");
            Assert(Mathf.Approximately(scaler.referenceResolution.x, 1920f) &&
                   Mathf.Approximately(scaler.referenceResolution.y, 1080f),
                "ReferenceResolution harus 1920x1080.");
            Assert(scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.MatchWidthOrHeight &&
                   Mathf.Approximately(scaler.matchWidthOrHeight, 0.5f),
                "ScreenMatchMode harus MatchWidthOrHeight = 0.5.");

            // Cek seluruh Button patuh SCN-010
            Button[] buttons = canvas.GetComponentsInChildren<Button>(true);
            Assert(buttons.Length >= 6, $"Minimal 6 tombol UI diharapkan, ditemukan {buttons.Length}.");
            for (int i = 0; i < buttons.Length; i++)
            {
                Image img = buttons[i].GetComponent<Image>();
                Assert(img != null, $"Button '{buttons[i].name}' wajib memiliki komponen Image.");
                Assert(img.color == Color.white,
                    $"Aturan SCN-010 dilanggar pada '{buttons[i].name}': Image.color harus putih (#FFFFFFFF), aktual={img.color}.");
            }

            // Cek seluruh Text >= 28 px
            Text[] texts = canvas.GetComponentsInChildren<Text>(true);
            Assert(texts.Length >= 10, "Minimal 10 elemen Text HUD & menu diharapkan.");
            for (int i = 0; i < texts.Length; i++)
            {
                Assert(texts[i].fontSize >= 28,
                    $"Font size Text '{texts[i].name}' harus >= 28 px, aktual={texts[i].fontSize}.");
            }

            // Cek Safe Area & anti-overlap secara matematis pada 1920x1080 dan 1366x768
            ValidateResponsiveSafeAreaAndNoOverlap(canvas, scaler, 1920f, 1080f);
            ValidateResponsiveSafeAreaAndNoOverlap(canvas, scaler, 1366f, 768f);
        }

        private static void ValidateResponsiveSafeAreaAndNoOverlap(
            Canvas canvas,
            CanvasScaler scaler,
            float screenW,
            float screenH)
        {
            float logW = Mathf.Log(screenW / scaler.referenceResolution.x, 2f);
            float logH = Mathf.Log(screenH / scaler.referenceResolution.y, 2f);
            float scaleFactor = Mathf.Pow(2f, Mathf.Lerp(logW, logH, scaler.matchWidthOrHeight));
            Vector2 canvasSize = new Vector2(screenW / scaleFactor, screenH / scaleFactor);

            Rect safeBounds = new Rect(
                canvasSize.x * 0.05f,
                canvasSize.y * 0.05f,
                canvasSize.x * 0.90f,
                canvasSize.y * 0.90f);

            string[] hudPaths =
            {
                "TopSafeOverlay/HubButton",
                "SafeAreaRoot/TelemetryPanel",
                "SafeAreaRoot/SystemsPanel",
                "SafeAreaRoot/ClearSurgeBanner",
                "SafeAreaRoot/ControlsHint"
            };

            List<Rect> rects = new List<Rect>(hudPaths.Length);
            for (int i = 0; i < hudPaths.Length; i++)
            {
                Transform tr = canvas.transform.Find(hudPaths[i]);
                Assert(tr != null, $"Elemen HUD '{hudPaths[i]}' tidak ditemukan.");
                RectTransform rt = tr.GetComponent<RectTransform>();
                Rect r = ComputeCanvasSpaceRect(rt, canvasSize);

                Assert(r.xMin >= safeBounds.xMin - 1f && r.xMax <= safeBounds.xMax + 1f &&
                       r.yMin >= safeBounds.yMin - 1f && r.yMax <= safeBounds.yMax + 1f,
                    $"HUD '{hudPaths[i]}' keluar dari safe area 5% pada {screenW}x{screenH}: {r} vs {safeBounds}.");

                for (int j = 0; j < rects.Count; j++)
                {
                    Assert(!r.Overlaps(rects[j]),
                        $"HUD '{hudPaths[i]}' bertumpukan dengan '{hudPaths[j]}' pada {screenW}x{screenH}.");
                }

                rects.Add(r);
            }
        }

        private static Rect ComputeCanvasSpaceRect(RectTransform rt, Vector2 canvasSize)
        {
            // Berjalan dari root Canvas ke bawah untuk menghitung rect pada resolusi canvas target
            List<RectTransform> chain = new List<RectTransform>(4);
            Transform cur = rt;
            while (cur != null && cur.GetComponent<Canvas>() == null)
            {
                if (cur is RectTransform curRt) chain.Add(curRt);
                cur = cur.parent;
            }

            Rect parentRect = new Rect(0f, 0f, canvasSize.x, canvasSize.y);
            for (int i = chain.Count - 1; i >= 0; i--)
            {
                RectTransform node = chain[i];
                float anchorMinX = parentRect.xMin + node.anchorMin.x * parentRect.width;
                float anchorMaxX = parentRect.xMin + node.anchorMax.x * parentRect.width;
                float anchorMinY = parentRect.yMin + node.anchorMin.y * parentRect.height;
                float anchorMaxY = parentRect.yMin + node.anchorMax.y * parentRect.height;

                float width = (anchorMaxX - anchorMinX) + node.sizeDelta.x;
                float height = (anchorMaxY - anchorMinY) + node.sizeDelta.y;

                float pivotRefX = Mathf.Lerp(anchorMinX, anchorMaxX, node.pivot.x) + node.anchoredPosition.x;
                float pivotRefY = Mathf.Lerp(anchorMinY, anchorMaxY, node.pivot.y) + node.anchoredPosition.y;

                float xMin = pivotRefX - width * node.pivot.x;
                float yMin = pivotRefY - height * node.pivot.y;

                // Jika stretch (anchorMin != anchorMax), pakai offsetMin/offsetMax langsung
                if (!Mathf.Approximately(node.anchorMin.x, node.anchorMax.x))
                {
                    xMin = anchorMinX + node.offsetMin.x;
                    width = (anchorMaxX + node.offsetMax.x) - xMin;
                }

                if (!Mathf.Approximately(node.anchorMin.y, node.anchorMax.y))
                {
                    yMin = anchorMinY + node.offsetMin.y;
                    height = (anchorMaxY + node.offsetMax.y) - yMin;
                }

                parentRect = new Rect(xMin, yMin, width, height);
            }

            return parentRect;
        }

        // ------------------------------------------------------------------ Suite 4

        private static void TestHubIntegrationAndListeners()
        {
            Scene scene = OpenMainScene();
            CollectSceneRefs(
                scene,
                out _,
                out GameObject systems,
                out Canvas canvas,
                out AlpineProvingGroundManager _,
                out PoolManager _,
                out ProvingGroundSpawner _,
                out TrackPoolScroller _,
                out AlpineCameraRig _,
                out AlpineHudController _,
                out AeroSledController _,
                out GameObject pausePanel,
                out GameObject gameOverPanel);

            ReturnToHub rth = systems.GetComponent<ReturnToHub>();
            PauseMenu pm = systems.GetComponent<PauseMenu>();
            StartCountdown sc = systems.GetComponent<StartCountdown>();
            Assert(rth != null && pm != null && sc != null,
                "Komponen Hub (ReturnToHub, PauseMenu, StartCountdown) wajib terpasang di Systems.");

            Assert(pausePanel != null && !pausePanel.activeSelf, "PausePanel harus nonaktif di awal.");
            Assert(gameOverPanel != null && !gameOverPanel.activeSelf, "GameOverPanel harus nonaktif di awal.");

            Transform hubBtnTr = canvas.transform.Find("TopSafeOverlay/HubButton");
            Assert(hubBtnTr != null && hubBtnTr.gameObject.activeSelf, "HubButton harus aktif di pojok kiri atas.");

            Button[] buttons = canvas.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button btn = buttons[i];
                int count = btn.onClick.GetPersistentEventCount();
                Assert(count >= 1, $"Button '{btn.name}' harus memiliki minimal 1 persistent onClick listener.");
                for (int e = 0; e < count; e++)
                {
                    Object target = btn.onClick.GetPersistentTarget(e);
                    string methodName = btn.onClick.GetPersistentMethodName(e);
                    Assert(target != null && !string.IsNullOrEmpty(methodName),
                        $"Persistent listener rusak pada Button '{btn.name}'.");
                }
            }

            // Verifikasi konfigurasi target Hub pada ReturnToHub (scene MainMenu dibangun pada tahap integrasi Hub)
            FieldInfo hubField = typeof(ReturnToHub).GetField("hubSceneName", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert(hubField != null, "Field hubSceneName pada ReturnToHub tidak ditemukan.");
            string targetHubName = hubField.GetValue(rth) as string;
            Assert(targetHubName == "MainMenu", $"ReturnToHub.hubSceneName harus 'MainMenu', aktual='{targetHubName}'.");
            if (!File.Exists(SceneCatalog.HubScenePath))
            {
                Debug.Log($"[Stage3Verify] INFO | Hub scene '{SceneCatalog.HubScenePath}' belum dibangun (dijadwalkan di Tahap 5 integrasi Hub).");
            }
        }

        // ------------------------------------------------------------------ Suite 5

        private static void TestFullRuntimeFlowSimulation()
        {
            Scene scene = OpenMainScene();
            CollectSceneRefs(
                scene,
                out _,
                out _,
                out Canvas canvas,
                out AlpineProvingGroundManager manager,
                out PoolManager pool,
                out ProvingGroundSpawner spawner,
                out TrackPoolScroller trackScroller,
                out AlpineCameraRig cameraRig,
                out AlpineHudController hud,
                out AeroSledController sled,
                out GameObject _,
                out GameObject gameOverPanel);

            ClearScorePrefs();

            // 1. Ready -> Pool & Track prewarmed
            manager.ResetRunState(42);
            Assert(manager.CurrentState == GameRunState.Ready, "State awal harus Ready.");
            Assert(trackScroller.ActiveSegmentCount == 9, $"Segmen lintasan aktif harus 9, aktual={trackScroller.ActiveSegmentCount}.");
            Assert(pool.RuntimeExpansionCount == 0, $"RuntimeExpansionCount harus 0 setelah prewarm, aktual={pool.RuntimeExpansionCount}.");

            // 2. BeginRun -> Playing (track scroll, obstacles, FOV, HUD)
            manager.BeginRun();
            Assert(manager.CurrentState == GameRunState.Playing, "State harus Playing.");

            for (int i = 0; i < 160; i++)
            {
                manager.TickGameplay(0.05f); // 8 detik
                sled.TickController(0.05f);
                cameraRig.TickCamera(0.05f);
            }

            Assert(trackScroller.RecycleCount > 0, "TrackPoolScroller harus me-recycle segmen saat berjalan.");
            Assert(spawner.ActiveObstacleCount > 0, "ProvingGroundSpawner harus memunculkan rintangan.");
            Assert(manager.CurrentSpeed > 15f, "Kecepatan harus meningkat selama Playing.");
            Assert(cameraRig.CurrentFov > 60f, $"Camera FOV harus naik di atas 60°, aktual={cameraRig.CurrentFov}.");

            // 3. Dash (NOS), Shield, Near-Miss, Clear Surge
            float speedBeforeDash = manager.CurrentSpeed;
            float fovBeforeDash = cameraRig.CurrentFov;
            Assert(sled.TryActivateDash(), "Dash harus aktif.");
            cameraRig.TickCamera(0.05f);
            Assert(cameraRig.CurrentShakeAmplitude >= 0.08f,
                $"Aktivasi Overdrive NOS harus memicu shake kamera, aktual={cameraRig.CurrentShakeAmplitude}.");

            GameObject slipstreamGo = sled.transform.Find("DashSlipstream")?.gameObject;
            Assert(slipstreamGo != null && slipstreamGo.activeSelf, "Visual DashSlipstream harus aktif saat Dash.");

            for (int d = 0; d < 9; d++)
            {
                manager.TickGameplay(0.05f);
                sled.TickController(0.05f);
                cameraRig.TickCamera(0.05f);
                hud.SyncHud(0.05f);
            }

            Assert(manager.IsDashBoosting && manager.CurrentSpeed >= speedBeforeDash + 8f,
                $"Kecepatan harus melonjak nyata saat NOS aktif ({manager.CurrentSpeed:F2} vs sebelum {speedBeforeDash:F2}).");
            Assert(cameraRig.CurrentFov >= fovBeforeDash + 8f,
                $"Camera FOV harus melebar +8..11° saat NOS aktif ({cameraRig.CurrentFov:F2}° vs sebelum {fovBeforeDash:F2}°).");

            Image overdriveFill = canvas.transform.Find("SafeAreaRoot/SystemsPanel/OverdriveBarBg/OverdriveFill")?.GetComponent<Image>();
            Text overdriveStatus = canvas.transform.Find("SafeAreaRoot/SystemsPanel/OverdriveStatusText")?.GetComponent<Text>();
            Assert(overdriveFill != null && overdriveFill.rectTransform.anchorMax.x > 0.1f && overdriveFill.rectTransform.anchorMax.x < 0.99f,
                $"Drain bar Overdrive HUD harus menyusut saat NOS berjalan, aktual anchorMax.x={overdriveFill?.rectTransform.anchorMax.x}.");
            Assert(overdriveStatus != null && overdriveStatus.text == "OVERDRIVE NOS AKTIF",
                $"Label status Overdrive harus 'OVERDRIVE NOS AKTIF', aktual='{overdriveStatus?.text}'.");

            Assert(sled.GrantShield(), "Shield harus aktif.");
            cameraRig.TickCamera(0.05f);
            GameObject shieldGo = sled.transform.Find("AeroDeflectorShell")?.gameObject;
            Assert(shieldGo != null && shieldGo.activeSelf, "Visual AeroDeflectorShell harus aktif saat HasShield.");

            manager.RegisterNearMiss();
            manager.AddBonusDistance(1000f);
            manager.TickGameplay(0.05f);
            Assert(manager.ClearSurge.IsSurgeActive, "Clear Surge harus aktif pada >= 1000 m.");

            Transform surgeBanner = canvas.transform.Find("SafeAreaRoot/ClearSurgeBanner");
            Assert(surgeBanner != null && surgeBanner.gameObject.activeSelf, "Banner Clear Surge harus tampil saat surge aktif.");

            // 4. Pause -> Resume
            manager.SetPaused(true);
            Assert(manager.CurrentState == GameRunState.Paused, "State harus Paused.");
            manager.SetPaused(false);
            Assert(manager.CurrentState == GameRunState.Playing, "State harus kembali Playing.");

            // 5. GameOver + jeda panel 0.5 dtk -> Reset -> ReturnToHub check
            manager.TriggerGameOver();
            Assert(manager.IsGameOver && !gameOverPanel.activeSelf, "Panel kalah tidak boleh langsung aktif sebelum 0.5 dtk.");
            manager.TickUnscaled(0.09f);
            manager.TickUnscaled(0.45f);
            Assert(gameOverPanel.activeSelf && manager.IsGameOverPanelVisible, "Panel kalah harus aktif setelah 0.5 dtk.");

            Assert(pool.RuntimeExpansionCount == 0,
                $"PoolManager tidak boleh ekspansi di runtime, aktual={pool.RuntimeExpansionCount}.");

            manager.ResetRunState(42);
            Assert(manager.CurrentState == GameRunState.Ready, "ResetRunState harus kembali ke Ready.");
            Assert(!gameOverPanel.activeSelf, "Panel kalah harus tersembunyi setelah Reset.");

            // Kembalikan scene bersih pada akhir pengujian
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        // ------------------------------------------------------------------ Helpers

        private static Scene OpenMainScene()
        {
            Assert(File.Exists(ScenePath), $"Scene wajib tidak ditemukan: '{ScenePath}'.");
            return EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        private static void CollectSceneRefs(
            Scene scene,
            out Camera mainCam,
            out GameObject systems,
            out Canvas canvas,
            out AlpineProvingGroundManager manager,
            out PoolManager pool,
            out ProvingGroundSpawner spawner,
            out TrackPoolScroller trackScroller,
            out AlpineCameraRig cameraRig,
            out AlpineHudController hud,
            out AeroSledController sled,
            out GameObject pausePanel,
            out GameObject gameOverPanel)
        {
            mainCam = null;
            systems = null;
            canvas = null;
            manager = null;
            pool = null;
            spawner = null;
            trackScroller = null;
            cameraRig = null;
            hud = null;
            sled = null;
            pausePanel = null;
            gameOverPanel = null;

            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject go = roots[i];
                if (go.name == "Main Camera")
                {
                    mainCam = go.GetComponent<Camera>();
                    cameraRig = go.GetComponent<AlpineCameraRig>();
                }
                else if (go.name == "Systems")
                {
                    systems = go;
                    manager = go.GetComponent<AlpineProvingGroundManager>();
                    pool = go.GetComponent<PoolManager>();
                    spawner = go.GetComponent<ProvingGroundSpawner>();
                    trackScroller = go.GetComponent<TrackPoolScroller>();
                    hud = go.GetComponent<AlpineHudController>();
                }
                else if (go.name == "Canvas")
                {
                    canvas = go.GetComponent<Canvas>();
                }
                else if (go.name == "AeroSled")
                {
                    sled = go.GetComponent<AeroSledController>();
                }
            }

            Assert(mainCam != null && cameraRig != null, "Main Camera / AlpineCameraRig hilang dari scene.");
            Assert(systems != null && manager != null && pool != null && spawner != null && trackScroller != null && hud != null,
                "Komponen Systems wajib hilang dari scene.");
            Assert(canvas != null && sled != null, "Canvas atau AeroSled hilang dari scene.");

            pausePanel = canvas.transform.Find("PausePanel")?.gameObject;
            gameOverPanel = canvas.transform.Find("GameOverPanel")?.gameObject;
        }

        private static void RenderCameraToPng(
            Camera cam,
            Canvas canvas,
            int width,
            int height,
            string outputPath)
        {
            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture prevCamTarget = cam.targetTexture;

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

                byte[] png = tex.EncodeToPNG();
                File.WriteAllBytes(outputPath, png);
                Object.DestroyImmediate(tex);
            }
            finally
            {
                cam.ResetAspect();
                cam.targetTexture = prevCamTarget;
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
