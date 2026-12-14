using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Multiverse.Hub;

namespace Multiverse.Games.AlpineProvingGround
{
    /// <summary>
    /// Game Manager utama Alpine Proving Ground.
    /// Mengelola state machine Ready/Playing/Paused/GameOver, kecepatan 15->40 m/s,
    /// integrasi ScoreTracker, ClearSurgeController, AeroSledController, ProvingGroundSpawner,
    /// serta kontrak kompatibilitas penuh dengan Sprint1SceneBuilder dan infrastruktur Hub.
    /// </summary>
    public class AlpineProvingGroundManager : MonoBehaviour
    {
        [Header("Pengaturan Kecepatan & Jarak")]
        [SerializeField] private float baseSpeed = 15f;
        [SerializeField] private float maxSpeed = 40f;
        [SerializeField] private float accelerationRate = 0.5f;
        [SerializeField] private float dashSpeedMultiplier = 1.48f;
        [SerializeField] private float dashMinSpeedBonus = 10f;
        [SerializeField] private float maxBoostedSpeed = 58f;

        [Header("Umpan Balik Game Over")]
        [SerializeField] private float hitStopDuration = 0.08f;
        [SerializeField] private float gameOverPanelDelaySeconds = 0.5f;
        [SerializeField] private HubScoreSyncMode hubScoreSyncMode = HubScoreSyncMode.BestDistanceMeters;

        [Header("UI Referensi (Opsional)")]
        [SerializeField] private Text scoreText;
        [SerializeField] private Text finalScoreText;
        [SerializeField] private GameObject gameOverPanel;

        [Header("Komponen Gameplay (Opsional)")]
        [SerializeField] private AeroSledController aeroSled;
        [SerializeField] private ProvingGroundSpawner spawner;
        [SerializeField] private bool autoStartWithoutCountdown = true;

        [Header("Presentasi Tahap 3 & 4 (Opsional)")]
        [SerializeField] private TrackPoolScroller trackScroller;
        [SerializeField] private AlpineCameraRig cameraRig;
        [SerializeField] private AlpineHudController hudController;
        [SerializeField] private AlpineAudioController audioController;

        private PoolManager cachedPoolManager;

        private ScoreTracker scoreTracker;
        private ClearSurgeController clearSurge;
        private ObstaclePatternGenerator patternGenerator;

        private StartCountdown startCountdown;
        private PauseMenu pauseMenu;
        private bool countdownObservedRunning;

        private GameRunState currentState = GameRunState.Ready;
        private float baseRunSpeed;
        private float currentSpeed;
        private double elapsedPlaySeconds;
        private float hitStopRemaining;
        private float gameOverDelayRemaining;
        private bool gameOverPanelVisible;
        private int displayedScore = -1;
        private int displayedDistance = -1;

        public float BaseRunSpeed => baseRunSpeed;
        public float CurrentSpeed => currentSpeed;
        public bool IsDashBoosting => aeroSled != null && aeroSled.IsDashActive;
        public float DistanceMeters => EnsureCoreInitialized().DistanceMeters;
        public bool IsGameOver => currentState == GameRunState.GameOver;

        public GameRunState CurrentState => currentState;
        public float NormalizedSpeed => maxSpeed > baseSpeed
            ? Mathf.Clamp01((baseRunSpeed - baseSpeed) / (maxSpeed - baseSpeed))
            : 0f;
        public bool IsGameOverPanelVisible => gameOverPanelVisible;
        public bool IsInHitStop => hitStopRemaining > 0f;

        public ScoreTracker ScoreTracker => EnsureCoreInitialized();
        public ClearSurgeController ClearSurge
        {
            get
            {
                EnsureCoreInitialized();
                return clearSurge;
            }
        }

        public ObstaclePatternGenerator PatternGenerator
        {
            get
            {
                EnsureCoreInitialized();
                return patternGenerator;
            }
        }

        public event Action<ImpactFeedbackKind> OnImpactFeedback;
        public event Action<GameRunState> OnStateChanged;

        private void Awake()
        {
            EnsureCoreInitialized();
            TryGetComponent(out startCountdown);
            TryGetComponent(out pauseMenu);
            TryGetComponent(out cachedPoolManager);
            ResetRunState();
        }

