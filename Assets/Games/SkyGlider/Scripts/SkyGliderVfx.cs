using UnityEngine;

namespace Multiverse.Games.SkyGlider
{
    /// <summary>
    /// Mengatur penanda garis rekor di dunia game, partikel jejak glide, dan debu batu rapuh.
    /// </summary>
    public class SkyGliderVfx : MonoBehaviour
    {
        private const string BestAltitudeKey = "SkyGlider.BestAltitude";

        [Header("Referensi")]
        [SerializeField] private GliderController glider;
        [SerializeField] private Transform recordLineTransform;

        [Header("Sistem Partikel")]
        [SerializeField] private ParticleSystem glideTrailParticles;
        [SerializeField] private ParticleSystem fragileBreakParticles;
        [SerializeField] private int fragileBurstCount = 14;

        /// <summary>
        /// Menempatkan garis penanda rekor di ketinggian rekor sebelumnya dan menonaktifkan jejak glide di awal.
        /// </summary>
        private void Start()
        {
            // Tampilkan garis rekor di ketinggian rekor sebelumnya jika >= 3 m
            int savedBest = PlayerPrefs.GetInt(BestAltitudeKey, 0);
            if (recordLineTransform != null)
            {
                if (savedBest >= 3 && glider != null)
                {
                    float startY = glider.transform.position.y;
                    Vector3 pos = recordLineTransform.position;
                    pos.y = startY + savedBest;
                    recordLineTransform.position = pos;
                    recordLineTransform.gameObject.SetActive(true);
                }
                else
                {
                    recordLineTransform.gameObject.SetActive(false);
                }
            }

            // Matikan emisi partikel di awal agar jejak hanya keluar saat tombol glide ditahan
            if (glideTrailParticles != null)
            {
                var emission = glideTrailParticles.emission;
                emission.enabled = false;
            }
        }

        /// <summary>
        /// Berlangganan event pantulan untuk memicu partikel debu batu rapuh.
        /// </summary>
        private void OnEnable()
        {
            if (glider != null) glider.OnPlatformBounced += HandlePlatformBounced;
        }

        /// <summary>
        /// Melepas langganan event saat komponen nonaktif.
        /// </summary>
        private void OnDisable()
        {
            if (glider != null) glider.OnPlatformBounced -= HandlePlatformBounced;
        }

        /// <summary>
        /// Menyalakan emisi partikel jejak angin hanya saat glider aktif meluncur (glide).
        /// </summary>
        private void Update()
        {
            if (glideTrailParticles == null || glider == null) return;

            var emission = glideTrailParticles.emission;
            bool shouldEmit = glider.IsGliding && Time.timeScale > 0f;
            if (emission.enabled != shouldEmit)
            {
                emission.enabled = shouldEmit;
            }
        }

        /// <summary>
        /// Memancarkan burst partikel debu saat glider memijak platform batu rapuh.
        /// </summary>
        private void HandlePlatformBounced(PlatformType type)
        {
            // Pakai Emit() langsung pada 1 ParticleSystem agar tidak Instantiate objek partikel baru tiap batu hancur
            if (type == PlatformType.Fragile && fragileBreakParticles != null && glider != null)
            {
                fragileBreakParticles.transform.position = glider.transform.position + Vector3.down * 0.45f;
                fragileBreakParticles.Emit(fragileBurstCount);
            }
        }
    }
}