using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Multiverse.Games.SkyGlider
{
    public enum GameState
    {
        Ready,
        Playing,
        Paused,
        GameOver
    }

    /// <summary>
    /// Game Manager utama Sky Glider: mengelola state game, ketinggian, rekor PlayerPrefs,
    /// pause/resume, batas jatuh di bawah kamera, serta tampilan HUD & panel.
    /// </summary>
    public class SkyGliderManager : MonoBehaviour
    {
        private const string BestAltitudeKey = "SkyGlider.BestAltitude";

        [Header("Referensi Gameplay")]
        [SerializeField] private GliderController glider;
        [SerializeField] private CameraFollowUp cameraFollow;
        [SerializeField] private SkyGliderAudio audioManager;
        [SerializeField] private float fallMarginBelowCamera = 0.25f;

        [Header("HUD (1920x1080)")]
        [SerializeField] private Text altitudeText;
        [SerializeField] private Text recordText;
        [SerializeField] private Image glideMeterFill;
        [SerializeField] private GameObject readyHintObject;

        [Header("Panel Pause & Game Over")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private Text gameOverAltitudeText;
        [SerializeField] private Text gameOverBestText;
        [SerializeField] private GameObject newRecordBadge;

        private GameState currentState = GameState.Ready;
        private float startY;
        private float highestAltitude;
        private int savedBestAltitude;
        private int lastDisplayedAlt = -1;
        private int lastDisplayedBest = -1;

        public GameState State => currentState;
        public bool IsGameOver => currentState == GameState.GameOver;

        /// <summary>
        /// Menormalkan timeScale/audio, membaca rekor PlayerPrefs, dan masuk ke state Ready.
        /// </summary>
        private void Start()
        {
            // Pastikan waktu dan audio tidak dalam kondisi pause sisa sesi sebelumnya
            Time.timeScale = 1f;
            AudioListener.pause = false;

            startY = glider != null ? glider.transform.position.y : 0f;
            highestAltitude = 0f;
            // Baca rekor tersimpan memakai key ber-prefix "SkyGlider." agar tidak bentrok dengan game lain
            savedBestAltitude = PlayerPrefs.GetInt(BestAltitudeKey, 0);

            if (savedBestAltitude > 0) Multiverse.Hub.MultiverseScores.Submit("SkyGlider", savedBestAltitude);

            currentState = GameState.Ready;
            if (glider != null) glider.SetControlsEnabled(true);

            if (readyHintObject != null) readyHintObject.SetActive(true);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (newRecordBadge != null) newRecordBadge.SetActive(false);

            RefreshHudTexts(force: true);
            UpdateGlideBar();
        }

        /// <summary>
        /// Menjalankan logika sesuai state game aktif: Ready, Playing, Paused, atau GameOver.
        /// </summary>
        private void Update()
        {
            if (currentState == GameState.Ready)
            {
                UpdateGlideBar();
                if (CheckFallGameOver()) return;

                // Mulai bermain begitu pemain menekan tombol gerak (A/D/Panah) atau Glide (Space)
                if (Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.01f || Input.GetKeyDown(KeyCode.Space))
                {
                    currentState = GameState.Playing;
                    if (readyHintObject != null) readyHintObject.SetActive(false);
                }
                if (Input.GetKeyDown(KeyCode.Escape)) PauseGame();
                return;
            }

            if (currentState == GameState.Playing)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    PauseGame();
                    return;
                }

                if (glider != null)
                {
                    // Ketinggian hanya bertambah (diukur dari posisi startY)
                    float alt = Mathf.Max(0f, glider.transform.position.y - startY);
                    if (alt > highestAltitude) highestAltitude = alt;

                    if (CheckFallGameOver()) return;
                }

                RefreshHudTexts(force: false);
                UpdateGlideBar();
                return;
            }

            if (currentState == GameState.Paused)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) ResumeGame();
                return;
            }

            if (currentState == GameState.GameOver)
            {
                // Shortcut keyboard Enter atau R untuk langsung restart saat Game Over
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.R))
                {
                    RestartGame();
                }
            }
        }

        /// <summary>
        /// Mengecek apakah glider sudah jatuh melewati tepi bawah kamera untuk memicu Game Over.
        /// </summary>
        private bool CheckFallGameOver()
        {
            if (glider == null) return false;
            float camBottom = cameraFollow != null ? cameraFollow.GetBottomEdgeY() : -5f;
            float effectiveMargin = Mathf.Min(fallMarginBelowCamera, 0.25f);
            if (glider.transform.position.y < camBottom - effectiveMargin)
            {
                TriggerGameOver();
                return true;
            }
            return false;
        }

        /// <summary>
        /// Memperbarui teks HUD hanya saat angka integer meter berubah (menghindari alokasi string tiap frame).
        /// </summary>
        private void RefreshHudTexts(bool force)
        {
            // Hanya ubah properti .text kalau nilai meter berubah (hemat GC / tidak buat string tiap frame)
            int altMeters = Mathf.FloorToInt(highestAltitude);
            int bestMeters = Mathf.Max(savedBestAltitude, altMeters);

            if ((force || altMeters != lastDisplayedAlt) && altitudeText != null)
            {
                lastDisplayedAlt = altMeters;
                altitudeText.text = $"Alt {altMeters} m";
            }

            if ((force || bestMeters != lastDisplayedBest) && recordText != null)
            {
                lastDisplayedBest = bestMeters;
                recordText.text = $"Best {bestMeters} m";
            }
        }

        /// <summary>
        /// Menyesuaikan fillAmount bar glide di kanan atas sesuai sisa energi glide (0..1).
        /// </summary>
        private void UpdateGlideBar()
        {
            if (glideMeterFill != null && glider != null)
            {
                glideMeterFill.fillAmount = glider.GlideRatio;
            }
        }

        /// <summary>
        /// Menjeda permainan (timeScale = 0, audio pause) dan menampilkan Panel Pause.
        /// </summary>
        public void PauseGame()
        {
            if (currentState != GameState.Playing && currentState != GameState.Ready) return;
            currentState = GameState.Paused;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            if (pausePanel != null) pausePanel.SetActive(true);
            if (audioManager != null) audioManager.PlayUiClick();
        }

        /// <summary>
        /// Melanjutkan permainan dan memulihkan timeScale serta audio.
        /// </summary>
        public void ResumeGame()
        {
            if (currentState != GameState.Paused) return;
            currentState = GameState.Playing;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (pausePanel != null) pausePanel.SetActive(false);
            if (audioManager != null) audioManager.PlayUiClick();
        }

        /// <summary>
        /// Memulihkan state global dan memuat ulang scene untuk memulai ronde baru.
        /// </summary>
        public void RestartGame()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (audioManager != null) audioManager.PlayUiClick();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>
        /// Mengakhiri sesi, mematikan kontrol, menyimpan rekor ke PlayerPrefs jika terpecahkan, dan tampilkan Panel Game Over.
        /// </summary>
        public void TriggerGameOver()
        {
            if (currentState == GameState.GameOver) return;

            currentState = GameState.GameOver;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (glider != null) glider.SetControlsEnabled(false);

            int finalAlt = Mathf.FloorToInt(highestAltitude);
            bool isNewRecord = finalAlt > savedBestAltitude;
            if (isNewRecord)
            {
                savedBestAltitude = finalAlt;
                // Simpan permanen ke PlayerPrefs lokal perangkat
                PlayerPrefs.SetInt(BestAltitudeKey, savedBestAltitude);
                PlayerPrefs.Save();
                Multiverse.Hub.MultiverseScores.Submit("SkyGlider", savedBestAltitude);
            }

            RefreshHudTexts(force: true);
            if (audioManager != null) audioManager.PlayGameOver();

            if (gameOverAltitudeText != null) gameOverAltitudeText.text = $"Altitude: {finalAlt} m";
            if (gameOverBestText != null) gameOverBestText.text = $"Best: {savedBestAltitude} m";
            if (newRecordBadge != null) newRecordBadge.SetActive(isNewRecord);
            if (gameOverPanel != null) gameOverPanel.SetActive(true);
        }

        /// <summary>
        /// Pengaman: memastikan timeScale dan AudioListener kembali normal saat scene ditinggalkan.
        /// </summary>
        private void OnDestroy()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }
    }
}