        private void Start()
        {
            ResetRunState();

            if ((startCountdown == null || !startCountdown.isActiveAndEnabled) && autoStartWithoutCountdown)
            {
                BeginRun();
            }
        }

        private void Update()
        {
            TickUnscaled(Time.unscaledDeltaTime);

            if (currentState == GameRunState.Playing)
            {
                TickGameplay(Time.deltaTime);
            }
        }

        private void OnDestroy()
        {
            if (clearSurge != null)
            {
                clearSurge.OnSurgeStarted -= HandleSurgeStarted;
                clearSurge.OnSurgeEnded -= HandleSurgeEnded;
            }
        }

        public void ConfigureScoreStorage(IScoreStorage storage)
        {
            scoreTracker = new ScoreTracker(storage, hubScoreSyncMode);
        }

        public void ConfigureUiReferences(Text score, Text finalScore, GameObject overPanel)
        {
            scoreText = score;
            finalScoreText = finalScore;
            gameOverPanel = overPanel;
            displayedScore = -1;
            displayedDistance = -1;
            RefreshScoreText();
        }

        public void BindGameplayComponents(
            AeroSledController sled,
            ProvingGroundSpawner targetSpawner,
            PoolManager targetPool = null)
        {
            aeroSled = sled;
            spawner = targetSpawner;
            if (targetPool != null)
            {
                cachedPoolManager = targetPool;
            }

            if (aeroSled != null)
            {
                aeroSled.BindManager(this);
            }

            if (spawner != null)
            {
                PoolManager resolvedPool = targetPool != null ? targetPool : spawner.GetComponent<PoolManager>();
                if (resolvedPool != null)
                {
                    cachedPoolManager = resolvedPool;
                }
                spawner.Configure(this, aeroSled, resolvedPool);
            }
        }

        public void BindScenePresentation(
            TrackPoolScroller scroller,
            AlpineCameraRig rig,
            AlpineHudController hud,
            PoolManager targetPool = null)
        {
            trackScroller = scroller;
            cameraRig = rig;
            hudController = hud;

            if (targetPool != null)
            {
                cachedPoolManager = targetPool;
            }
            else if (cachedPoolManager == null)
            {
                TryGetComponent(out cachedPoolManager);
            }

            if (trackScroller != null)
            {
                trackScroller.Configure(this, cachedPoolManager);
            }

            if (cameraRig != null)
            {
                cameraRig.Configure(this, aeroSled);
            }

            if (hudController != null)
            {
                hudController.BindRuntime(this, aeroSled);
            }
        }

        public void BindAudioController(AlpineAudioController targetAudio)
        {
            audioController = targetAudio;
            if (audioController != null)
            {
                audioController.BindRuntime(this, aeroSled);
            }
        }

        public void ResetRunState(int? generatorSeed = null)
        {
            EnsureCoreInitialized();

            Time.timeScale = 1f;
            AudioListener.pause = false;

            currentState = GameRunState.Ready;
            baseRunSpeed = baseSpeed;
            currentSpeed = baseSpeed;
            elapsedPlaySeconds = 0d;
            hitStopRemaining = 0f;
            gameOverDelayRemaining = 0f;
            gameOverPanelVisible = false;
            countdownObservedRunning = false;
            displayedScore = -1;
            displayedDistance = -1;

            scoreTracker.HubSyncMode = hubScoreSyncMode;
            scoreTracker.ResetRun();
            clearSurge.Reset();
            patternGenerator.Reset(generatorSeed);

            if (cachedPoolManager == null)
            {
                TryGetComponent(out cachedPoolManager);
            }

            if (cachedPoolManager != null)
            {
                cachedPoolManager.PrewarmConfiguredPools();
            }

            if (aeroSled != null)
            {
                aeroSled.ResetState();
            }

            if (spawner != null)
            {
                spawner.ResetSpawner();
            }

            if (trackScroller != null)
            {
                trackScroller.ResetTrack();
            }

            if (cameraRig != null)
            {
                cameraRig.Configure(this, aeroSled);
                cameraRig.ResetCamera();
            }

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }

