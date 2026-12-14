using System;
using UnityEngine;

namespace Multiverse.Games.AlpineProvingGround
{
    /// <summary>
    /// Rig kamera terkunci Alpine Proving Ground: FOV dinamis 60->74 (+5 saat Dash),
    /// camera roll 25% kemiringan Aero-Sled, damped shake ter-cache, pergeseran kabut/cahaya
    /// per babak Clear Surge, kontrol partikel speed streaks (<=40), dan visual shield/dash.
    /// </summary>
    public class AlpineCameraRig : MonoBehaviour
    {
        private static readonly Color[] DefaultStageSky =
        {
            new Color(0.361f, 0.463f, 0.553f, 1f), // #5C768D
            new Color(0.333f, 0.447f, 0.545f, 1f),
            new Color(0.388f, 0.471f, 0.541f, 1f),
            new Color(0.314f, 0.412f, 0.510f, 1f)
        };

        private static readonly Color[] DefaultStageFog =
        {
            new Color(0.824f, 0.773f, 0.706f, 1f), // #D2C5B4
            new Color(0.784f, 0.812f, 0.839f, 1f),
            new Color(0.851f, 0.761f, 0.651f, 1f),
            new Color(0.737f, 0.776f, 0.820f, 1f)
        };

        private static readonly Color[] DefaultStageLight =
        {
            new Color(1.000f, 0.957f, 0.886f, 1f), // #FFF4E2
            new Color(0.961f, 0.969f, 0.980f, 1f),
            new Color(1.000f, 0.922f, 0.816f, 1f),
            new Color(0.925f, 0.941f, 0.965f, 1f)
        };

        [Header("Referensi")]
        [SerializeField] private AlpineProvingGroundManager manager;
        [SerializeField] private AeroSledController aeroSled;
        [SerializeField] private Camera targetCamera;
        [SerializeField] private Light directionalLight;
        [SerializeField] private ParticleSystem speedStreaks;
        [SerializeField] private GameObject shieldShellVisual;
        [SerializeField] private GameObject dashSlipstreamVisual;

        [Header("Posisi & FOV")]
        [SerializeField] private Vector3 followOffset = new Vector3(0f, 4.4f, -8.2f);
        [SerializeField] private float basePitchDegrees = 16.5f;
        [SerializeField] private float lateralFollowFactor = 0.45f;
        [SerializeField] private float followLerpSpeed = 12f;
        [SerializeField] private float minFov = 60f;
        [SerializeField] private float maxFov = 74f;
        [SerializeField] private float dashFovBonus = 11f;
        [SerializeField] private float fovLerpSpeedUp = 14f;
        [SerializeField] private float fovLerpSpeedDown = 6f;
        [SerializeField] private float dashCameraPullbackZ = -0.85f;
        [SerializeField] private float rollRatio = 0.25f;

        [Header("Daylight & Partikel")]
        [SerializeField] private float baseLightIntensity = 1.15f;
        [SerializeField] private int maxSpeedStreakParticles = 36;
        [SerializeField] private float baseStreakVelocityZ = -38f;
        [SerializeField] private float dashStreakVelocityZ = -68f;

        private AlpineProvingGroundManager subscribedManager;
        private Action<ImpactFeedbackKind> impactFeedbackHandler;

        private Transform nosPlumeLeft;
        private Transform nosPlumeRight;
        private TrailRenderer wingTrailLeft;
        private TrailRenderer wingTrailRight;
        private Vector3 nosPlumeBaseScaleL = Vector3.one;
        private Vector3 nosPlumeBaseScaleR = Vector3.one;

        private float shakeAmplitude;
        private float shakeDuration;
        private float shakeElapsed;
        private float rumblePhase;
        private float nosAnimElapsed;
        private int lastShieldState = -1;
        private int lastDashState = -1;
        private float lastEmissionRate = -1f;
        private float lastStreakVelocityZ = float.NaN;

        public float CurrentFov => targetCamera != null ? targetCamera.fieldOfView : minFov;
        public float CurrentShakeAmplitude => shakeAmplitude;

        private void Awake()
        {
            if (targetCamera == null)
            {
                TryGetComponent(out targetCamera);
            }

            impactFeedbackHandler = HandleImpactFeedback;
            EnforceParticleCap();
            CacheSlipstreamVisuals();
        }

