using UnityEngine;

namespace Multiverse.Games.AlpineProvingGround
{
    /// <summary>
    /// Kontroler Prototype Aero-Sled 3 lajur dengan tween SmoothStep 0,12 dtk,
    /// antrean 1 input, bank angle, Overdrive Bypass (Phase Dash), Aero-Deflector (Shield),
    /// dan evaluasi Near-Miss (Aero-Skim).
    /// </summary>
    public class AeroSledController : MonoBehaviour
    {
        [Header("Referensi & Lajur")]
        [SerializeField] private AlpineProvingGroundManager manager;
        [SerializeField] private float laneSpacing = 3.0f;
        [SerializeField] private int laneCount = 3;
        [SerializeField] private float switchDuration = 0.12f;
        [SerializeField] private float maxBankAngleDegrees = 22f;

        [Header("Overdrive Bypass (NOS / Phase Dash)")]
        [SerializeField] private float dashDuration = 2.0f;
        [SerializeField] private float dashCooldown = 5.0f;
        [SerializeField] private float dashRampUpSeconds = 0.20f;
        [SerializeField] private float dashEaseOutSeconds = 0.45f;
        [SerializeField] private float dashRecoveryGraceDuration = 0.35f;
        [SerializeField] private float dashSwitchDuration = 0.09f;
        [SerializeField] private float dashForwardLungeZ = 0.60f;

        [Header("Aero-Deflector & Near-Miss")]
        [SerializeField] private float shieldGraceDuration = 0.8f;
        [SerializeField] private float nearMissZWindow = 1.6f;
        [SerializeField] private float nearMissMaxLateralDistance = 3.6f;

        private int currentLane = 1;
        private int targetLane = 1;
        private int queuedDirection;
        private float fromX;
        private float switchProgress;
        private bool switching;
        private float currentBankAngle;

        private float dashRemaining;
        private float dashCooldownRemaining;
        private bool hasShield;
        private float graceInvulnerableRemaining;
        private float baseZ;

        public int CurrentLane => currentLane;
        public int TargetLane => targetLane;
        public int QueuedDirection => queuedDirection;
        public bool IsSwitching => switching;
        public float LaneSpacing => laneSpacing;
        public float SwitchDuration => switchDuration;
        public float EffectiveSwitchDuration => IsDashActive ? dashSwitchDuration : switchDuration;
        public float CurrentBankAngle => currentBankAngle;
        public bool IsDashActive => dashRemaining > 0f;
        public float DashDuration => dashDuration;
        public float DashCooldownDuration => dashCooldown;
        public float DashRemainingSeconds => dashRemaining;
        public float DashNormalizedRemaining => dashDuration > 0f ? Mathf.Clamp01(dashRemaining / dashDuration) : 0f;
        public float DashIntensity
        {
            get
            {
                if (!IsDashActive || dashDuration <= 0f) return 0f;

                float elapsed = Mathf.Max(0f, dashDuration - dashRemaining);
                if (dashRampUpSeconds > 0f && elapsed < dashRampUpSeconds)
                {
                    float rampT = Mathf.Clamp01(elapsed / dashRampUpSeconds);
                    return Mathf.Lerp(0.45f, 1.0f, Mathf.SmoothStep(0f, 1f, rampT));
                }

                if (dashEaseOutSeconds > 0f && dashRemaining <= dashEaseOutSeconds)
                {
                    float easeT = Mathf.Clamp01(dashRemaining / dashEaseOutSeconds);
                    return Mathf.SmoothStep(0f, 1f, easeT);
                }

                return 1.0f;
            }
        }
        public float DashCooldownRemainingSeconds => dashCooldownRemaining;
        public bool CanActivateDash => dashRemaining <= 0f && dashCooldownRemaining <= 0f;
        public bool HasShield => hasShield;
        public bool IsGraceInvulnerable => graceInvulnerableRemaining > 0f;
        public bool IsInvulnerable => IsDashActive || IsGraceInvulnerable;

        private void Awake()
        {
            ResetState();
        }