            RefreshScoreText();
            if (hudController != null)
            {
                hudController.BindRuntime(this, aeroSled);
            }

            if (audioController != null)
            {
                audioController.BindRuntime(this, aeroSled);
                audioController.TickAudio(0f, Time.unscaledTime);
            }
            OnStateChanged?.Invoke(currentState);
        }

        public void BeginRun()
        {
            if (currentState != GameRunState.Ready) return;

            currentState = GameRunState.Playing;
            OnStateChanged?.Invoke(currentState);
        }

        public void SetPaused(bool paused)
        {
            if (currentState == GameRunState.Ready || currentState == GameRunState.GameOver)
            {
                return;
            }

            GameRunState next = paused ? GameRunState.Paused : GameRunState.Playing;
            if (next == currentState) return;

            currentState = next;
            if (audioController != null)
            {
                audioController.TickAudio(0f, Time.unscaledTime);
            }
            OnStateChanged?.Invoke(currentState);
        }

        public void TickGameplay(float dt)
        {
            if (currentState != GameRunState.Playing || dt <= 0f) return;

            EnsureCoreInitialized();

            elapsedPlaySeconds += dt;
            baseRunSpeed = Mathf.Min(baseSpeed + (float)(accelerationRate * elapsedPlaySeconds), maxSpeed);

            float dashIntensity = aeroSled != null ? aeroSled.DashIntensity : 0f;
            float dashBonus = Mathf.Max(baseRunSpeed * (dashSpeedMultiplier - 1f), dashMinSpeedBonus);
            currentSpeed = Mathf.Min(baseRunSpeed + (dashBonus * dashIntensity), maxBoostedSpeed);

            if (trackScroller != null)
            {
                trackScroller.TickTrack(dt);
            }

            scoreTracker.AdvanceDistance(currentSpeed, dt);
            clearSurge.Tick(dt, scoreTracker.DistanceMeters);

            if (spawner != null)
            {
                spawner.TickSpawner(dt);
            }

            RefreshScoreText();
            if (hudController != null)
            {
                hudController.SyncHud(0f);
            }

            if (audioController != null)
            {
                audioController.TickAudio(dt, Time.unscaledTime);
            }
        }

        public void TickUnscaled(float unscaledDt)
        {
            if (currentState == GameRunState.Ready && startCountdown != null && startCountdown.isActiveAndEnabled)
            {
                if (startCountdown.IsRunning)
                {
                    countdownObservedRunning = true;
                }
                else if (countdownObservedRunning)
                {
                    countdownObservedRunning = false;
                    BeginRun();
                }
            }

            if (pauseMenu != null)
            {
                if (pauseMenu.IsPaused && currentState == GameRunState.Playing)
                {
                    SetPaused(true);
                }
                else if (!pauseMenu.IsPaused && currentState == GameRunState.Paused)
                {
                    SetPaused(false);
                }
            }

            if (hudController != null)
            {
                hudController.SyncHud(unscaledDt);
            }

            if (currentState != GameRunState.GameOver) return;

            if (hitStopRemaining > 0f && unscaledDt > 0f)
            {
                hitStopRemaining = Mathf.Max(0f, hitStopRemaining - unscaledDt);
                if (hitStopRemaining <= 0f && (pauseMenu == null || !pauseMenu.IsPaused))
                {
                    Time.timeScale = 1f;
                }
            }

            if (!gameOverPanelVisible && unscaledDt > 0f)
            {
                gameOverDelayRemaining -= unscaledDt;
                if (gameOverDelayRemaining <= 0f)
                {
                    gameOverDelayRemaining = 0f;
                    gameOverPanelVisible = true;
                    if (gameOverPanel != null)
                    {
                        gameOverPanel.SetActive(true);
                    }
                }
            }

            if (Application.isPlaying)
            {
                bool enterPressed = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
                bool fallbackR = (pauseMenu == null || !pauseMenu.isActiveAndEnabled) && Input.GetKeyDown(KeyCode.R);
                if (enterPressed || fallbackR)
                {
                    RestartGame();
                }
            }
        }

