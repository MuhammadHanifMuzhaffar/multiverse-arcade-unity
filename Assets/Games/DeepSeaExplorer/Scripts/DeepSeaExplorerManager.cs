using Multiverse.Hub;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Multiverse.Games.DeepSeaExplorer
{
    public enum GameState
    {
        Ready,
        Diving,
        Paused,
        Failed
    }

    // [ISI] Pengendali utama alur game, state (Ready/Diving/Paused/Failed), statistik kapal, skor, dan rekor PlayerPrefs.
    // [INPUT -> OUTPUT] Input keyboard (Esc/Enter/R) + posisi Y kapal + panggilan item/rintangan -> mengupdate UI Slider/Text, panel state, Time.timeScale, dan PlayerPrefs.
    // [BISA DIUBAH] maxHull, maxOxygen, maxBattery, baseOxygenDepletionRate, depthOxygenPenaltyPer100m, batteryDepletionRate, sonarBatteryCost (mengatur tingkat kesulitan/balancing).
    public class DeepSeaExplorerManager : MonoBehaviour
    {
        public const string GameFolder = "DeepSeaExplorer";
        private const string BestDepthKey = "DeepSeaExplorer.BestDepth";
        private const string BestScoreKey = "DeepSeaExplorer.BestScore";

        [Header("Referensi Kapal Selam")]
        [SerializeField] private Transform submarineTransform;

        [Header("Statistik Kapal Selam")]
        [SerializeField] private float maxHull = 100f;
        [SerializeField] private float maxOxygen = 100f;
        [SerializeField] private float maxBattery = 100f;

        [Header("Laju Konsumsi")]
        [SerializeField] private float baseOxygenDepletionRate = 2.5f;
        [SerializeField] private float depthOxygenPenaltyPer100m = 0.5f;
        [SerializeField] private float batteryDepletionRate = 1.5f;
        [SerializeField] private float sonarBatteryCost = 15f;

        [Header("UI Referensi")]
        [SerializeField] private Slider hullSlider;
        [SerializeField] private Slider oxygenSlider;
        [SerializeField] private Slider batterySlider;
        [SerializeField] private Text depthText;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text bestRecordText;
        [SerializeField] private Text failureReasonText;
        [SerializeField] private GameObject readyPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject emergencyPanel;

        private float currentHull;
        private float currentOxygen;
        private float currentBattery;
        private float startY;
        private float depthMeters;
        private float maxDepth;
        private int treasureScore;

        private int lastDisplayedDepth = -1;
        private int lastDisplayedScore = -1;
        private int cachedBestDepth;
        private int cachedBestScore;

        public GameState CurrentState { get; private set; } = GameState.Ready;
        public bool IsMissionFailed => CurrentState == GameState.Failed;
        public bool IsDiving => CurrentState == GameState.Diving;

        public float CurrentHull => currentHull;
        public float MaxHull => maxHull;
        public float HullRatio => maxHull > 0f ? currentHull / maxHull : 0f;

        public float CurrentOxygen => currentOxygen;
        public float MaxOxygen => maxOxygen;
        public float OxygenRatio => maxOxygen > 0f ? currentOxygen / maxOxygen : 0f;

        public float CurrentBattery => currentBattery;
        public float MaxBattery => maxBattery;
        public float BatteryRatio => maxBattery > 0f ? currentBattery / maxBattery : 0f;

        public float DepthMeters => depthMeters;
        public float MaxDepthMeters => maxDepth;
        public int CurrentScore => Mathf.FloorToInt(maxDepth) + treasureScore;
        public int BestDepth => PlayerPrefs.GetInt(BestDepthKey, 0);
        public int BestScore => PlayerPrefs.GetInt(BestScoreKey, 0);
        public Slider OxygenSlider => oxygenSlider;
        public Slider BatterySlider => batterySlider;

        private void Awake()
        {
            if (submarineTransform == null)
            {
                SubmarineController sub = FindObjectOfType<SubmarineController>();
                if (sub != null) submarineTransform = sub.transform;
            }
        }

        // [ISI] Inisialisasi awal seluruh statistik kapal, posisi startY, status UI, dan pembacaan rekor lama saat scene dimulai.
        // [INPUT -> OUTPUT] Nilai Inspector & PlayerPrefs -> mengatur state awal Ready, mengisi slider/teks HUD, serta menyembunyikan panel Pause/Failed.
        // [BISA DIUBAH] maxHull, maxOxygen, maxBattery di Inspector (mengubah kapasitas awal masing-masing bar).
        private void Start()
        {
            ResetTimeAndAudio();

            currentHull = maxHull;
            currentOxygen = maxOxygen;
            currentBattery = maxBattery;

            startY = submarineTransform != null ? submarineTransform.position.y : 0f;
            depthMeters = 0f;
            maxDepth = 0f;
            treasureScore = 0;

            lastDisplayedDepth = -1;
            lastDisplayedScore = -1;
            cachedBestDepth = BestDepth;
            cachedBestScore = BestScore;
            if (cachedBestDepth > 0) MultiverseScores.Submit(GameFolder, cachedBestDepth);
            CurrentState = GameState.Ready;

            SetPanelActive(readyPanel, true);
            SetPanelActive(pausePanel, false);
            SetPanelActive(emergencyPanel, false);

            UpdateVitalsUI();
            UpdateDepthAndScoreUI();
            UpdateBestRecordText();
        }

        // [ISI] Loop per-frame untuk kontrol Pause (Esc), Restart saat gagal (Enter/R), serta pembaruan kedalaman dan konsumsi vital saat Diving.
        // [INPUT -> OUTPUT] Keyboard Esc/Enter/R + posisi kapal -> memanggil Pause/Resume/Restart atau menguras O2/Baterai dan memicu Failed jika O2 habis.
        // [BISA DIUBAH] Tombol KeyCode di kondisi if jika ingin mengganti shortcut Pause/Restart.
        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (CurrentState == GameState.Diving)
                {
                    PauseGame();
                    return;
                }
                if (CurrentState == GameState.Paused)
                {
                    ResumeGame();
                    return;
                }
            }

            if (CurrentState == GameState.Failed)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.R))
                {
                    RestartGame();
                }
                return;
            }

            if (CurrentState != GameState.Diving) return;

            UpdateDepth();
            DepleteVitals(Time.deltaTime);
            UpdateVitalsUI();
            UpdateDepthAndScoreUI();

            if (currentOxygen <= 0f)
            {
                TriggerMissionFailed("Oksigen habis di kedalaman laut.");
            }
        }

        private void OnDestroy()
        {
            ResetTimeAndAudio();
        }

        // [ISI] Mengelola transisi state game: mulai menyelam, jeda (Pause), lanjut (Resume), dan muat ulang scene (Restart).
        // [INPUT -> OUTPUT] Panggilan dari SubmarineController / tombol UI / keyboard -> mengubah CurrentState, Time.timeScale, AudioListener.pause, dan visibilitas panel UI.
        // [BISA DIUBAH] Panel UI yang dihubungkan di Inspector (readyPanel, pausePanel).
        public void StartDive()
        {
            if (CurrentState != GameState.Ready) return;

            CurrentState = GameState.Diving;
            SetPanelActive(readyPanel, false);
        }

        public void PauseGame()
        {
            if (CurrentState != GameState.Diving) return;

            CurrentState = GameState.Paused;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            SetPanelActive(pausePanel, true);
        }

        public void ResumeGame()
        {
            if (CurrentState != GameState.Paused) return;

            ResetTimeAndAudio();
            CurrentState = GameState.Diving;
            SetPanelActive(pausePanel, false);
        }

        public void RestartGame()
        {
            ResetTimeAndAudio();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        // [ISI] API publik untuk interaksi kapal selam: pemakaian baterai Sonar, penambahan item (O2/Baterai/Hull/Skor), dan pengurangan Hull saat tabrakan.
        // [INPUT -> OUTPUT] Panggilan dari SubmarineController/CollectibleItem/HazardObstacle -> mengubah nilai statistik, UI bar/skor, atau memicu Failed saat Hull <= 0.
        // [BISA DIUBAH] sonarBatteryCost (biaya baterai per ping Sonar) di Inspector.
        public bool TryUseSonar()
        {
            if (CurrentState != GameState.Diving || currentBattery < sonarBatteryCost) return false;

            currentBattery = Mathf.Max(0f, currentBattery - sonarBatteryCost);
            UpdateVitalsUI();
            return true;
        }

        public void CollectOxygenTank(float amount)
        {
            if (CurrentState != GameState.Diving) return;

            currentOxygen = Mathf.Min(maxOxygen, currentOxygen + Mathf.Max(0f, amount));
            UpdateVitalsUI();
        }

        public void CollectBatteryPack(float amount)
        {
            if (CurrentState != GameState.Diving) return;

            currentBattery = Mathf.Min(maxBattery, currentBattery + Mathf.Max(0f, amount));
            UpdateVitalsUI();
        }

        public void CollectRepairKit(float amount)
        {
            if (CurrentState != GameState.Diving) return;

            currentHull = Mathf.Min(maxHull, currentHull + Mathf.Max(0f, amount));
            UpdateVitalsUI();
        }

        public void AddTreasure(int points)
        {
            if (CurrentState != GameState.Diving) return;

            treasureScore += Mathf.Max(0, points);
            UpdateDepthAndScoreUI();
            SaveRecordsIfBeaten();
        }

        public void TakeHullDamage(float damage)
        {
            if (CurrentState != GameState.Diving) return;

            currentHull = Mathf.Max(0f, currentHull - Mathf.Max(0f, damage));
            UpdateVitalsUI();

            if (currentHull <= 0f)
            {
                TriggerMissionFailed("Lambung kapal hancur akibat benturan.");
            }
        }

        public void HitObstacle(float damage) => TakeHullDamage(damage);

        // [ISI] Menghitung kedalaman meter dari posisi Y kapal dan mengurangi O2 serta Baterai tiap detik sesuai kedalaman.
        // [INPUT -> OUTPUT] submarineTransform.position.y & Time.deltaTime -> memperbarui depthMeters, maxDepth, currentOxygen, dan currentBattery.
        // [BISA DIUBAH] baseOxygenDepletionRate (laju O2 dasar), depthOxygenPenaltyPer100m (penalti tekanan per 100m), batteryDepletionRate (laju baterai).
        private void UpdateDepth()
        {
            if (submarineTransform == null) return;

            depthMeters = Mathf.Max(0f, startY - submarineTransform.position.y);
            if (depthMeters > maxDepth)
            {
                maxDepth = depthMeters;
                SaveRecordsIfBeaten();
            }
        }

        private void DepleteVitals(float deltaTime)
        {
            float oxygenRate = baseOxygenDepletionRate + (depthMeters / 100f) * depthOxygenPenaltyPer100m;
            currentOxygen = Mathf.Max(0f, currentOxygen - oxygenRate * deltaTime);
            currentBattery = Mathf.Max(0f, currentBattery - batteryDepletionRate * deltaTime);
        }

        // [ISI] Memperbarui slider vital serta mengoptimasi update teks kedalaman/skor hanya ketika nilai bulatnya berubah.
        // [INPUT -> OUTPUT] Nilai currentHull/Oxygen/Battery, depthMeters, CurrentScore -> mengisi value Slider dan Text HUD tanpa alokasi string tiap frame.
        // [BISA DIUBAH] Format string tampilan pada depthText.text dan scoreText.text.
        private void UpdateVitalsUI()
        {
            if (hullSlider != null) hullSlider.value = HullRatio;
            if (oxygenSlider != null) oxygenSlider.value = OxygenRatio;
            if (batterySlider != null) batterySlider.value = BatteryRatio;
        }

        private void UpdateDepthAndScoreUI()
        {
            int depthInt = Mathf.FloorToInt(depthMeters);
            if (depthInt != lastDisplayedDepth)
            {
                lastDisplayedDepth = depthInt;
                if (depthText != null) depthText.text = $"Depth: {depthInt}m";
            }

            int scoreInt = CurrentScore;
            if (scoreInt != lastDisplayedScore)
            {
                lastDisplayedScore = scoreInt;
                if (scoreText != null) scoreText.text = $"Score: {scoreInt}";
            }
        }

        // [ISI] Mengakhiri misi saat O2/Hull habis, menyimpan rekor kedalaman & skor baru ke PlayerPrefs, dan menampilkan panel Game Over.
        // [INPUT -> OUTPUT] Kondisi gagal + maxDepth/CurrentScore -> memutar audio Game Over, menulis PlayerPrefs.Save(), serta menampilkan emergencyPanel & bestRecordText.
        // [BISA DIUBAH] Format string bestRecordText.text atau pesan failureReasonText.
        private void TriggerMissionFailed(string reason)
        {
            if (CurrentState == GameState.Failed) return;

            ResetTimeAndAudio();
            CurrentState = GameState.Failed;
            DeepSeaAudioManager.Instance?.PlayGameOver();
            SaveRecordsIfBeaten();

            SetPanelActive(pausePanel, false);
            SetPanelActive(emergencyPanel, true);

            if (failureReasonText != null) failureReasonText.text = reason;
            UpdateBestRecordText();
        }

        private void SaveRecordsIfBeaten()
        {
            int achievedDepth = Mathf.FloorToInt(maxDepth);
            int achievedScore = CurrentScore;
            bool dirty = false;

            if (achievedDepth > cachedBestDepth)
            {
                cachedBestDepth = achievedDepth;
                PlayerPrefs.SetInt(BestDepthKey, cachedBestDepth);
                dirty = true;
            }

            if (achievedScore > cachedBestScore)
            {
                cachedBestScore = achievedScore;
                PlayerPrefs.SetInt(BestScoreKey, cachedBestScore);
                dirty = true;
            }

            if (dirty)
            {
                PlayerPrefs.Save();
                UpdateBestRecordText();
            }
            if (cachedBestDepth > 0) MultiverseScores.Submit(GameFolder, cachedBestDepth);
        }

        private void UpdateBestRecordText()
        {
            if (bestRecordText != null)
            {
                bestRecordText.text = $"BEST: {cachedBestDepth}m | {cachedBestScore}";
            }
        }

        private static void ResetTimeAndAudio()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        private static void SetPanelActive(GameObject panel, bool active)
        {
            if (panel != null) panel.SetActive(active);
        }
    }
}