        private void OnEnable()
        {
            if (impactFeedbackHandler == null)
            {
                impactFeedbackHandler = HandleImpactFeedback;
            }

            SubscribeManager();
        }

        private void OnDisable()
        {
            UnsubscribeManager();
        }

        private void LateUpdate()
        {
            if (manager != null && manager.CurrentState == GameRunState.Paused) return;

            float dt = (manager != null && manager.CurrentState == GameRunState.GameOver)
                ? Time.unscaledDeltaTime
                : Time.deltaTime;

            TickCamera(dt);
        }

        public void Configure(
            AlpineProvingGroundManager targetManager,
            AeroSledController targetSled,
            Camera cam = null,
            Light dirLight = null,
            ParticleSystem streaks = null,
            GameObject shieldVisual = null,
            GameObject slipstreamVisual = null)
        {
            if (targetManager != null) manager = targetManager;
            if (targetSled != null) aeroSled = targetSled;
            if (cam != null) targetCamera = cam;
            if (dirLight != null) directionalLight = dirLight;
            if (streaks != null) speedStreaks = streaks;
            if (shieldVisual != null) shieldShellVisual = shieldVisual;
            if (slipstreamVisual != null) dashSlipstreamVisual = slipstreamVisual;

            if (targetCamera == null)
            {
                TryGetComponent(out targetCamera);
            }

            if (impactFeedbackHandler == null)
            {
                impactFeedbackHandler = HandleImpactFeedback;
            }

            EnforceParticleCap();
            CacheSlipstreamVisuals();
            SubscribeManager();
        }

        public void ResetCamera()
        {
            shakeAmplitude = 0f;
            shakeDuration = 0f;
            shakeElapsed = 0f;
            rumblePhase = 0f;
            nosAnimElapsed = 0f;
            lastShieldState = -1;
            lastDashState = -1;
            lastEmissionRate = -1f;
            lastStreakVelocityZ = float.NaN;

            if (targetCamera != null)
            {
                targetCamera.fieldOfView = minFov;
                targetCamera.backgroundColor = DefaultStageSky[0];
            }

            Vector3 basePos = followOffset;
            if (aeroSled != null)
            {
                basePos.x += aeroSled.transform.position.x * lateralFollowFactor;
            }

            transform.position = basePos;
            transform.rotation = Quaternion.Euler(basePitchDegrees, 0f, 0f);

            ApplyStageEnvironment(0, 0f);
            SyncChildVisuals(0f, 0f);
            ClearWingTrails();
            UpdateSpeedStreaks(0f, false, 0f);
        }