        /// <summary>Bonus jarak dari pickup kompatibel kontrak Sprint 1 (+50 m).</summary>
        public void AddBonusDistance(float meters)
        {
            if (currentState == GameRunState.GameOver || meters <= 0f) return;

            EnsureCoreInitialized().AddBonusDistance(meters);
            RefreshScoreText();
        }

        public void RegisterNearMiss()
        {
            if (currentState == GameRunState.GameOver) return;

            EnsureCoreInitialized().RecordNearMiss();
            NotifyImpactFeedback(ImpactFeedbackKind.NearMiss);
            RefreshScoreText();
        }

        public void RegisterBeaconCollected()
        {
            if (currentState == GameRunState.GameOver) return;

            EnsureCoreInitialized().RecordBeaconCollected();
            NotifyImpactFeedback(ImpactFeedbackKind.BeaconCollected);
            RefreshScoreText();
        }

        public void RegisterShieldCollected()
        {
            if (currentState == GameRunState.GameOver) return;

            NotifyImpactFeedback(ImpactFeedbackKind.ShieldCollected);
        }

        public void ResetStreakFromHit()
        {
            EnsureCoreInitialized().ResetStreak();
        }

        public void NotifyImpactFeedback(ImpactFeedbackKind kind)
        {
            OnImpactFeedback?.Invoke(kind);
        }

        public void TriggerGameOver()
        {
            if (currentState == GameRunState.GameOver) return;

            EnsureCoreInitialized();

            currentState = GameRunState.GameOver;
            OnStateChanged?.Invoke(currentState);

            bool newRecord = scoreTracker.CommitRecords();
            int meters = Mathf.FloorToInt(scoreTracker.DistanceMeters);
            int totalScore = scoreTracker.TotalScore;

            hitStopRemaining = Mathf.Max(0f, hitStopDuration);
            gameOverDelayRemaining = Mathf.Max(0f, gameOverPanelDelaySeconds);
            gameOverPanelVisible = gameOverDelayRemaining <= 0f;

            if (hitStopRemaining > 0f)
            {
                Time.timeScale = 0f;
            }

            if (finalScoreText != null)
            {
                int bestDist = Mathf.FloorToInt(scoreTracker.BestDistance);
                int bestScore = scoreTracker.BestScore;
                finalScoreText.text = newRecord
                    ? $"Jarak: {meters} m | Skor: {totalScore}\nRekor baru!"
                    : $"Jarak: {meters} m | Skor: {totalScore}\nRekor: {bestDist} m ({bestScore} poin)";
            }

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(gameOverPanelVisible);
            }

            if (audioController != null)
            {
                audioController.TickAudio(0f, Time.unscaledTime);
            }

            NotifyImpactFeedback(ImpactFeedbackKind.FatalCrash);
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;

            if (Application.isPlaying)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            else
            {
                ResetRunState();
            }
        }

        private ScoreTracker EnsureCoreInitialized()
        {
            if (scoreTracker == null)
            {
                scoreTracker = new ScoreTracker(null, hubScoreSyncMode);
            }

            if (clearSurge == null)
            {
                clearSurge = new ClearSurgeController();
                clearSurge.OnSurgeStarted += HandleSurgeStarted;
                clearSurge.OnSurgeEnded += HandleSurgeEnded;
            }

            if (patternGenerator == null)
            {
                patternGenerator = new ObstaclePatternGenerator();
            }

            return scoreTracker;
        }

        private void HandleSurgeStarted(int stageIndex)
        {
            NotifyImpactFeedback(ImpactFeedbackKind.ClearSurgeStart);
        }

        private void HandleSurgeEnded(int stageIndex)
        {
            NotifyImpactFeedback(ImpactFeedbackKind.ClearSurgeEnd);
        }

        private void RefreshScoreText()
        {
            if (scoreText == null) return;

            int meters = Mathf.FloorToInt(scoreTracker.DistanceMeters);
            int total = scoreTracker.TotalScore;
            if (meters == displayedDistance && total == displayedScore) return;

            displayedDistance = meters;
            displayedScore = total;
            scoreText.text = $"Distance: {meters}m | Score: {total}";
        }
    }
}