        private void Update()
        {
            if (manager != null && manager.CurrentState != GameRunState.Playing) return;

            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
            {
                RequestLaneSwitch(-1);
            }
            else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                RequestLaneSwitch(1);
            }

            if (Input.GetKeyDown(KeyCode.Space))
            {
                TryActivateDash();
            }

            TickController(Time.deltaTime);
        }

        public void BindManager(AlpineProvingGroundManager targetManager)
        {
            manager = targetManager;
        }

        public void ResetState()
        {
            currentLane = Mathf.Clamp(laneCount / 2, 0, Mathf.Max(1, laneCount) - 1);
            targetLane = currentLane;
            queuedDirection = 0;
            switching = false;
            switchProgress = 0f;
            fromX = LaneToX(currentLane);
            currentBankAngle = 0f;
            dashRemaining = 0f;
            dashCooldownRemaining = 0f;
            hasShield = false;
            graceInvulnerableRemaining = 0f;
            baseZ = 0f;

            Vector3 pos = transform.position;
            pos.x = fromX;
            pos.z = baseZ;
            transform.position = pos;
            transform.localRotation = Quaternion.identity;
        }

        public void TickController(float dt)
        {
            if (dt <= 0f) return;

            bool wasDashActive = dashRemaining > 0f;
            float postDashDt = dt;

            if (wasDashActive)
            {
                if (dt >= dashRemaining)
                {
                    postDashDt = dt - dashRemaining;
                    dashRemaining = 0f;
                    graceInvulnerableRemaining = Mathf.Max(graceInvulnerableRemaining, dashRecoveryGraceDuration);
                }
                else
                {
                    dashRemaining -= dt;
                    postDashDt = 0f;
                }
            }

            if (dashCooldownRemaining > 0f && postDashDt > 0f)
            {
                dashCooldownRemaining = Mathf.Max(0f, dashCooldownRemaining - postDashDt);
            }

            if (graceInvulnerableRemaining > 0f)
            {
                float graceDt = wasDashActive ? postDashDt : dt;
                if (graceDt > 0f)
                {
                    graceInvulnerableRemaining = Mathf.Max(0f, graceInvulnerableRemaining - graceDt);
                }
            }

            if (switching)
            {
                float duration = Mathf.Max(0.01f, EffectiveSwitchDuration);
                switchProgress += dt / duration;
                float clamped = Mathf.Clamp01(switchProgress);
                float eased = Mathf.SmoothStep(0f, 1f, clamped);

                Vector3 pos = transform.position;
                pos.x = Mathf.Lerp(fromX, LaneToX(targetLane), eased);
                transform.position = pos;

                float dirSign = targetLane > currentLane ? -1f : 1f;
                currentBankAngle = Mathf.Sin(clamped * Mathf.PI) * maxBankAngleDegrees * dirSign;

                if (switchProgress >= 1f)
                {
                    switching = false;
                    currentLane = targetLane;
                    currentBankAngle = 0f;

                    if (queuedDirection != 0)
                    {
                        int nextDir = queuedDirection;
                        queuedDirection = 0;
                        BeginSwitch(nextDir);
                    }
                }
            }
            else if (Mathf.Abs(currentBankAngle) > 0.001f)
            {
                currentBankAngle = Mathf.MoveTowards(currentBankAngle, 0f, dt * 240f);
            }

            Vector3 sledPos = transform.position;
            sledPos.z = baseZ + (DashIntensity * dashForwardLungeZ);
            transform.position = sledPos;
            transform.localRotation = Quaternion.Euler(0f, 0f, currentBankAngle);
        }

        public bool RequestLaneSwitch(int direction)
        {
            int normalized = direction < 0 ? -1 : (direction > 0 ? 1 : 0);
            if (normalized == 0) return false;

            if (!switching)
            {
                return BeginSwitch(normalized);
            }

            queuedDirection = normalized;
            return true;
        }

        public bool TryActivateDash()
        {
            if (!CanActivateDash) return false;

            dashRemaining = dashDuration;
            dashCooldownRemaining = dashCooldown;
            if (manager != null)
            {
                manager.NotifyImpactFeedback(ImpactFeedbackKind.OverdriveDash);
            }

            return true;
        }

