using System;
using UnityEngine;
using UnityEngine.Audio;

namespace Multiverse.Games.AlpineProvingGround
{
    /// <summary>
    /// Pengendali audio Alpine Proving Ground: BGM (-12 dB relatif SFX),
    /// loop turbin mengikuti kecepatan & Overdrive Dash, serta pool SFX 2D
    /// dengan variasi pitch +-5% dan pembatas anti-tumpuk <= 3 kali per 100 ms (zero-alloc).
    /// </summary>
    public class AlpineAudioController : MonoBehaviour
    {
        private const int MaxFeedbackTypes = 12;
        private const int MaxSlotsPerType = 3;
        private const int UiClickSlotIndex = 10;

        [Header("Referensi Runtime")]
        [SerializeField] private AlpineProvingGroundManager manager;
        [SerializeField] private AeroSledController aeroSled;

        [Header("Mixer & Sumber Audio")]
        [SerializeField] private AudioMixer audioMixer;
        [SerializeField] private AudioMixerGroup musicGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource turbineSource;
        [SerializeField] private AudioSource[] sfxPool;

        [Header("11 Klip Audio")]
        [SerializeField] private AudioClip bgmClip;
        [SerializeField] private AudioClip turbineLoopClip;
        [SerializeField] private AudioClip laneSwitchClip;
        [SerializeField] private AudioClip ballastThudClip;
        [SerializeField] private AudioClip telemetryPingClip;
        [SerializeField] private AudioClip nearMissClip;
        [SerializeField] private AudioClip overdriveDashClip;
        [SerializeField] private AudioClip shieldPickupClip;
        [SerializeField] private AudioClip shieldAbsorbClip;
        [SerializeField] private AudioClip fatalCrashClip;
        [SerializeField] private AudioClip uiClickClip;

        [Header("Mixing & Parameter Dinamis")]
        [SerializeField] private float bgmRelativeLinearGain = 0.2512f; // -12 dB relatif SFX 1.0
        [SerializeField] private float sfxMasterVolume = 1.0f;
        [SerializeField] private float turbineMinVolume = 0.16f;
        [SerializeField] private float turbineMaxVolume = 0.42f;
        [SerializeField] private float turbineMinPitch = 0.85f;
        [SerializeField] private float turbineMaxPitch = 1.48f;
        [SerializeField] private float turbineDashPitchBonus = 0.38f;
        [SerializeField] private float turbineDashVolumeBonus = 0.14f;
        [SerializeField] private float pitchVariationRange = 0.05f;
        [SerializeField] private int maxSameSfxPerWindow = 3;
        [SerializeField] private float antiStackWindowSeconds = 0.10f;

        private readonly float[] sfxTimestamps = new float[MaxFeedbackTypes * MaxSlotsPerType];
        private readonly System.Random pitchRng = new System.Random(202604);

        private AlpineProvingGroundManager subscribedManager;
        private Action<ImpactFeedbackKind> impactFeedbackHandler;
        private int sfxPoolCursor;
        private float currentTurbinePitch;
        private float lastPlayedPitch = 1.0f;
        private bool ringInitialized;

        public AudioSource BgmSource => bgmSource;
        public AudioSource TurbineSource => turbineSource;
        public int SfxPoolCount => sfxPool != null ? sfxPool.Length : 0;
        public float LastPlayedPitch => lastPlayedPitch;
        public float CurrentTurbinePitch => currentTurbinePitch;
        public bool HasMixerRouting => audioMixer != null && musicGroup != null && sfxGroup != null;

        public bool AllClipsAssigned =>
            bgmClip != null &&
            turbineLoopClip != null &&
            laneSwitchClip != null &&
            ballastThudClip != null &&
            telemetryPingClip != null &&
            nearMissClip != null &&
            overdriveDashClip != null &&
            shieldPickupClip != null &&
            shieldAbsorbClip != null &&
            fatalCrashClip != null &&
            uiClickClip != null;

