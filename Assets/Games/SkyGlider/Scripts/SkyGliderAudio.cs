using UnityEngine;

namespace Multiverse.Games.SkyGlider
{
    /// <summary>
    /// Mengelola musik ambient (loop) serta semua SFX Sky Glider.
    /// </summary>
    public class SkyGliderAudio : MonoBehaviour
    {
        [Header("Referensi")]
        [SerializeField] private GliderController glider;

        [Header("Musik & SFX (.ogg)")]
        [SerializeField] private AudioClip ambientMusic;
        [SerializeField] private AudioClip sfxBounce;
        [SerializeField] private AudioClip sfxBounceSuper;
        [SerializeField] private AudioClip sfxPlatformBreak;
        [SerializeField] private AudioClip sfxGlideLoop;
        [SerializeField] private AudioClip sfxUpdraft;
        [SerializeField] private AudioClip sfxFallGameOver;
        [SerializeField] private AudioClip sfxUiClick;

        [Header("Volume")]
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.35f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.8f;

        private AudioSource musicSource;
        private AudioSource glideSource;
        private AudioSource sfxSource;
        private AudioSource uiSource;

        /// <summary>
        /// Membuat 4 AudioSource terpisah (musik, loop glide, SFX, dan klik UI yang tetap bunyi saat pause).
        /// </summary>
        private void Awake()
        {
            // uiSource memakai ignoreListenerPause = true agar klik tombol Pause tetap berbunyi saat AudioListener.pause = true
            musicSource = CreateSource("MusicSource", true, musicVolume, false);
            glideSource = CreateSource("GlideLoopSource", true, sfxVolume * 0.55f, false);
            sfxSource = CreateSource("SfxSource", false, sfxVolume, false);
            uiSource = CreateSource("UiSfxSource", false, sfxVolume * 0.85f, true);

            if (ambientMusic != null)
            {
                musicSource.clip = ambientMusic;
                musicSource.Play();
            }

            if (sfxGlideLoop != null)
            {
                glideSource.clip = sfxGlideLoop;
            }
        }

        /// <summary>
        /// Berlangganan event pantulan & updraft dari GliderController.
        /// </summary>
        private void OnEnable()
        {
            if (glider != null)
            {
                glider.OnPlatformBounced += HandlePlatformBounced;
                glider.OnUpdraftTriggered += HandleUpdraft;
            }
        }

        /// <summary>
        /// Melepas langganan event agar tidak terjadi memory leak saat objek nonaktif.
        /// </summary>
        private void OnDisable()
        {
            if (glider != null)
            {
                glider.OnPlatformBounced -= HandlePlatformBounced;
                glider.OnUpdraftTriggered -= HandleUpdraft;
            }
        }

        /// <summary>
        /// Menyalakan atau menghentikan suara angin loop secara otomatis mengikuti status glide.
        /// </summary>
        private void Update()
        {
            if (glideSource == null || sfxGlideLoop == null) return;

            // Putar suara angin glide hanya selama IsGliding aktif dan game tidak sedang pause
            bool shouldPlayGlide = glider != null && glider.IsGliding && Time.timeScale > 0f;
            if (shouldPlayGlide && !glideSource.isPlaying)
                glideSource.Play();
            else if (!shouldPlayGlide && glideSource.isPlaying)
                glideSource.Stop();
        }

        /// <summary>
        /// Memilih SFX pantul normal, super (kristal), dan suara pecah untuk batu rapuh.
        /// </summary>
        private void HandlePlatformBounced(PlatformType type)
        {
            // PlayOneShot memutar SFX sekali sampai selesai tanpa memotong SFX lain yang sedang berbunyi
            if (type == PlatformType.Bounce && sfxBounceSuper != null)
                sfxSource.PlayOneShot(sfxBounceSuper);
            else if (sfxBounce != null)
                sfxSource.PlayOneShot(sfxBounce);

            if (type == PlatformType.Fragile && sfxPlatformBreak != null)
                sfxSource.PlayOneShot(sfxPlatformBreak);
        }

        /// <summary>
        /// Memutar SFX hembusan angin saat glider masuk updraft.
        /// </summary>
        private void HandleUpdraft()
        {
            if (sfxUpdraft != null) sfxSource.PlayOneShot(sfxUpdraft);
        }

        /// <summary>
        /// Menghentikan loop angin glide dan memutar SFX jatuh saat Game Over.
        /// </summary>
        public void PlayGameOver()
        {
            if (glideSource != null && glideSource.isPlaying) glideSource.Stop();
            if (sfxFallGameOver != null) sfxSource.PlayOneShot(sfxFallGameOver);
        }

        /// <summary>
        /// Memutar SFX klik tombol UI (tetap terdengar saat pause karena ignoreListenerPause = true).
        /// </summary>
        public void PlayUiClick()
        {
            if (sfxUiClick != null) uiSource.PlayOneShot(sfxUiClick);
        }

        /// <summary>
        /// Helper pembuat GameObject anak berisi AudioSource 2D dengan pengaturan loop & pause masing-masing.
        /// </summary>
        private AudioSource CreateSource(string childName, bool loop, float volume, bool ignorePause)
        {
            GameObject go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            AudioSource src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f; // 2D audio
            src.loop = loop;
            src.volume = volume;
            src.ignoreListenerPause = ignorePause;
            return src;
        }
    }
}