        public void TickCamera(float dt)
        {
            if (dt < 0f) return;

            float normSpeed = manager != null ? manager.NormalizedSpeed : 0f;
            bool isPlaying = manager != null && manager.CurrentState == GameRunState.Playing;
            float dashIntensity = aeroSled != null ? aeroSled.DashIntensity : 0f;

            if (targetCamera != null)
            {
                float targetFov = Mathf.Lerp(minFov, maxFov, normSpeed) + (dashFovBonus * dashIntensity);
                if (dt >= 0.5f)
                {
                    targetCamera.fieldOfView = targetFov;
                }
                else if (dt > 0f)
                {
                    float speed = targetFov > targetCamera.fieldOfView ? fovLerpSpeedUp : fovLerpSpeedDown;
                    float alpha = 1f - Mathf.Exp(-speed * dt);
                    targetCamera.fieldOfView = Mathf.Lerp(targetCamera.fieldOfView, targetFov, alpha);
                }
            }

            Vector3 shakeOffset = Vector3.zero;
            if (shakeAmplitude > 0f && shakeDuration > 0f)
            {
                if (dt > 0f)
                {
                    shakeElapsed += dt;
                }

                if (shakeElapsed >= shakeDuration)
                {
                    shakeAmplitude = 0f;
                    shakeDuration = 0f;
                    shakeElapsed = 0f;
                }
                else
                {
                    float decay = 1f - Mathf.Clamp01(shakeElapsed / shakeDuration);
                    float mag = shakeAmplitude * decay;
                    shakeOffset.x = Mathf.Sin(shakeElapsed * 55f) * mag;
                    shakeOffset.y = Mathf.Cos(shakeElapsed * 43f) * mag * 0.65f;
                }
            }

            if (isPlaying && dashIntensity > 0.05f)
            {
                if (dt > 0f)
                {
                    rumblePhase += dt;
                }

                float rumbleAmp = 0.022f * dashIntensity;
                shakeOffset.x += Mathf.Sin(rumblePhase * 72f) * rumbleAmp;
                shakeOffset.y += Mathf.Cos(rumblePhase * 59f) * rumbleAmp * 0.7f;
            }
            else
            {
                rumblePhase = 0f;
            }

            float targetX = followOffset.x + (aeroSled != null ? aeroSled.transform.position.x * lateralFollowFactor : 0f);
            float targetZ = followOffset.z + (dashCameraPullbackZ * dashIntensity);
            Vector3 desiredPos = new Vector3(targetX, followOffset.y, targetZ);

            if (dt >= 0.5f || dt == 0f)
            {
                transform.position = desiredPos + shakeOffset;
            }
            else
            {
                float posAlpha = 1f - Mathf.Exp(-followLerpSpeed * dt);
                Vector3 smoothed = Vector3.Lerp(transform.position, desiredPos, posAlpha);
                smoothed.y = desiredPos.y;
                transform.position = smoothed + shakeOffset;
            }

            float bank = aeroSled != null ? aeroSled.CurrentBankAngle : 0f;
            transform.rotation = Quaternion.Euler(basePitchDegrees, 0f, bank * rollRatio);

            if (manager != null && manager.ClearSurge != null)
            {
                ApplyStageEnvironment(manager.ClearSurge.StageIndex, manager.ClearSurge.CurrentEnvironmentBlend);
            }

            SyncChildVisuals(dt, dashIntensity);
            UpdateSpeedStreaks(normSpeed, isPlaying, dashIntensity);
        }

        private void HandleImpactFeedback(ImpactFeedbackKind kind)
        {
            switch (kind)
            {
                case ImpactFeedbackKind.NearMiss:
                    TriggerShake(0.08f, 0.14f);
                    break;
                case ImpactFeedbackKind.OverdriveDash:
                    TriggerShake(0.11f, 0.24f);
                    break;
                case ImpactFeedbackKind.CrateLanded:
                    TriggerShake(0.06f, 0.12f);
                    break;
                case ImpactFeedbackKind.ShieldAbsorbed:
                    TriggerShake(0.16f, 0.18f);
                    break;
                case ImpactFeedbackKind.FatalCrash:
                    TriggerShake(0.22f, 0.15f);
                    break;
            }
        }

        private void TriggerShake(float amplitude, float duration)
        {
            if (amplitude >= shakeAmplitude || shakeElapsed >= shakeDuration * 0.5f)
            {
                shakeAmplitude = amplitude;
                shakeDuration = Mathf.Max(0.01f, duration);
                shakeElapsed = 0f;
            }
        }

        private void SyncChildVisuals(float dt, float dashIntensity)
        {
            if (aeroSled == null) return;

            int shieldInt = aeroSled.HasShield ? 1 : 0;
            if (shieldShellVisual != null && shieldInt != lastShieldState)
            {
                lastShieldState = shieldInt;
                shieldShellVisual.SetActive(shieldInt == 1);
            }

            bool dashVisualOn = dashIntensity > 0.01f;
            int dashInt = dashVisualOn ? 1 : 0;
            if (dashSlipstreamVisual != null && dashInt != lastDashState)
            {
                lastDashState = dashInt;
                dashSlipstreamVisual.SetActive(dashVisualOn);
                SetWingTrailsEmitting(dashVisualOn);
                if (!dashVisualOn)
                {
                    nosAnimElapsed = 0f;
                }
            }

            if (dashVisualOn)
            {
                if (dt > 0f)
                {
                    nosAnimElapsed += dt;
                }

                float pulse = Mathf.Sin(nosAnimElapsed * 42f) * 0.12f * dashIntensity;
                float lengthScale = Mathf.Max(0.35f, Mathf.Lerp(0.45f, 1.35f, dashIntensity) + pulse);

                if (nosPlumeLeft != null)
                {
                    Vector3 s = nosPlumeBaseScaleL;
                    s.z *= lengthScale;
                    nosPlumeLeft.localScale = s;
                }

                if (nosPlumeRight != null)
                {
                    Vector3 s = nosPlumeBaseScaleR;
                    s.z *= lengthScale;
                    nosPlumeRight.localScale = s;
                }
            }
        }