        public float EffectiveBgmLinearGain
        {
            get
            {
                if (bgmSource != null)
                {
                    if (HasMixerRouting && audioMixer.GetFloat("MusicVolume", out float musicDb) && musicDb <= -1f)
                    {
                        return bgmSource.volume * Mathf.Pow(10f, musicDb / 20f);
                    }

                    return bgmSource.volume;
                }

                return bgmRelativeLinearGain;
            }
        }

        public float EffectiveBgmRelativeDb
        {
            get
            {
                float sfxRef = Mathf.Max(0.0001f, sfxMasterVolume);
                float ratio = Mathf.Max(0.0001f, EffectiveBgmLinearGain / sfxRef);
                return 20f * Mathf.Log10(ratio);
            }
        }

        private void Awake()
        {
            EnsureRingInitialized();
            impactFeedbackHandler = HandleImpactFeedback;
            currentTurbinePitch = turbineMinPitch;
            ApplySourceConfiguration();
        }

        private void OnEnable()
        {
            EnsureRingInitialized();
            if (impactFeedbackHandler == null)
            {
                impactFeedbackHandler = HandleImpactFeedback;
            }

            SubscribeManager();
            ApplySourceConfiguration();
        }

        private void OnDisable()
        {
            UnsubscribeManager();
        }

        private void OnDestroy()
        {
            UnsubscribeManager();
            StopAllAudio();
        }

        public void Configure(
            AlpineProvingGroundManager targetManager,
            AeroSledController targetSled,
            AudioMixer mixer,
            AudioMixerGroup music,
            AudioMixerGroup sfx,
            AudioSource bgm,
            AudioSource turbine,
            AudioSource[] pool,
            AudioClip bgmAudio,
            AudioClip turbineAudio,
            AudioClip laneSwitchAudio,
            AudioClip ballastThudAudio,
            AudioClip telemetryPingAudio,
            AudioClip nearMissAudio,
            AudioClip overdriveDashAudio,
            AudioClip shieldPickupAudio,
            AudioClip shieldAbsorbAudio,
            AudioClip fatalCrashAudio,
            AudioClip uiClickAudio)
        {
            manager = targetManager;
            aeroSled = targetSled;
            audioMixer = mixer;
            musicGroup = music;
            sfxGroup = sfx;
            bgmSource = bgm;
            turbineSource = turbine;
            sfxPool = pool;

            bgmClip = bgmAudio;
            turbineLoopClip = turbineAudio;
            laneSwitchClip = laneSwitchAudio;
            ballastThudClip = ballastThudAudio;
            telemetryPingClip = telemetryPingAudio;
            nearMissClip = nearMissAudio;
            overdriveDashClip = overdriveDashAudio;
            shieldPickupClip = shieldPickupAudio;
            shieldAbsorbClip = shieldAbsorbAudio;
            fatalCrashClip = fatalCrashAudio;
            uiClickClip = uiClickAudio;

            EnsureRingInitialized();
            if (impactFeedbackHandler == null)
            {
                impactFeedbackHandler = HandleImpactFeedback;
            }

            currentTurbinePitch = turbineMinPitch;
            ApplySourceConfiguration();
            SubscribeManager();
        }

        public void BindRuntime(AlpineProvingGroundManager targetManager, AeroSledController targetSled)
        {
            if (targetManager != null) manager = targetManager;
            if (targetSled != null) aeroSled = targetSled;

            EnsureRingInitialized();
            if (impactFeedbackHandler == null)
            {
                impactFeedbackHandler = HandleImpactFeedback;
            }

            SubscribeManager();
            ApplySourceConfiguration();
        }

        public void PlayUiClick()
        {
            TryPlayClipInSlot(UiClickSlotIndex, uiClickClip, Time.unscaledTime);
        }

        public bool TryPlayFeedbackSfx(ImpactFeedbackKind kind, float unscaledTime)
        {
            AudioClip clip = GetClipForFeedback(kind);
            if (clip == null) return false;

            int slotType = Mathf.Clamp((int)kind, 0, MaxFeedbackTypes - 1);
            return TryPlayClipInSlot(slotType, clip, unscaledTime);
        }

