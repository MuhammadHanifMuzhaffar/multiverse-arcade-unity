using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using Multiverse.Hub;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Multiverse.Games.AlpineProvingGround.EditorTools
{
    /// <summary>
    /// Harness uji otomatis batch-mode Tahap 2 untuk Alpine Proving Ground.
    /// Menu: Tools > Multiverse > AlpineProvingGround > Run Stage 2 Tests
    /// CLI: Unity -batchmode -quit -projectPath . -executeMethod Multiverse.Games.AlpineProvingGround.EditorTools.AlpineProvingGroundStage2TestRunner.RunFromCommandLine
    /// </summary>
    public static class AlpineProvingGroundStage2TestRunner
    {
        private const string ScriptsDir = "Assets/Games/AlpineProvingGround/Scripts";
        private const string EditorDir = "Assets/Games/AlpineProvingGround/Editor";

        private sealed class PlayerPrefsBackup
        {
            public bool HasHubBest;
            public float HubBest;
            public bool HasBestScore;
            public int BestScore;
            public bool HasBestDistance;
            public float BestDistance;
        }

        [MenuItem("Tools/Multiverse/AlpineProvingGround/Run Stage 2 Tests", false, 40)]
        public static void RunFromMenu()
        {
            int failed = RunAllSuites(out int passed);
            Debug.Log($"[Stage2Test] SUMMARY: {passed} PASS, {failed} FAIL");
        }

        public static void RunFromCommandLine()
        {
            int failed = 1;
            try
            {
                failed = RunAllSuites(out int passed);
                Debug.Log($"[Stage2Test] SUMMARY: {passed} PASS, {failed} FAIL");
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
            List<GameObject> tempObjects = new List<GameObject>(32);
            PlayerPrefsBackup backup = BackupPrefs();
            float originalTimeScale = Time.timeScale;
            bool originalAudioPause = AudioListener.pause;

            try
            {
                RunSuite("1_Generator_12000_Iterations", TestGenerator12000Iterations, ref passed, ref failed);
                RunSuite("2_StateMachine_Lifecycle", () => TestStateMachine(tempObjects), ref passed, ref failed);
                RunSuite("3_AeroSled_LaneSwitch_And_Queue", () => TestAeroSledLaneSwitching(tempObjects), ref passed, ref failed);
                RunSuite("4_OverdriveBypass_PhaseDash", () => TestOverdrivePhaseDash(tempObjects), ref passed, ref failed);
                RunSuite("5_AeroDeflector_Shield_Forgiveness", () => TestAeroDeflectorShield(tempObjects), ref passed, ref failed);
                RunSuite("6_AeroSkim_NearMiss_And_PoolReset", () => TestNearMissAndPoolReset(tempObjects), ref passed, ref failed);
                RunSuite("7_BallastCrate_Telegraph_And_Decal", () => TestBallastCrateTelegraphAndDecal(tempObjects), ref passed, ref failed);
                RunSuite("8_ClearSurge_1000m_Milestones", () => TestClearSurgeMilestones(tempObjects), ref passed, ref failed);
                RunSuite("9_ScoreTracker_PlayerPrefs_HubContract", TestScoreTrackerAndPlayerPrefs, ref passed, ref failed);
                RunSuite("10_PoolManager_ZeroExpansion_Reset", () => TestPoolManagerZeroExpansion(tempObjects), ref passed, ref failed);
                RunSuite("11_Static_Architecture_Audit", TestStaticArchitectureAudit, ref passed, ref failed);
                RunSuite("12_Sweeper_BlastGate_ClutchNearMiss_CrateFeedback", () => TestSweeperBlastGateClutchAndCrateFeedback(tempObjects), ref passed, ref failed);
            }
            finally
            {
                CleanupTempObjects(tempObjects);
                RestorePrefs(backup);
                Time.timeScale = originalTimeScale;
                AudioListener.pause = originalAudioPause;
            }

            return failed;
        }

        private static void RunSuite(string suiteName, Action suiteAction, ref int passed, ref int failed)
        {
            try
            {
                suiteAction();
                passed++;
                Debug.Log($"[Stage2Test] PASS | {suiteName}");
            }
            catch (Exception ex)
            {
                failed++;
                Debug.LogError($"[Stage2Test] FAIL | {suiteName} | {ex.Message}\n{ex.StackTrace}");
            }
        }

        // ------------------------------------------------------------------ Suite 1

        private static void TestGenerator12000Iterations()
        {
            int[] seeds = { 101, 2026, 7777, 98765 };
            float[] tierDistances = { 50f, 450f, 1100f, 1950f };

            int totalWaves = 0;
            bool sawTier1Gate = false;
            bool sawTier2Sweeper = false;
            bool sawTier3Combo = false;

            for (int s = 0; s < seeds.Length; s++)
            {
                ObstaclePatternGenerator gen = new ObstaclePatternGenerator(seeds[s]);

                for (int i = 0; i < 3000; i++)
                {
                    float dist = tierDistances[i % tierDistances.Length];
                    int prevSafe = gen.PreviousSafeLane;
                    ObstacleWaveSpec wave = gen.NextWave(dist, isClearSurgeActive: false);
                    totalWaves++;

                    Assert(
                        ObstaclePatternGenerator.ValidateWaveInvariant(
                            in wave,
                            prevSafe,
                            ObstaclePatternGenerator.DefaultSwitchDuration,
                            out string reason),
                        $"Wave invalid di seed={seeds[s]} iter={i} dist={dist}: {reason}");

                    if (dist < 300f)
                    {
                        Assert(Mathf.Approximately(wave.SpawnIntervalSeconds, 1.2f), "Interval Tier 0 harus 1.2s.");
                        Assert(!wave.HasBlastGate && !wave.HasSweeper, "Tier 0 hanya boleh BallastCrate.");
                    }
                    else if (dist < 800f)
                    {
                        Assert(Mathf.Approximately(wave.SpawnIntervalSeconds, 0.9f), "Interval Tier 1 harus 0.9s.");
                        Assert(!wave.HasSweeper, "Tier 1 belum boleh memunculkan Sweeper.");
                        if (wave.HasBlastGate) sawTier1Gate = true;
                    }
                    else if (dist < 1500f)
                    {
                        Assert(Mathf.Approximately(wave.SpawnIntervalSeconds, 0.65f), "Interval Tier 2 harus 0.65s.");
                        if (wave.HasSweeper) sawTier2Sweeper = true;
                    }
                    else
                    {
                        Assert(Mathf.Approximately(wave.SpawnIntervalSeconds, 0.45f), "Interval Tier 3 harus 0.45s.");
                        if (wave.HasBlastGate && wave.BlockedCount >= 2) sawTier3Combo = true;
                    }
                }
            }

            Assert(totalWaves >= 12000, $"Total gelombang uji harus >= 12000, aktual={totalWaves}.");
            Assert(sawTier1Gate, "Tier 1 harus menghasilkan HydraulicBlastGate.");
            Assert(sawTier2Sweeper, "Tier 2 harus menghasilkan MotorizedRailSweeper.");
            Assert(sawTier3Combo, "Tier 3 harus menghasilkan kombinasi multi-lajur.");

            // Mode Clear Surge: 0 rintangan + urutan melengkung 0 -> 1 -> 2 -> 1 -> 0
            ObstaclePatternGenerator surgeGen = new ObstaclePatternGenerator(42);
            int[] expectedCurve = { 0, 1, 2, 1, 0, 1, 2, 1 };
            for (int i = 0; i < expectedCurve.Length; i++)
            {
                int prevSafe = surgeGen.PreviousSafeLane;
                ObstacleWaveSpec surgeWave = surgeGen.NextWave(1050f, isClearSurgeActive: true);
                Assert(
                    ObstaclePatternGenerator.ValidateWaveInvariant(
                        in surgeWave,
                        prevSafe,
                        ObstaclePatternGenerator.DefaultSwitchDuration,
                        out string reason),
                    $"Gelombang Clear Surge invalid: {reason}");
                Assert(surgeWave.IsClearSurgeWave, "IsClearSurgeWave harus true.");
                Assert(surgeWave.BlockedLaneMask == 0, "Clear Surge harus 0 rintangan.");
                Assert(surgeWave.SuggestedPickupLane == expectedCurve[i],
                    $"Urutan beacon Clear Surge step {i} harus {expectedCurve[i]}, aktual {surgeWave.SuggestedPickupLane}.");
            }
        }

        // ------------------------------------------------------------------ Suite 2

        private static void TestStateMachine(List<GameObject> tempObjects)
        {
            GameObject root = CreateTempGo("Test_StateMachine", tempObjects);
            AlpineProvingGroundManager manager = root.AddComponent<AlpineProvingGroundManager>();
            InMemoryScoreStorage memStorage = new InMemoryScoreStorage();
            manager.ConfigureScoreStorage(memStorage);

            GameObject panel = CreateTempGo("GameOverPanel", tempObjects);
            Text scoreText = CreateTempGo("ScoreText", tempObjects).AddComponent<Text>();
            Text finalText = CreateTempGo("FinalScoreText", tempObjects).AddComponent<Text>();
            manager.ConfigureUiReferences(scoreText, finalText, panel);
            manager.ResetRunState(123);

            // Ready
            Assert(manager.CurrentState == GameRunState.Ready, "State awal harus Ready.");
            manager.TickGameplay(2.0f);
            Assert(Mathf.Approximately(manager.CurrentSpeed, 15f), "Kecepatan harus beku saat Ready.");
            Assert(Mathf.Approximately(manager.DistanceMeters, 0f), "Jarak harus beku saat Ready.");

            // Playing + akselerasi 15 -> 40 m/s
            manager.BeginRun();
            Assert(manager.CurrentState == GameRunState.Playing, "State setelah BeginRun harus Playing.");
            for (int i = 0; i < 100; i++)
            {
                manager.TickGameplay(0.1f); // 10 detik: 15 + 0.5*10 = 20 m/s
            }
            Assert(Mathf.Abs(manager.CurrentSpeed - 20f) < 0.001f, $"Kecepatan di t=10s harus 20 m/s, aktual={manager.CurrentSpeed}.");
            Assert(manager.DistanceMeters > 170f, "Jarak harus bertambah selama Playing.");

            // Paused
            float frozenSpeed = manager.CurrentSpeed;
            float frozenDist = manager.DistanceMeters;
            manager.SetPaused(true);
            Assert(manager.CurrentState == GameRunState.Paused, "State harus Paused.");
            manager.TickGameplay(5.0f);
            Assert(Mathf.Approximately(manager.CurrentSpeed, frozenSpeed), "Kecepatan harus beku saat Paused.");
            Assert(Mathf.Approximately(manager.DistanceMeters, frozenDist), "Jarak harus beku saat Paused.");

            // Resume -> cap maxSpeed 40 m/s
            manager.SetPaused(false);
            Assert(manager.CurrentState == GameRunState.Playing, "State harus kembali Playing.");
            for (int i = 0; i < 600; i++)
            {
                manager.TickGameplay(0.1f);
            }
            Assert(Mathf.Approximately(manager.CurrentSpeed, 40f), $"Kecepatan maksimum harus clamp ke 40 m/s, aktual={manager.CurrentSpeed}.");
            Assert(Mathf.Approximately(manager.NormalizedSpeed, 1f), "NormalizedSpeed harus 1.0 di maxSpeed.");

            // GameOver -> hit-stop 80 ms + jeda panel 0.5 s
            manager.TriggerGameOver();
            Assert(manager.CurrentState == GameRunState.GameOver && manager.IsGameOver, "State harus GameOver.");
            Assert(manager.IsInHitStop, "Harus masuk hit-stop 80 ms saat kalah.");
            Assert(Mathf.Approximately(Time.timeScale, 0f), "Time.timeScale harus 0 selama hit-stop.");
            Assert(!manager.IsGameOverPanelVisible && !panel.activeSelf, "Panel kalah tidak boleh langsung tampil sebelum 0.5 dtk.");

            float distAtCrash = manager.DistanceMeters;
            manager.TickGameplay(1.0f);
            Assert(Mathf.Approximately(manager.DistanceMeters, distAtCrash), "Jarak harus beku saat GameOver.");

            manager.TickUnscaled(0.09f);
            Assert(!manager.IsInHitStop, "Hit-stop harus selesai setelah > 80 ms.");
            Assert(Mathf.Approximately(Time.timeScale, 1f), "Time.timeScale harus pulih ke 1 setelah hit-stop.");
            Assert(!manager.IsGameOverPanelVisible && !panel.activeSelf, "Panel kalah masih harus tersembunyi sebelum 0.5 dtk.");

            manager.TickUnscaled(0.45f); // total 0.54s
            Assert(manager.IsGameOverPanelVisible && panel.activeSelf, "Panel kalah harus muncul setelah jeda 0.5 dtk.");

            // Restart
            manager.RestartGame();
            Assert(manager.CurrentState == GameRunState.Ready && !manager.IsGameOver, "Restart harus kembali ke Ready.");
            Assert(Mathf.Approximately(manager.CurrentSpeed, 15f), "Restart harus mereset kecepatan ke 15 m/s.");
            Assert(Mathf.Approximately(manager.DistanceMeters, 0f), "Restart harus mereset jarak ke 0.");
            Assert(!panel.activeSelf && !manager.IsGameOverPanelVisible, "Restart harus menyembunyikan panel kalah.");
        }

        // ------------------------------------------------------------------ Suite 3

        private static void TestAeroSledLaneSwitching(List<GameObject> tempObjects)
        {
            GameObject sledGo = CreateTempGo("Test_AeroSled", tempObjects);
            AeroSledController sled = sledGo.AddComponent<AeroSledController>();
            sled.ResetState();

            Assert(sled.CurrentLane == 1, "Sled harus mulai di lajur tengah (1).");
            Assert(Mathf.Approximately(sled.transform.position.x, 0f), "Posisi awal X harus 0 m.");
            Assert(Mathf.Approximately(sled.CurrentBankAngle, 0f), "Bank angle awal harus 0.");

            // Clamp di ujung kiri
            Assert(sled.RequestLaneSwitch(-1), "Switch ke lajur 0 harus diterima.");
            Assert(sled.IsSwitching && sled.TargetLane == 0, "TargetLane harus 0.");

            sled.TickController(0.06f);
            Assert(sled.transform.position.x < 0f && sled.transform.position.x > -3.0f, "Sled harus berada di tengah tween menuju -3.0 m.");
            Assert(Mathf.Abs(sled.CurrentBankAngle) > 1f, "Bank angle harus non-nol saat berpindah lajur.");

            // Uji 1-input queue (isi 2 kali -> hanya slot terakhir yang disimpan dan dieksekusi sekali)
            sled.RequestLaneSwitch(-1); // di-overwrite oleh antrean berikutnya
            sled.RequestLaneSwitch(1);  // kembali ke lajur 1 setelah tiba di 0
            Assert(sled.QueuedDirection == 1, "Hanya 1 input antrean yang disimpan.");

            sled.TickController(0.07f); // total 0.13s >= 0.12s -> tiba di lajur 0 & langsung mulai antrean ke 1
            Assert(sled.CurrentLane == 0, "Sled harus tiba di lajur 0 sebelum mengeksekusi antrean.");
            Assert(sled.IsSwitching && sled.TargetLane == 1, "Antrean 1 input harus langsung dieksekusi ke lajur 1.");

            sled.TickController(0.13f);
            Assert(!sled.IsSwitching && sled.CurrentLane == 1, "Sled harus selesai di lajur 1.");
            Assert(Mathf.Approximately(sled.transform.position.x, 0f), "Posisi X lajur 1 harus 0 m.");
            Assert(Mathf.Approximately(sled.CurrentBankAngle, 0f), "Bank angle harus kembali ke 0 saat stabil.");

            // Clamp di lajur 0 dan lajur 2
            sled.RequestLaneSwitch(-1);
            sled.TickController(0.15f);
            Assert(sled.CurrentLane == 0 && Mathf.Approximately(sled.transform.position.x, -3.0f), "Lajur 0 harus di X=-3.0 m.");
            Assert(!sled.RequestLaneSwitch(-1), "Tidak boleh keluar dari batas lajur kiri (<0).");

            sled.RequestLaneSwitch(1);
            sled.TickController(0.15f);
            sled.RequestLaneSwitch(1);
            sled.TickController(0.15f);
            Assert(sled.CurrentLane == 2 && Mathf.Approximately(sled.transform.position.x, 3.0f), "Lajur 2 harus di X=+3.0 m.");
            Assert(!sled.RequestLaneSwitch(1), "Tidak boleh keluar dari batas lajur kanan (>2).");
        }

        // ------------------------------------------------------------------ Suite 4

        private static void TestOverdrivePhaseDash(List<GameObject> tempObjects)
        {
            GameObject root = CreateTempGo("Test_Dash_Manager", tempObjects);
            AlpineProvingGroundManager manager = root.AddComponent<AlpineProvingGroundManager>();
            manager.ConfigureScoreStorage(new InMemoryScoreStorage());

            GameObject sledGo = CreateTempGo("Test_Dash_Sled", tempObjects);
            AeroSledController sled = sledGo.AddComponent<AeroSledController>();
            manager.BindGameplayComponents(sled, null);
            manager.ResetRunState(1);
            manager.BeginRun();

            GameObject gateGo = CreateTempGo("Test_BlastGate", tempObjects);
            HydraulicBlastGateObstacle gate = gateGo.AddComponent<HydraulicBlastGateObstacle>();
            gate.Configure(1, 1, 3.0f);

            sled.GrantShield();
            manager.RegisterNearMiss(); // x1 -> x2
            manager.RegisterNearMiss(); // x2 -> x3
            Assert(manager.ScoreTracker.StreakMultiplier == 3, "Streak harus x3 sebelum Dash.");

            Assert(sled.TryActivateDash(), "Aktivasi Dash pertama harus berhasil.");
            Assert(sled.IsDashActive, "IsDashActive harus true.");
            Assert(Mathf.Approximately(sled.DashDuration, 2.0f), "Durasi Dash harus 2.0 dtk.");
            Assert(Mathf.Approximately(sled.DashCooldownDuration, 5.0f), "Cooldown Dash harus 5.0 dtk.");
            Assert(Mathf.Approximately(sled.DashRemainingSeconds, 2.0f), "Sisa durasi Dash awal harus 2.0 dtk.");
            Assert(Mathf.Approximately(sled.DashCooldownRemainingSeconds, 5.0f), "Cooldown Dash awal harus 5.0 dtk.");
            Assert(Mathf.Approximately(sled.DashIntensity, 0.45f), "Ignition kick awal DashIntensity harus 0.45.");
            Assert(!sled.TryActivateDash(), "Dash kedua harus ditolak selama aktif/cooldown.");

            bool fatal = sled.HandleObstacleHit(gate);
            Assert(!fatal, "Dash harus menembus HydraulicBlastGate tanpa Game Over.");
            Assert(sled.HasShield, "Dash tidak boleh menghabiskan Aero-Deflector Shield.");
            Assert(manager.ScoreTracker.StreakMultiplier == 3, "Dash menembus rintangan tidak boleh mereset streak.");
            Assert(!manager.IsGameOver, "Manager tidak boleh GameOver saat Dash menembus gate.");

            // Fase puncak (0.25 dtk > 0.20 dtk ramp-up): lonjakan CurrentSpeed nyata, lunge Z, cooldown belum turun
            sled.TickController(0.25f);
            manager.TickGameplay(0.25f);
            Assert(sled.IsDashActive && manager.IsDashBoosting, "NOS harus aktif di fase puncak.");
            Assert(Mathf.Approximately(sled.DashIntensity, 1.0f), $"DashIntensity puncak harus 1.0, aktual={sled.DashIntensity}.");
            Assert(sled.transform.position.z >= 0.59f && sled.transform.position.z <= 0.61f,
                $"Forward lunge Z saat puncak NOS harus ~0.60 m, aktual={sled.transform.position.z}.");
            Assert(manager.CurrentSpeed >= manager.BaseRunSpeed + 9.9f,
                $"Kecepatan aktual saat NOS harus melonjak >= BaseRunSpeed + 10 m/s, aktual={manager.CurrentSpeed} vs base={manager.BaseRunSpeed}.");
            Assert(Mathf.Approximately(sled.DashCooldownRemainingSeconds, 5.0f),
                "Cooldown tidak boleh berkurang selama NOS masih aktif.");

            // Pindah lajur lebih sigap selama NOS (0.09 dtk)
            Assert(sled.RequestLaneSwitch(1), "Switch lajur ke kanan harus diterima.");
            sled.TickController(0.09f);
            manager.TickGameplay(0.09f);
            Assert(!sled.IsSwitching && sled.CurrentLane == 2, "Pindah lajur saat NOS harus selesai dalam 0.09 dtk.");

            // Fase ease-out (t = 0.25 + 0.09 + 1.41 = 1.75 dtk -> sisa 0.25 dtk <= 0.45 dtk)
            sled.TickController(1.41f);
            manager.TickGameplay(1.41f);
            Assert(sled.IsDashActive && sled.DashIntensity > 0f && sled.DashIntensity < 1f,
                $"DashIntensity pada fase ease-out harus berada di (0, 1), aktual={sled.DashIntensity}.");

            // Akhir NOS (t = 2.00 dtk): kecepatan & Z kembali normal, recovery grace 0.35 dtk aktif
            sled.TickController(0.25f);
            manager.TickGameplay(0.25f);
            Assert(!sled.IsDashActive && !manager.IsDashBoosting, "Dash harus berakhir setelah 2.0 dtk.");
            Assert(Mathf.Approximately(sled.DashIntensity, 0f), "DashIntensity harus 0 setelah berakhir.");
            Assert(Mathf.Approximately(sled.transform.position.z, 0f), "Posisi Z sled harus kembali ke 0 setelah NOS selesai.");
            Assert(Mathf.Approximately(manager.CurrentSpeed, manager.BaseRunSpeed),
                $"CurrentSpeed harus kembali ke BaseRunSpeed setelah NOS selesai, aktual={manager.CurrentSpeed} vs base={manager.BaseRunSpeed}.");
            Assert(sled.IsGraceInvulnerable && sled.IsInvulnerable, "Recovery grace 0.35 dtk pasca-NOS harus aktif.");
            Assert(!sled.HandleObstacleHit(gate) && sled.HasShield, "Recovery grace pasca-NOS harus melindungi sled tanpa menghabiskan shield.");
            Assert(!sled.TryActivateDash(), "Dash harus tetap ditolak selama cooldown.");

            // Setelah 0.40 dtk (> 0.35 dtk grace), grace habis, cooldown tersisa ~4.60 dtk
            sled.TickController(0.40f);
            Assert(!sled.IsGraceInvulnerable && !sled.IsInvulnerable, "Recovery grace harus berakhir setelah > 0.35 dtk.");
            Assert(!sled.TryActivateDash(), "Dash harus tetap ditolak selama sisa cooldown 5.0 dtk.");

            // Sisa cooldown 4.65 dtk (total pasca-NOS = 5.05 dtk > 5.0 dtk)
            sled.TickController(4.65f);
            Assert(sled.CanActivateDash && sled.TryActivateDash(), "Dash harus bisa diaktifkan kembali setelah siklus penuh 2.0 + 5.0 = 7.0 dtk.");
        }

        // ------------------------------------------------------------------ Suite 5

        private static void TestAeroDeflectorShield(List<GameObject> tempObjects)
        {
            GameObject root = CreateTempGo("Test_Shield_Manager", tempObjects);
            AlpineProvingGroundManager manager = root.AddComponent<AlpineProvingGroundManager>();
            manager.ConfigureScoreStorage(new InMemoryScoreStorage());
            manager.ResetRunState(2);
            manager.BeginRun();

            GameObject sledGo = CreateTempGo("Test_Shield_Sled", tempObjects);
            AeroSledController sled = sledGo.AddComponent<AeroSledController>();
            sled.BindManager(manager);
            sled.ResetState();

            Assert(sled.GrantShield() && sled.HasShield, "Pickup shield pertama harus aktif.");
            Assert(!sled.GrantShield(), "Shield tidak boleh stack > 1.");
            Assert(manager.ScoreTracker.BonusPoints == 50, "Pickup shield kedua harus memberi bonus poin (+50).");

            manager.RegisterNearMiss(); // x2
            manager.RegisterNearMiss(); // x3

            HydraulicBlastGateObstacle obs1 = CreateTempGo("Obs1", tempObjects).AddComponent<HydraulicBlastGateObstacle>();
            obs1.Configure(1, 1, 3.0f);
            HydraulicBlastGateObstacle obs2 = CreateTempGo("Obs2", tempObjects).AddComponent<HydraulicBlastGateObstacle>();
            obs2.Configure(1, 1, 3.0f);
            HydraulicBlastGateObstacle obs3 = CreateTempGo("Obs3", tempObjects).AddComponent<HydraulicBlastGateObstacle>();
            obs3.Configure(1, 1, 3.0f);

            // Tabrakan 1 diserap perisai
            bool fatal1 = sled.HandleObstacleHit(obs1);
            Assert(!fatal1, "Tabrakan pertama harus diserap Aero-Deflector Shield.");
            Assert(!sled.HasShield, "Shield harus habis setelah menyerap 1 benturan.");
            Assert(sled.IsGraceInvulnerable, "Grace period kebal 0.8 dtk harus aktif.");
            Assert(!obs1.IsHazardActive && obs1.WasDeactivatedByShield, "Rintangan penabrak harus dinonaktifkan oleh perisai.");
            Assert(manager.ScoreTracker.StreakMultiplier == 1, "Tabrakan yang diserap perisai harus mereset streak ke x1.");

            // Tabrakan 2 masih dalam 0.8 dtk grace period
            sled.TickController(0.3f);
            Assert(sled.IsGraceInvulnerable, "Masih dalam grace period pada t=0.3 dtk.");
            Assert(!sled.HandleObstacleHit(obs2), "Tabrakan kedua dalam grace period 0.8 dtk harus tetap aman.");

            // Tabrakan 3 setelah > 0.8 dtk grace period -> Game Over
            sled.TickController(0.6f);
            Assert(!sled.IsGraceInvulnerable, "Grace period harus berakhir setelah > 0.8 dtk.");
            bool fatal3 = sled.HandleObstacleHit(obs3);
            Assert(fatal3 && manager.IsGameOver, "Tabrakan setelah grace period berakhir harus memicu Game Over.");
        }

        // ------------------------------------------------------------------ Suite 6

        private static void TestNearMissAndPoolReset(List<GameObject> tempObjects)
        {
            GameObject root = CreateTempGo("Test_NearMiss_Manager", tempObjects);
            AlpineProvingGroundManager manager = root.AddComponent<AlpineProvingGroundManager>();
            manager.ConfigureScoreStorage(new InMemoryScoreStorage());
            manager.ResetRunState(3);
            manager.BeginRun();

            GameObject sledGo = CreateTempGo("Test_NearMiss_Sled", tempObjects);
            AeroSledController sled = sledGo.AddComponent<AeroSledController>();
            sled.BindManager(manager);
            sled.ResetState(); // Lajur 1 (X = 0)

            PoolManager pool = CreateTempGo("Test_NearMiss_Pool", tempObjects).AddComponent<PoolManager>();
            GameObject cratePrefab = CreateTempGo("CratePrefab", tempObjects);
            cratePrefab.AddComponent<BallastCrateObstacle>();
            cratePrefab.SetActive(false);
            pool.Prewarm(PoolKey.BallastCrate, cratePrefab, 4);

            GameObject c1Go = pool.Spawn(PoolKey.BallastCrate, new Vector3(-3f, 0.75f, 0.5f), Quaternion.identity);
            BallastCrateObstacle c1 = c1Go.GetComponent<BallastCrateObstacle>();
            c1.Configure(0, 3.0f);
            c1.TickObstacle(0.85f, 0f); // mendarat & hazard aktif

            Assert(sled.EvaluateNearMiss(c1), "Near-miss pertama di lajur sebelah harus terhitung.");
            Assert(c1.NearMissAwarded, "NearMissAwarded harus true setelah dihitung.");
            Assert(manager.ScoreTracker.StreakMultiplier == 2, "Streak harus naik x1 -> x2.");
            Assert(manager.ScoreTracker.BonusPoints == 50, "Bonus poin near-miss pertama (+25 * 2 = 50).");
            Assert(!sled.EvaluateNearMiss(c1), "Rintangan sama tidak boleh dihitung ganda.");

            // Naikkan ke x3, x4, lalu pastikan clamp di x4
            int[] expectedTotalBonus = { 125, 225, 325 };
            int[] expectedMultipliers = { 3, 4, 4 };
            for (int i = 0; i < 3; i++)
            {
                GameObject cnGo = pool.Spawn(PoolKey.BallastCrate, new Vector3(-3f, 0.75f, 0.5f), Quaternion.identity);
                BallastCrateObstacle cn = cnGo.GetComponent<BallastCrateObstacle>();
                cn.Configure(0, 3.0f);
                cn.TickObstacle(0.85f, 0f);
                Assert(sled.EvaluateNearMiss(cn), $"Near-miss ke-{i + 2} harus berhasil.");
                Assert(manager.ScoreTracker.StreakMultiplier == expectedMultipliers[i],
                    $"Multiplier harus {expectedMultipliers[i]}, aktual {manager.ScoreTracker.StreakMultiplier}.");
                Assert(manager.ScoreTracker.BonusPoints == expectedTotalBonus[i],
                    $"BonusPoints harus {expectedTotalBonus[i]}, aktual {manager.ScoreTracker.BonusPoints}.");
            }

            // Return ke pool lalu respawn -> NearMissAwarded harus kembali false
            pool.Return(PoolKey.BallastCrate, c1Go);
            GameObject respawnedGo = pool.Spawn(PoolKey.BallastCrate, new Vector3(-3f, 0.75f, 0.5f), Quaternion.identity);
            BallastCrateObstacle respawned = respawnedGo.GetComponent<BallastCrateObstacle>();
            Assert(!respawned.NearMissAwarded, "NearMissAwarded wajib direset false saat respawn dari PoolManager.");
        }

        // ------------------------------------------------------------------ Suite 7

        private static void TestBallastCrateTelegraphAndDecal(List<GameObject> tempObjects)
        {
            PoolManager pool = CreateTempGo("Test_Decal_Pool", tempObjects).AddComponent<PoolManager>();

            GameObject decalPrefab = CreateTempGo("DecalPrefab", tempObjects);
            GameObject shadowObj = CreateTempGo("Shadow", tempObjects);
            shadowObj.transform.SetParent(decalPrefab.transform, false);
            GameObject crossObj = CreateTempGo("Cross", tempObjects);
            crossObj.transform.SetParent(decalPrefab.transform, false);
            GroundDecalTelegraph decalProto = decalPrefab.AddComponent<GroundDecalTelegraph>();
            decalProto.SetVisualTransforms(shadowObj.transform, crossObj.transform);
            decalPrefab.SetActive(false);

            GameObject cratePrefab = CreateTempGo("CratePrefab", tempObjects);
            cratePrefab.AddComponent<BallastCrateObstacle>();
            cratePrefab.SetActive(false);

            pool.Prewarm(PoolKey.GroundDecal, decalPrefab, 2);
            pool.Prewarm(PoolKey.BallastCrate, cratePrefab, 2);

            GameObject decalGo = pool.Spawn(PoolKey.GroundDecal, new Vector3(0f, 0.02f, 40f), Quaternion.identity);
            GroundDecalTelegraph decal = decalGo.GetComponent<GroundDecalTelegraph>();
            GameObject crateGo = pool.Spawn(PoolKey.BallastCrate, new Vector3(0f, 16f, 40f), Quaternion.identity);
            BallastCrateObstacle crate = crateGo.GetComponent<BallastCrateObstacle>();

            crate.Configure(1, 3.0f, decal, pool);

            Assert(Mathf.Approximately(decal.transform.position.y, 0.02f), "Decal harus berada pada Y = 0.02f.");
            Assert(decal.GetComponent("Projector") == null, "Decal tidak boleh menggunakan komponen Projector.");
            Assert(!crate.IsHazardActive && !crate.HasLanded, "Crate harus non-hazard saat masih jatuh.");

            float prevScale = decal.CurrentShadowScale;
            for (int i = 0; i < 3; i++)
            {
                crate.TickObstacle(0.2f, 15f); // 0.2, 0.4, 0.6 s
                Assert(!crate.HasLanded && !crate.IsHazardActive, $"Crate harus non-hazard sebelum 0.8 dtk (step {i}).");
                Assert(decal.CurrentShadowScale > prevScale, "Skala bayangan decal harus membesar monoton.");
                Assert(Mathf.Approximately(decal.transform.position.y, 0.02f), "Y decal harus tetap 0.02f selama bergerak.");
                prevScale = decal.CurrentShadowScale;
            }

            crate.TickObstacle(0.25f, 15f); // 0.85 s >= 0.8 s
            Assert(crate.HasLanded && crate.IsHazardActive, "Crate harus mendarat dan aktif hazard setelah >= 0.8 dtk.");
            Assert(crate.ActiveDecal == null, "Decal harus dilepas setelah crate mendarat.");
            Assert(!decalGo.activeSelf && pool.GetPooledCount(PoolKey.GroundDecal) == 2, "Decal harus dikembalikan ke PoolManager.");
        }

        // ------------------------------------------------------------------ Suite 8

        private static void TestClearSurgeMilestones(List<GameObject> tempObjects)
        {
            GameObject root = CreateTempGo("Test_Surge_Root", tempObjects);
            AlpineProvingGroundManager manager = root.AddComponent<AlpineProvingGroundManager>();
            manager.ConfigureScoreStorage(new InMemoryScoreStorage());

            PoolManager pool = root.AddComponent<PoolManager>();
            PrewarmAllGameplayPools(pool, tempObjects);

            AeroSledController sled = CreateTempGo("Test_Surge_Sled", tempObjects).AddComponent<AeroSledController>();
            ProvingGroundSpawner spawner = root.AddComponent<ProvingGroundSpawner>();

            manager.BindGameplayComponents(sled, spawner, pool);
            manager.ResetRunState(88);
            manager.BeginRun();

            int beaconsSpawned = 0;
            manager.ClearSurge.OnSurgeBeaconDue += _ => beaconsSpawned++;

            // Lewati warmup awal tanpa meninggalkan rintangan aktif, lalu capai 1000 m
            manager.AddBonusDistance(1000f);
            manager.TickGameplay(0.05f);

            Assert(manager.ClearSurge.IsSurgeActive, "Clear Surge harus aktif tepat mencapai 1.000 m.");
            Assert(manager.ClearSurge.StageIndex == 1, "StageIndex harus naik ke 1 pada 1.000 m.");
            Assert(Mathf.Approximately(manager.ClearSurge.NextMilestoneMeters, 2000f), "Milestone berikutnya harus 2.000 m.");

            // Simulasikan 29 langkah (4.35 dtk -> total 4.40 dtk < 4.5 dtk) selama Clear Surge aktif
            int obstaclesBefore = spawner.ActiveObstacleCount;
            for (int i = 0; i < 29; i++)
            {
                manager.TickGameplay(0.15f);
            }

            Assert(manager.ClearSurge.IsSurgeActive, "Clear Surge harus masih aktif sebelum 4.5 dtk penuh.");
            Assert(spawner.ActiveObstacleCount <= obstaclesBefore, "Tidak boleh ada rintangan baru muncul selama Clear Surge.");
            Assert(beaconsSpawned >= 8, $"Clear Surge harus memunculkan deretan melengkung beacon (>=8), aktual={beaconsSpawned}.");

            // Akhiri sisa durasi Clear Surge
            manager.TickGameplay(0.15f);
            Assert(!manager.ClearSurge.IsSurgeActive, "Clear Surge harus berakhir setelah durasi 4.5 dtk.");

            // Setelah Clear Surge selesai, rintangan kembali muncul normal
            for (int i = 0; i < 20; i++)
            {
                manager.TickGameplay(0.15f);
            }
            Assert(spawner.ActiveObstacleCount > 0, "Rintangan harus kembali spawn setelah Clear Surge selesai.");

            // Milestone 2000 m
            manager.AddBonusDistance(1000f);
            manager.TickGameplay(0.05f);
            Assert(manager.ClearSurge.IsSurgeActive && manager.ClearSurge.StageIndex == 2, "Milestone 2.000 m harus memicu StageIndex 2.");
        }

        // ------------------------------------------------------------------ Suite 9

        private static void TestScoreTrackerAndPlayerPrefs()
        {
            ClearScorePrefs();

            ScoreTracker tracker = new ScoreTracker(new PlayerPrefsScoreStorage(), HubScoreSyncMode.BestDistanceMeters);
            tracker.AdvanceDistance(20f, 10f); // 200 m
            tracker.RecordBeaconCollected();     // +50 (x1)
            tracker.RecordNearMiss();            // streak -> x2, +50

            Assert(tracker.TotalScore == 300, $"TotalScore harus FloorToInt(200) + 100 = 300, aktual={tracker.TotalScore}.");

            bool isNewBest = tracker.CommitRecords();
            Assert(isNewBest, "Rekor pertama harus dianggap rekor baru.");
            Assert(PlayerPrefs.GetInt(ScoreTracker.BestScoreKey, 0) == 300, "AlpineProvingGround.BestScore harus 300.");
            Assert(Mathf.Approximately(PlayerPrefs.GetFloat(ScoreTracker.BestDistanceKey, 0f), 200f), "AlpineProvingGround.BestDistance harus 200.");
            Assert(Mathf.Approximately(MultiverseScores.Load(ScoreTracker.GameFolder, 0f), 200f),
                "Multiverse.AlpineProvingGround.BestScore (Hub) harus konsisten 200 m.");

            // Run kedua skor lebih rendah -> tidak boleh menimpa rekor lebih tinggi
            tracker.ResetRun();
            tracker.AdvanceDistance(10f, 5f); // 50 m
            bool secondIsNew = tracker.CommitRecords();
            Assert(!secondIsNew, "Skor lebih rendah tidak boleh mencatat rekor baru.");
            Assert(PlayerPrefs.GetInt(ScoreTracker.BestScoreKey, 0) == 300, "BestScore lama tidak boleh tertimpa skor lebih rendah.");
            Assert(Mathf.Approximately(PlayerPrefs.GetFloat(ScoreTracker.BestDistanceKey, 0f), 200f), "BestDistance lama tidak boleh tertimpa.");
            Assert(Mathf.Approximately(MultiverseScores.Load(ScoreTracker.GameFolder, 0f), 200f), "Rekor Hub tidak boleh tertimpa.");
        }

        // ------------------------------------------------------------------ Suite 10

        private static void TestPoolManagerZeroExpansion(List<GameObject> tempObjects)
        {
            PoolManager pool = CreateTempGo("Test_PoolManager", tempObjects).AddComponent<PoolManager>();

            GameObject cratePrefab = CreateTempGo("Pool_Crate", tempObjects);
            cratePrefab.AddComponent<BallastCrateObstacle>();
            cratePrefab.SetActive(false);

            GameObject decalPrefab = CreateTempGo("Pool_Decal", tempObjects);
            decalPrefab.AddComponent<GroundDecalTelegraph>();
            decalPrefab.SetActive(false);

            GameObject beaconPrefab = CreateTempGo("Pool_Beacon", tempObjects);
            beaconPrefab.AddComponent<TelemetryBeaconPickup>();
            beaconPrefab.SetActive(false);

            pool.Prewarm(PoolKey.BallastCrate, cratePrefab, 10);
            pool.Prewarm(PoolKey.GroundDecal, decalPrefab, 10);
            pool.Prewarm(PoolKey.TelemetryBeacon, beaconPrefab, 15);
            pool.ResetMetrics();

            for (int cycle = 0; cycle < 220; cycle++)
            {
                GameObject c = pool.Spawn(PoolKey.BallastCrate, Vector3.zero, Quaternion.identity);
                GameObject d = pool.Spawn(PoolKey.GroundDecal, new Vector3(0f, 0.02f, 0f), Quaternion.identity);
                GameObject b = pool.Spawn(PoolKey.TelemetryBeacon, Vector3.one, Quaternion.identity);

                Assert(c != null && d != null && b != null, "Spawn dari pool prewarm tidak boleh null.");
                c.GetComponent<BallastCrateObstacle>().MarkNearMissAwarded();
                b.GetComponent<TelemetryBeaconPickup>().TryCollect();

                pool.Return(PoolKey.BallastCrate, c);
                pool.Return(PoolKey.GroundDecal, d);
                pool.Return(PoolKey.TelemetryBeacon, b);
            }

            Assert(pool.RuntimeExpansionCount == 0, $"RuntimeExpansionCount harus 0, aktual={pool.RuntimeExpansionCount}.");
            Assert(pool.ActiveCount == 0, $"ActiveCount harus 0 setelah dikembalikan semua, aktual={pool.ActiveCount}.");

            for (int i = 0; i < 5; i++)
            {
                pool.Spawn(PoolKey.BallastCrate, Vector3.zero, Quaternion.identity);
            }

            Assert(pool.ActiveCount == 5, "ActiveCount harus 5 sebelum ReturnAllActive.");
            pool.ReturnAllActive();
            Assert(pool.ActiveCount == 0, "ActiveCount harus 0 setelah ReturnAllActive.");
            Assert(pool.GetPooledCount(PoolKey.BallastCrate) == 10, "Pooled count BallastCrate harus kembali 10.");
            Assert(pool.GetPooledCount(PoolKey.GroundDecal) == 10, "Pooled count GroundDecal harus kembali 10.");
            Assert(pool.GetPooledCount(PoolKey.TelemetryBeacon) == 15, "Pooled count TelemetryBeacon harus kembali 15.");
        }

        // ------------------------------------------------------------------ Suite 11

        private static void TestStaticArchitectureAudit()
        {
            string[] forbiddenTokens =
            {
                "UnityEngine.InputSystem",
                "InputSystem",
                "PostProcessing",
                "TMPro",
                "System.Linq",
                "Projector",
                "GameObject.Find",
                "FindObjectOfType"
            };

            string[] runtimeFiles = Directory.GetFiles(ScriptsDir, "*.cs", SearchOption.AllDirectories);
            Assert(runtimeFiles.Length >= 15, $"Minimal 15 skrip runtime diharapkan, ditemukan {runtimeFiles.Length}.");

            foreach (string file in runtimeFiles)
            {
                string fileName = Path.GetFileNameWithoutExtension(file);
                string content = File.ReadAllText(file);

                Assert(content.Contains("namespace Multiverse.Games.AlpineProvingGround"),
                    $"Namespace salah di '{file}'.");

                AuditMonoBehaviourRule(file, fileName, content);

                for (int t = 0; t < forbiddenTokens.Length; t++)
                {
                    Assert(!content.Contains(forbiddenTokens[t]),
                        $"API/token terlarang '{forbiddenTokens[t]}' ditemukan di '{file}'.");
                }
            }

            string[] editorFiles = Directory.GetFiles(EditorDir, "*.cs", SearchOption.AllDirectories);
            Assert(editorFiles.Length >= 1, "Minimal 1 skrip Editor harus ada.");
            foreach (string file in editorFiles)
            {
                string fileName = Path.GetFileNameWithoutExtension(file);
                string content = File.ReadAllText(file);

                Assert(content.Contains("namespace Multiverse.Games.AlpineProvingGround.EditorTools"),
                    $"Namespace Editor salah di '{file}'.");
                Assert(!Regex.IsMatch(content, @"namespace\s+Multiverse\.Games\.AlpineProvingGround\.Editor\b"),
                    $"Namespace '.Editor' membayangi UnityEditor.Editor di '{file}'.");

                AuditMonoBehaviourRule(file, fileName, content);
            }

            // Kompatibilitas refleksi Sprint1SceneBuilder & stub Sprint 1
            Type mgrType = typeof(AlpineProvingGroundManager);
            BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

            AssertField(mgrType, "scoreText", typeof(Text), flags);
            AssertField(mgrType, "finalScoreText", typeof(Text), flags);
            AssertField(mgrType, "gameOverPanel", typeof(GameObject), flags);
            AssertField(mgrType, "baseSpeed", typeof(float), flags);
            AssertField(mgrType, "maxSpeed", typeof(float), flags);
            AssertField(mgrType, "accelerationRate", typeof(float), flags);

            Assert(mgrType.GetProperty("CurrentSpeed") != null, "Properti CurrentSpeed wajib ada.");
            Assert(mgrType.GetProperty("DistanceMeters") != null, "Properti DistanceMeters wajib ada.");
            Assert(mgrType.GetProperty("IsGameOver") != null, "Properti IsGameOver wajib ada.");
            Assert(mgrType.GetMethod("AddBonusDistance", new[] { typeof(float) }) != null, "Method AddBonusDistance(float) wajib ada.");
            Assert(mgrType.GetMethod("TriggerGameOver", Type.EmptyTypes) != null, "Method TriggerGameOver() wajib ada.");
            Assert(mgrType.GetMethod("RestartGame", Type.EmptyTypes) != null, "Method RestartGame() wajib ada.");

            Assert(typeof(AlpineLanePlayer) != null, "Stub AlpineLanePlayer harus tetap ada.");
            Assert(typeof(AlpineObstacle) != null, "Stub AlpineObstacle harus tetap ada.");
            Assert(typeof(AlpineObstacleSpawner) != null, "Stub AlpineObstacleSpawner harus tetap ada.");
            Assert(typeof(AlpinePickup) != null, "Stub AlpinePickup harus tetap ada.");
            Assert(typeof(AlpineScroller) != null, "Stub AlpineScroller harus tetap ada.");
        }

        // ------------------------------------------------------------------ Suite 12

        private static void TestSweeperBlastGateClutchAndCrateFeedback(List<GameObject> tempObjects)
        {
            // 1. MotorizedRailSweeper: osilasi sinusoidal ketat di [laneA, laneB] tanpa menyentuh lajur aman 0
            MotorizedRailSweeperObstacle sweeper = CreateTempGo("Test_Sweeper", tempObjects).AddComponent<MotorizedRailSweeperObstacle>();
            sweeper.transform.position = new Vector3(0f, 0.8f, 30f);
            sweeper.Configure(1, 2, 3.0f, 1.5f, 0f);

            bool sawLane1 = false;
            bool sawLane2 = false;
            for (int i = 0; i < 40; i++)
            {
                sweeper.TickObstacle(0.05f, 20f);
                float x = sweeper.transform.position.x;
                Assert(x >= -0.001f && x <= 3.001f, $"Sweeper keluar dari rentang [0, 3]: x={x}.");
                Assert(!sweeper.CoversLane(0), "Sweeper [1,2] tidak boleh pernah menutup lajur aman 0.");
                if (sweeper.CurrentEffectiveLane == 1) sawLane1 = true;
                if (sweeper.CurrentEffectiveLane == 2) sawLane2 = true;
            }
            Assert(sawLane1 && sawLane2, "Sweeper harus berosilasi mengunjungi kedua lajur target (1 dan 2).");
            Assert(sweeper.transform.position.z < 0f, "Sweeper harus bergulir sepanjang -Z.");

            // 2. HydraulicBlastGate: 2 lajur (1 dan 2), X di tengah 1.5 m, lajur 0 aman
            HydraulicBlastGateObstacle gate = CreateTempGo("Test_Gate2Lane", tempObjects).AddComponent<HydraulicBlastGateObstacle>();
            gate.Configure(1, 2, 3.0f);
            Assert(Mathf.Approximately(gate.transform.position.x, 1.5f), $"Gate 2-lajur [1..2] harus berpusat di X=1.5 m, aktual={gate.transform.position.x}.");
            Assert(!gate.CoversLane(0) && gate.CoversLane(1) && gate.CoversLane(2), "Gate [1..2] harus menutup lajur 1 & 2 saja.");

            // 3. Clutch-dodge Near-Miss saat keluar dari jalur bahaya mendekati impak
            GameObject root = CreateTempGo("Test_Clutch_Root", tempObjects);
            AlpineProvingGroundManager manager = root.AddComponent<AlpineProvingGroundManager>();
            manager.ConfigureScoreStorage(new InMemoryScoreStorage());
            PoolManager pool = root.AddComponent<PoolManager>();
            PrewarmAllGameplayPools(pool, tempObjects);
            AeroSledController sled = CreateTempGo("Test_Clutch_Sled", tempObjects).AddComponent<AeroSledController>();
            ProvingGroundSpawner spawner = root.AddComponent<ProvingGroundSpawner>();
            manager.BindGameplayComponents(sled, spawner, pool);
            manager.ResetRunState(7);
            manager.BeginRun();

            HydraulicBlastGateObstacle centerGate = CreateTempGo("Test_CenterGate", tempObjects).AddComponent<HydraulicBlastGateObstacle>();
            centerGate.transform.position = new Vector3(0f, 1f, 0.4f);
            centerGate.Configure(1, 1, 3.0f);

            // Pemain mulai di lajur 1, mulai pindah ke lajur 0, pada progress 75% (0.09s) sudah keluar dari bahaya
            sled.RequestLaneSwitch(-1);
            sled.TickController(0.09f);
            Assert(sled.IsSwitching && sled.TargetLane == 0, "Sled harus masih dalam transisi ke lajur 0.");
            Assert(sled.EvaluateNearMiss(centerGate), "Clutch-dodge saat keluar dari jalur bahaya harus menghitung Aero-Skim near-miss.");
            Assert(manager.ScoreTracker.StreakMultiplier == 2, "Streak harus naik ke x2 dari clutch-dodge.");

            // 4. BallastCrate landing event meneruskan ImpactFeedbackKind.CrateLanded via ProvingGroundSpawner
            int crateLandedCount = 0;
            manager.OnImpactFeedback += kind =>
            {
                if (kind == ImpactFeedbackKind.CrateLanded) crateLandedCount++;
            };

            // Simulasikan ~2.5 detik di Tier 0 (warmup 0.6s + spawn + jatuh 0.8s)
            for (int i = 0; i < 50; i++)
            {
                manager.TickGameplay(0.05f);
            }
            Assert(crateLandedCount > 0, "Pendaratan BallastCrate harus meneruskan sinyal ImpactFeedbackKind.CrateLanded ke manager.");
        }

        private static void AuditMonoBehaviourRule(string file, string fileName, string content)
        {
            MatchCollection matches = Regex.Matches(
                content,
                @"\bclass\s+([A-Za-z_][A-Za-z0-9_]*)\s*:\s*([^{]+)");

            int mbCount = 0;
            foreach (Match m in matches)
            {
                string className = m.Groups[1].Value;
                string baseList = m.Groups[2].Value;
                if (Regex.IsMatch(baseList, @"\b(MonoBehaviour|ObstacleBase)\b"))
                {
                    mbCount++;
                    Assert(className == fileName,
                        $"Aturan 1-MonoBehaviour-per-file dilanggar di '{file}': kelas '{className}' != nama file '{fileName}'.");
                }
            }

            Assert(mbCount <= 1, $"Lebih dari 1 MonoBehaviour ditemukan di '{file}' ({mbCount}).");
        }

        private static void AssertField(Type type, string fieldName, Type expectedType, BindingFlags flags)
        {
            FieldInfo fi = type.GetField(fieldName, flags);
            Assert(fi != null, $"Field '{fieldName}' hilang dari {type.Name}.");
            Assert(fi.FieldType == expectedType, $"Tipe field '{fieldName}' harus {expectedType.Name}, aktual {fi.FieldType.Name}.");
        }

        // ------------------------------------------------------------------ Helpers

        private static void PrewarmAllGameplayPools(PoolManager pool, List<GameObject> tempObjects)
        {
            GameObject cratePrefab = CreateTempGo("P_Crate", tempObjects);
            cratePrefab.AddComponent<BallastCrateObstacle>();
            cratePrefab.SetActive(false);

            GameObject gatePrefab = CreateTempGo("P_Gate", tempObjects);
            gatePrefab.AddComponent<HydraulicBlastGateObstacle>();
            gatePrefab.SetActive(false);

            GameObject sweeperPrefab = CreateTempGo("P_Sweeper", tempObjects);
            sweeperPrefab.AddComponent<MotorizedRailSweeperObstacle>();
            sweeperPrefab.SetActive(false);

            GameObject decalPrefab = CreateTempGo("P_Decal", tempObjects);
            decalPrefab.AddComponent<GroundDecalTelegraph>();
            decalPrefab.SetActive(false);

            GameObject beaconPrefab = CreateTempGo("P_Beacon", tempObjects);
            beaconPrefab.AddComponent<TelemetryBeaconPickup>();
            beaconPrefab.SetActive(false);

            GameObject shieldPrefab = CreateTempGo("P_Shield", tempObjects);
            shieldPrefab.AddComponent<AeroDeflectorPickup>();
            shieldPrefab.SetActive(false);

            pool.Prewarm(PoolKey.BallastCrate, cratePrefab, 16);
            pool.Prewarm(PoolKey.HydraulicBlastGate, gatePrefab, 12);
            pool.Prewarm(PoolKey.MotorizedRailSweeper, sweeperPrefab, 8);
            pool.Prewarm(PoolKey.GroundDecal, decalPrefab, 16);
            pool.Prewarm(PoolKey.TelemetryBeacon, beaconPrefab, 24);
            pool.Prewarm(PoolKey.AeroDeflectorPickup, shieldPrefab, 4);
        }

        private static GameObject CreateTempGo(string name, List<GameObject> tempObjects)
        {
            GameObject go = new GameObject(name);
            tempObjects.Add(go);
            return go;
        }

        private static void CleanupTempObjects(List<GameObject> tempObjects)
        {
            for (int i = tempObjects.Count - 1; i >= 0; i--)
            {
                if (tempObjects[i] != null)
                {
                    Object.DestroyImmediate(tempObjects[i]);
                }
            }

            tempObjects.Clear();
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

        private sealed class InMemoryScoreStorage : IScoreStorage
        {
            private readonly Dictionary<string, int> ints = new Dictionary<string, int>();
            private readonly Dictionary<string, float> floats = new Dictionary<string, float>();

            public bool HasKey(string key) => ints.ContainsKey(key) || floats.ContainsKey(key);
            public int GetInt(string key, int defaultValue) => ints.TryGetValue(key, out int v) ? v : defaultValue;
            public void SetInt(string key, int value) => ints[key] = value;
            public float GetFloat(string key, float defaultValue) => floats.TryGetValue(key, out float v) ? v : defaultValue;
            public void SetFloat(string key, float value) => floats[key] = value;

            public void SubmitHubScore(string gameFolder, float value)
            {
                string key = "Hub." + gameFolder;
                if (!floats.TryGetValue(key, out float existing) || value > existing)
                {
                    floats[key] = value;
                }
            }

            public float LoadHubScore(string gameFolder, float fallback = 0f)
            {
                string key = "Hub." + gameFolder;
                return floats.TryGetValue(key, out float v) ? v : fallback;
            }

            public void Save() { }
        }
    }
}