        private void CacheSlipstreamVisuals()
        {
            nosPlumeLeft = null;
            nosPlumeRight = null;
            wingTrailLeft = null;
            wingTrailRight = null;

            if (dashSlipstreamVisual == null) return;

            Transform root = dashSlipstreamVisual.transform;
            nosPlumeLeft = root.Find("NosPlume_L");
            nosPlumeRight = root.Find("NosPlume_R");

            if (nosPlumeLeft != null)
            {
                nosPlumeBaseScaleL = nosPlumeLeft.localScale;
            }

            if (nosPlumeRight != null)
            {
                nosPlumeBaseScaleR = nosPlumeRight.localScale;
            }

            Transform trailLTr = root.Find("WingTrail_L");
            if (trailLTr != null)
            {
                trailLTr.TryGetComponent(out wingTrailLeft);
            }

            Transform trailRTr = root.Find("WingTrail_R");
            if (trailRTr != null)
            {
                trailRTr.TryGetComponent(out wingTrailRight);
            }
        }

        private void SetWingTrailsEmitting(bool emitting)
        {
            if (wingTrailLeft != null)
            {
                wingTrailLeft.emitting = emitting;
            }

            if (wingTrailRight != null)
            {
                wingTrailRight.emitting = emitting;
            }
        }

        private void ClearWingTrails()
        {
            if (wingTrailLeft != null)
            {
                wingTrailLeft.emitting = false;
                wingTrailLeft.Clear();
            }

            if (wingTrailRight != null)
            {
                wingTrailRight.emitting = false;
                wingTrailRight.Clear();
            }
        }

        private void UpdateSpeedStreaks(float normSpeed, bool isPlaying, float dashIntensity)
        {
            if (speedStreaks == null) return;

            float targetRate = isPlaying
                ? Mathf.Lerp(6f, 28f, normSpeed) + (18f * dashIntensity)
                : 0f;

            if (Mathf.Abs(targetRate - lastEmissionRate) >= 0.25f)
            {
                lastEmissionRate = targetRate;
                ParticleSystem.EmissionModule emission = speedStreaks.emission;
                emission.rateOverTime = targetRate;
            }

            float targetVelZ = Mathf.Lerp(baseStreakVelocityZ, dashStreakVelocityZ, dashIntensity);
            if (float.IsNaN(lastStreakVelocityZ) || Mathf.Abs(targetVelZ - lastStreakVelocityZ) >= 0.25f)
            {
                lastStreakVelocityZ = targetVelZ;
                ParticleSystem.VelocityOverLifetimeModule vel = speedStreaks.velocityOverLifetime;
                vel.z = targetVelZ;
            }
        }

        private void ApplyStageEnvironment(int stageIndex, float blend)
        {
            int idxA = stageIndex % DefaultStageFog.Length;
            int idxB = (stageIndex + 1) % DefaultStageFog.Length;
            float t = Mathf.Clamp01(blend * 0.35f);

            Color fogCol = Color.Lerp(DefaultStageFog[idxA], DefaultStageFog[idxB], t);
            Color skyCol = Color.Lerp(DefaultStageSky[idxA], DefaultStageSky[idxB], t);
            Color lightCol = Color.Lerp(DefaultStageLight[idxA], DefaultStageLight[idxB], t);

            RenderSettings.fogColor = fogCol;
            if (targetCamera != null)
            {
                targetCamera.backgroundColor = skyCol;
            }

            if (directionalLight != null)
            {
                directionalLight.color = lightCol;
                directionalLight.intensity = baseLightIntensity;
            }
        }

        private void EnforceParticleCap()
        {
            if (speedStreaks == null) return;

            int capped = Mathf.Clamp(maxSpeedStreakParticles, 1, 40);
            ParticleSystem.MainModule main = speedStreaks.main;
            if (main.maxParticles > capped || main.maxParticles <= 0)
            {
                main.maxParticles = capped;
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