        public void TickAudio(float dt, float unscaledTime)
        {
            bool isPlaying = manager != null && manager.CurrentState == GameRunState.Playing;
            bool isPaused = manager != null && manager.CurrentState == GameRunState.Paused;
            bool isGameOver = manager != null && manager.CurrentState == GameRunState.GameOver;

            float normSpeed = manager != null ? manager.NormalizedSpeed : 0f;
            float dashIntensity = aeroSled != null ? aeroSled.DashIntensity : 0f;

            float targetPitch = Mathf.Clamp(
                Mathf.Lerp(turbineMinPitch, turbineMaxPitch, normSpeed) + (turbineDashPitchBonus * dashIntensity),
                turbineMinPitch,
                2.0f);

            if (dt > 0f)
            {
                float alpha = 1f - Mathf.Exp(-10f * dt);
                currentTurbinePitch = Mathf.Lerp(currentTurbinePitch, targetPitch, alpha);
            }
            else
            {
                currentTurbinePitch = targetPitch;
            }

            if (turbineSource != null)
            {
                turbineSource.pitch = currentTurbinePitch;
                float baseVol = Mathf.Lerp(turbineMinVolume, turbineMaxVolume, normSpeed);
                float targetVol = Mathf.Clamp01(baseVol + (turbineDashVolumeBonus * dashIntensity));
                turbineSource.volume = isPlaying
                    ? targetVol * sfxMasterVolume
                    : 0f;

                if (Application.isPlaying)
                {
                    if (isPlaying && !turbineSource.isPlaying && turbineSource.clip != null)
                    {
                        turbineSource.loop = true;
                        turbineSource.Play();
                    }
                    else if (isGameOver && turbineSource.isPlaying)
                    {
                        turbineSource.Stop();
                    }
                }
            }

            if (bgmSource != null)
            {
                bgmSource.volume = ComputeBgmSourceVolume();
                if (Application.isPlaying)
                {
                    if (!isGameOver && !isPaused && !bgmSource.isPlaying && bgmSource.clip != null)
                    {
                        bgmSource.loop = true;
                        bgmSource.Play();
                    }
                    else if (isGameOver && bgmSource.isPlaying)
                    {
                        bgmSource.Stop();
                    }
                }
            }
        }

        public void StopAllAudio()
        {
            if (bgmSource != null && bgmSource.isPlaying)
            {
                bgmSource.Stop();
            }

            if (turbineSource != null && turbineSource.isPlaying)
            {
                turbineSource.Stop();
            }

            if (sfxPool != null)
            {
                for (int i = 0; i < sfxPool.Length; i++)
                {
                    if (sfxPool[i] != null && sfxPool[i].isPlaying)
                    {
                        sfxPool[i].Stop();
                    }
                }
            }
        }

        private void HandleImpactFeedback(ImpactFeedbackKind kind)
        {
            TryPlayFeedbackSfx(kind, Time.unscaledTime);
        }

        private bool TryPlayClipInSlot(int slotTypeIndex, AudioClip clip, float unscaledTime)
        {
            if (clip == null) return false;

            EnsureRingInitialized();
            if (!TryReserveWindowSlot(slotTypeIndex, unscaledTime))
            {
                return false;
            }

            float maxVar = Mathf.Clamp(pitchVariationRange, 0f, 0.05f);
            float randomOffset = (float)(pitchRng.NextDouble() * 2.0 - 1.0) * maxVar;
            float pitch = Mathf.Clamp(1.0f + randomOffset, 0.95f, 1.05f);
            lastPlayedPitch = pitch;

            if (sfxPool != null && sfxPool.Length > 0)
            {
                AudioSource channel = sfxPool[sfxPoolCursor % sfxPool.Length];
                sfxPoolCursor = (sfxPoolCursor + 1) % sfxPool.Length;

                if (channel != null)
                {
                    channel.pitch = pitch;
                    channel.volume = sfxMasterVolume;
                    channel.clip = clip;
                    if (Application.isPlaying)
                    {
                        channel.Play();
                    }
                }
            }

            return true;
        }

