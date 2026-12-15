using System;
using System.Collections.Generic;
using UnityEngine;

namespace Multiverse.Games.DeepSeaExplorer
{
    // [ISI] Manajer audio singleton dengan 2 AudioSource (ambient loop & SFX one-shot) serta generator AudioClip prosedural otomatis.
    // [INPUT -> OUTPUT] Panggilan PlaySonar/PlayCollect/PlayHit/PlayGameOver -> memutar clip SFX/ambient (buatan prosedural jika slot Inspector kosong).
    // [BISA DIUBAH] Slot AudioClip kustom, ambientVolume, dan sfxVolume di Inspector.
    public class DeepSeaAudioManager : MonoBehaviour
    {
        private const int SampleRate = 44100;

        public static DeepSeaAudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource ambientSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Audio Clips (Opsional)")]
        [SerializeField] private AudioClip ambientClip;
        [SerializeField] private AudioClip sonarClip;
        [SerializeField] private AudioClip collectClip;
        [SerializeField] private AudioClip hitClip;
        [SerializeField] private AudioClip gameOverClip;

        [Header("Volume")]
        [SerializeField, Range(0f, 1f)] private float ambientVolume = 0.35f;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.8f;

        private readonly List<AudioClip> proceduralClips = new List<AudioClip>();

        // [ISI] Menyiapkan singleton scene, memastikan kedua AudioSource tersedia, serta membuat AudioClip prosedural untuk slot yang masih kosong.
        // [INPUT -> OUTPUT] Referensi AudioSource/AudioClip di Inspector -> memutar ambientClip secara loop di Start() dan siap menerima panggilan SFX.
        // [BISA DIUBAH] ambientVolume dan sfxVolume di Inspector; frekuensi/durasi di method Create*Clip().
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            EnsureAudioSources();
            EnsureClips();
        }

        private void Start()
        {
            if (ambientSource != null && ambientClip != null)
            {
                ambientSource.clip = ambientClip;
                ambientSource.loop = true;
                ambientSource.volume = ambientVolume;
                if (!ambientSource.isPlaying)
                {
                    ambientSource.Play();
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            for (int i = 0; i < proceduralClips.Count; i++)
            {
                if (proceduralClips[i] != null) Destroy(proceduralClips[i]);
            }
            proceduralClips.Clear();
        }

        // [ISI] API publik pemutar SFX gameplay dan pembuat gelombang suara prosedural (ambient, sonar, collect, hit, gameOver).
        // [INPUT -> OUTPUT] Trigger dari SubmarineController/CollectibleItem/HazardObstacle/Manager -> memanggil sfxSource.PlayOneShot().
        // [BISA DIUBAH] Parameter durasi dan frekuensi (Hz) pada tiap fungsi Create*Clip() untuk mengubah karakter suara.
        public void PlaySonar() => PlayOneShot(sonarClip);
        public void PlayCollect() => PlayOneShot(collectClip);
        public void PlayHit() => PlayOneShot(hitClip);
        public void PlayGameOver() => PlayOneShot(gameOverClip);

        private void PlayOneShot(AudioClip clip)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip, sfxVolume);
            }
        }

        private void EnsureAudioSources()
        {
            if (ambientSource == null)
            {
                ambientSource = gameObject.AddComponent<AudioSource>();
            }
            ambientSource.playOnAwake = false;
            ambientSource.loop = true;

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
            }
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
        }

        private void EnsureClips()
        {
            if (ambientClip == null) ambientClip = CreateAmbientClip();
            if (sonarClip == null) sonarClip = CreateSonarClip();
            if (collectClip == null) collectClip = CreateCollectClip();
            if (hitClip == null) hitClip = CreateHitClip();
            if (gameOverClip == null) gameOverClip = CreateGameOverClip();
        }

        private AudioClip CreateAmbientClip()
        {
            return CreateProceduralClip("Procedural_Ambient", 2.0f, (t, n) =>
            {
                float lfo = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 0.5f * t);
                float baseHum = Mathf.Sin(2f * Mathf.PI * 55f * t);
                float harmonic = 0.4f * Mathf.Sin(2f * Mathf.PI * 110f * t);
                return (baseHum + harmonic) * 0.12f * lfo;
            });
        }

        private AudioClip CreateSonarClip()
        {
            return CreateProceduralClip("Procedural_Sonar", 0.6f, (t, n) =>
            {
                float attack = Mathf.Clamp01(t / 0.008f);
                float decay = Mathf.Exp(-t * 6.5f);
                return Mathf.Sin(2f * Mathf.PI * 1200f * t) * attack * decay * 0.65f;
            });
        }

        private AudioClip CreateCollectClip()
        {
            return CreateProceduralClip("Procedural_Collect", 0.18f, (t, n) =>
            {
                float freq = n < 0.5f ? 523.25f : 783.99f;
                float env = Mathf.Clamp01(t / 0.005f) * (1f - n * 0.6f);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.55f;
            });
        }

        private AudioClip CreateHitClip()
        {
            return CreateSweepClip("Procedural_Hit", 0.25f, 110f, 45f, (t, n, phase) =>
            {
                float env = Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * 14f);
                float thud = Mathf.Sin(phase);
                float grit = Mathf.Sin(phase * 2.1f) * 0.25f;
                return (thud + grit) * env * 0.75f;
            });
        }

        private AudioClip CreateGameOverClip()
        {
            return CreateSweepClip("Procedural_GameOver", 0.7f, 360f, 120f, (t, n, phase) =>
            {
                float env = Mathf.Clamp01(t / 0.01f) * Mathf.Exp(-t * 3f);
                return Mathf.Sin(phase) * env * 0.6f;
            });
        }

        private AudioClip CreateSweepClip(string clipName, float duration, float startFreq, float endFreq, Func<float, float, float, float> sampleFunc)
        {
            float phase = 0f;
            return CreateProceduralClip(clipName, duration, (t, n) =>
            {
                float freq = Mathf.Lerp(startFreq, endFreq, n);
                phase += 2f * Mathf.PI * freq / SampleRate;
                return sampleFunc(t, n, phase);
            });
        }

        private AudioClip CreateProceduralClip(string clipName, float duration, Func<float, float, float> sampleFunc)
        {
            int sampleCount = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / SampleRate;
                float normalized = (float)i / sampleCount;
                data[i] = Mathf.Clamp(sampleFunc(t, normalized), -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, SampleRate, false);
            clip.SetData(data, 0);
            proceduralClips.Add(clip);
            return clip;
        }
    }
}
