using UnityEngine;
using UnityEngine.SceneManagement;

namespace Multiverse.Hub
{
    /// <summary>
    /// Kontrak pause antar-game (PRD bagian 4): Esc membuka panel pause, R mengulang scene.
    /// Dipasang satu kali per scene game. Tombol di panel memanggil Resume(), RestartScene(),
    /// dan ReturnToHub.ReturnToMainMenu().
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private GameObject pausePanel;
        [Tooltip("Jika diisi, pause diabaikan saat objek ini aktif (mis. panel game over).")]
        [SerializeField] private GameObject blockWhenActive;

        private bool isPaused;

        public bool IsPaused => isPaused;

        private void Start()
        {
            if (pausePanel != null) pausePanel.SetActive(false);
            isPaused = false;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                RestartScene();
                return;
            }

            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            if (blockWhenActive != null && blockWhenActive.activeSelf) return;

            if (isPaused) Resume();
            else Pause();
        }

        public void Pause()
        {
            isPaused = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (pausePanel != null) pausePanel.SetActive(true);
        }

        public void Resume()
        {
            isPaused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (pausePanel != null) pausePanel.SetActive(false);
        }

        public void RestartScene()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private void OnDestroy()
        {
            // Jaga-jaga jika scene berganti saat masih pause.
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }
    }
}