        private bool TryReserveWindowSlot(int slotTypeIndex, float unscaledTime)
        {
            int clampedType = Mathf.Clamp(slotTypeIndex, 0, MaxFeedbackTypes - 1);
            int baseIdx = clampedType * MaxSlotsPerType;
            int limit = Mathf.Clamp(maxSameSfxPerWindow, 1, MaxSlotsPerType);

            int activeInWindow = 0;
            int oldestSlot = baseIdx;
            float oldestTime = float.MaxValue;

            for (int i = 0; i < MaxSlotsPerType; i++)
            {
                int idx = baseIdx + i;
                float ts = sfxTimestamps[idx];
                if (ts > -50f && (unscaledTime - ts) < antiStackWindowSeconds)
                {
                    activeInWindow++;
                }

                if (ts < oldestTime)
                {
                    oldestTime = ts;
                    oldestSlot = idx;
                }
            }

            if (activeInWindow >= limit)
            {
                return false;
            }

            sfxTimestamps[oldestSlot] = unscaledTime;
            return true;
        }

        private AudioClip GetClipForFeedback(ImpactFeedbackKind kind)
        {
            switch (kind)
            {
                case ImpactFeedbackKind.LaneSwitch: return laneSwitchClip;
                case ImpactFeedbackKind.CrateLanded: return ballastThudClip;
                case ImpactFeedbackKind.BeaconCollected: return telemetryPingClip;
                case ImpactFeedbackKind.NearMiss: return nearMissClip;
                case ImpactFeedbackKind.OverdriveDash: return overdriveDashClip;
                case ImpactFeedbackKind.ShieldCollected: return shieldPickupClip;
                case ImpactFeedbackKind.ShieldAbsorbed: return shieldAbsorbClip;
                case ImpactFeedbackKind.FatalCrash: return fatalCrashClip;
                default: return null;
            }
        }

        private float ComputeBgmSourceVolume()
        {
            if (HasMixerRouting && audioMixer.GetFloat("MusicVolume", out float musicDb) && musicDb <= -1f)
            {
                return 1.0f;
            }

            return bgmRelativeLinearGain;
        }

        private void ApplySourceConfiguration()
        {
            if (bgmSource != null)
            {
                bgmSource.clip = bgmClip;
                bgmSource.loop = true;
                bgmSource.playOnAwake = false;
                bgmSource.spatialBlend = 0f;
                bgmSource.volume = ComputeBgmSourceVolume();
                if (musicGroup != null)
                {
                    bgmSource.outputAudioMixerGroup = musicGroup;
                }
            }

            if (turbineSource != null)
            {
                turbineSource.clip = turbineLoopClip;
                turbineSource.loop = true;
                turbineSource.playOnAwake = false;
                turbineSource.spatialBlend = 0f;
                turbineSource.pitch = currentTurbinePitch > 0f ? currentTurbinePitch : turbineMinPitch;
                if (sfxGroup != null)
                {
                    turbineSource.outputAudioMixerGroup = sfxGroup;
                }
            }

            if (sfxPool != null)
            {
                for (int i = 0; i < sfxPool.Length; i++)
                {
                    AudioSource src = sfxPool[i];
                    if (src == null) continue;

                    src.loop = false;
                    src.playOnAwake = false;
                    src.spatialBlend = 0f;
                    src.volume = sfxMasterVolume;
                    if (sfxGroup != null)
                    {
                        src.outputAudioMixerGroup = sfxGroup;
                    }
                }
            }
        }

        private void EnsureRingInitialized()
        {
            if (ringInitialized) return;

            ringInitialized = true;
            for (int i = 0; i < sfxTimestamps.Length; i++)
            {
                sfxTimestamps[i] = -100f;
            }
        }

        private void SubscribeManager()
        {
            if (subscribedManager == manager) return;

            UnsubscribeManager();
            subscribedManager = manager;
            if (subscribedManager != null && impactFeedbackHandler != null)
            {
                subscribedManager.OnImpactFeedback += impactFeedbackHandler;
            }
        }

        private void UnsubscribeManager()
        {
            if (subscribedManager == null) return;

            if (impactFeedbackHandler != null)
            {
                subscribedManager.OnImpactFeedback -= impactFeedbackHandler;
            }

            subscribedManager = null;
        }
    }
}