        public bool GrantShield()
        {
            if (hasShield)
            {
                if (manager != null)
                {
                    manager.RegisterBeaconCollected();
                }

                return false;
            }

            hasShield = true;
            if (manager != null)
            {
                manager.RegisterShieldCollected();
            }

            return true;
        }

        /// <summary>
        /// Memproses benturan dengan rintangan. Mengembalikan true jika terjadi Game Over.
        /// </summary>
        public bool HandleObstacleHit(ObstacleBase obstacle)
        {
            if (obstacle == null || !obstacle.IsHazardActive) return false;

            if (IsDashActive && obstacle.CanBeBypassedByDash)
            {
                return false;
            }

            if (IsInvulnerable)
            {
                return false;
            }

            if (hasShield)
            {
                hasShield = false;
                graceInvulnerableRemaining = shieldGraceDuration;
                obstacle.DeactivateByShield();

                if (manager != null)
                {
                    manager.ResetStreakFromHit();
                    manager.NotifyImpactFeedback(ImpactFeedbackKind.ShieldAbsorbed);
                }

                return false;
            }

            if (manager != null)
            {
                manager.ResetStreakFromHit();
                manager.TriggerGameOver();
            }

            return true;
        }

        public bool EvaluateNearMiss(ObstacleBase obstacle)
        {
            if (obstacle == null || obstacle.NearMissAwarded || !obstacle.IsHazardActive)
            {
                return false;
            }

            float dz = Mathf.Abs(obstacle.transform.position.z - transform.position.z);
            if (dz > nearMissZWindow)
            {
                return false;
            }

            int effectiveLane = (switching && switchProgress >= 0.5f) ? targetLane : currentLane;
            if (obstacle.CoversLane(effectiveLane))
            {
                return false;
            }

            float playerX = transform.position.x;
            bool nearAnyCoveredLane = false;

            for (int lane = 0; lane < laneCount; lane++)
            {
                if (!obstacle.CoversLane(lane)) continue;

                float lateralDist = Mathf.Abs(playerX - LaneToX(lane));
                if (lateralDist >= laneSpacing * 0.45f && lateralDist <= nearMissMaxLateralDistance)
                {
                    nearAnyCoveredLane = true;
                    break;
                }
            }

            if (!nearAnyCoveredLane)
            {
                float centerDist = Mathf.Abs(playerX - obstacle.GetWorldCenterX());
                if (centerDist < laneSpacing * 0.45f || centerDist > nearMissMaxLateralDistance)
                {
                    return false;
                }
            }

            obstacle.MarkNearMissAwarded();
            if (manager != null)
            {
                manager.RegisterNearMiss();
            }

            return true;
        }

        private bool BeginSwitch(int direction)
        {
            int nextLane = Mathf.Clamp(currentLane + direction, 0, laneCount - 1);
            if (nextLane == currentLane) return false;

            targetLane = nextLane;
            fromX = transform.position.x;
            switchProgress = 0f;
            switching = true;

            float dirSign = targetLane > currentLane ? -1f : 1f;
            currentBankAngle = dirSign * maxBankAngleDegrees * 0.25f;

            if (manager != null)
            {
                manager.NotifyImpactFeedback(ImpactFeedbackKind.LaneSwitch);
            }

            return true;
        }

        private float LaneToX(int lane)
        {
            return (lane - (laneCount - 1) * 0.5f) * laneSpacing;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (manager != null && manager.CurrentState != GameRunState.Playing) return;

            if (other.TryGetComponent(out ObstacleBase obstacle))
            {
                HandleObstacleHit(obstacle);
                return;
            }

            if (other.TryGetComponent(out TelemetryBeaconPickup beacon))
            {
                if (beacon.TryCollect() && manager != null)
                {
                    manager.RegisterBeaconCollected();
                }

                return;
            }

            if (other.TryGetComponent(out AeroDeflectorPickup shield))
            {
                if (shield.TryCollect())
                {
                    GrantShield();
                }
            }
        }
    }
}
