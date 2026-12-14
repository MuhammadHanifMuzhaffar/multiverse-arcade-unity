using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Multiverse.Hub
{
    /// <summary>
    /// Hitungan mundur 3-2-1 di awal setiap game (PRD bagian 4), total sekitar 1 detik,
    /// agar pemain tidak kalah di frame pertama. Membekukan Time.timeScale selama hitungan.
    /// </summary>
    public class StartCountdown : MonoBehaviour
    {
        [SerializeField] private Text label;
        [SerializeField] private int steps = 3;
        [SerializeField] private float secondsPerStep = 0.34f;

        private bool running;

        public bool IsRunning => running;

        private void Start()
        {
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            // Tunggu satu frame agar semua Start() lain (yang mereset timeScale ke 1) sudah berjalan.
            yield return null;

            running = true;
            Time.timeScale = 0f;
            if (label != null) label.gameObject.SetActive(true);

            for (int i = steps; i >= 1; i--)
            {
                if (label != null) label.text = i.ToString();
                float t = 0f;
                while (t < secondsPerStep)
                {
                    t += Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            if (label != null) label.gameObject.SetActive(false);
            Time.timeScale = 1f;
            running = false;
        }

        private void OnDestroy()
        {
            if (running) Time.timeScale = 1f;
        }
    }
}
