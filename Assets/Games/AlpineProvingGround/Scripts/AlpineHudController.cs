using System;
using UnityEngine;
using UnityEngine.UI;

namespace Multiverse.Games.AlpineProvingGround
{
    /// <summary>
    /// Kontroler HUD Flight-Test Telemetry uGUI dengan zero-allocation dirty-checking
    /// dan string pre-cached.
    /// </summary>
    public class AlpineHudController : MonoBehaviour
    {
        private static readonly string[] StreakLabels = { "x1", "x2", "x3", "x4" };
        private static readonly string[] CooldownLabels =
        {
            "COOLDOWN 0s",
            "COOLDOWN 1s",
            "COOLDOWN 2s",
            "COOLDOWN 3s",
            "COOLDOWN 4s",
            "COOLDOWN 5s",
            "COOLDOWN 6s",
            "COOLDOWN 7s",
            "COOLDOWN 8s",
            "COOLDOWN 9s",
            "COOLDOWN 10s"
        };

        private const string OverdriveReadyLabel = "OVERDRIVE READY [SPACE]";
        private const string OverdriveActiveLabel = "OVERDRIVE NOS AKTIF";
        private const string ShieldOnlineLabel = "DEFLECTOR ONLINE";
        private const string ShieldOfflineLabel = "DEFLECTOR OFFLINE";
        private const string SurgeStage1Label = "CLEAR SURGE // SEKTOR 1";
        private const string SurgeStage2Label = "CLEAR SURGE // SEKTOR 2";
        private const string SurgeStage3Label = "CLEAR SURGE // SEKTOR 3";
        private const string SurgeStage4Label = "CLEAR SURGE // SEKTOR 4";

        private const string CalloutNearMiss = "AERO-SKIM NEAR-MISS!";
        private const string CalloutBeacon = "TELEMETRY BEACON +50";
        private const string CalloutDash = "OVERDRIVE NOS AKTIF!";
        private const string CalloutShieldOn = "AERO-DEFLECTOR ONLINE";
        private const string CalloutShieldAbsorb = "BENTURAN DISERAP PERISAI";
        private const string CalloutSurgeStart = "CLEAR SURGE — ZONA BONUS";

        private static readonly Color OverdriveActiveFillColor = new Color(0.298f, 0.878f, 0.941f, 1f);
        private static readonly Color OverdriveReadyFillColor = new Color(0.220f, 0.639f, 0.820f, 1f);
        private static readonly Color OverdriveCooldownFillColor = new Color(0.392f, 0.455f, 0.525f, 1f);
        private static readonly Color SpeedNormalColor = new Color(0.220f, 0.639f, 0.820f, 1f); // #38A3D1
        private static readonly Color SpeedBoostColor = new Color(0.949f, 0.663f, 0.000f, 1f); // #F2A900

        [Header("Referensi Runtime")]
        [SerializeField] private AlpineProvingGroundManager manager;
        [SerializeField] private AeroSledController aeroSled;
        [SerializeField] private float dashCooldownTotalSeconds = 5.0f;
        [SerializeField] private float calloutDurationSeconds = 1.6f;

        [Header("Referensi UI Telemetry")]
        [SerializeField] private Text distanceText;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text speedText;
        [SerializeField] private Text streakText;
        [SerializeField] private Text overdriveStatusText;
        [SerializeField] private Image overdriveFillImage;
        [SerializeField] private Text shieldStatusText;
        [SerializeField] private GameObject clearSurgeBanner;
        [SerializeField] private Text clearSurgeText;
        [SerializeField] private GameObject calloutContainer;
        [SerializeField] private Text calloutText;

        private AlpineProvingGroundManager subscribedManager;
        private Action<ImpactFeedbackKind> impactFeedbackHandler;

        private int lastDistanceInt = -1;
        private int lastScoreInt = -1;
        private int lastSpeedInt = -1;
        private int lastSpeedBoostState = -1;
        private int lastStreak = -1;
        private int lastDashState = -1;
        private int lastFillColorState = -1;
        private int lastCooldownCeil = -1;
        private int lastShieldState = -1;
        private int lastSurgeActive = -1;
        private int lastSurgeStage = -1;

        private float calloutRemaining;
        private Color calloutBaseColor = Color.white;
        private bool calloutColorInitialized;

        private void Awake()
        {
            impactFeedbackHandler = HandleImpactFeedback;
            InitCalloutState();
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

        public void BindRuntime(AlpineProvingGroundManager targetManager, AeroSledController targetSled)
        {
            if (targetManager != null) manager = targetManager;
            if (targetSled != null) aeroSled = targetSled;

            if (impactFeedbackHandler == null)
            {
                impactFeedbackHandler = HandleImpactFeedback;
            }

            SubscribeManager();
            InvalidateCache();
            SyncHud(0f);
        }

        public void Configure(
            AlpineProvingGroundManager targetManager,
            AeroSledController targetSled,
            Text distance,
            Text score,
            Text speed,
            Text streak,
            Text overdriveStatus,
            Image overdriveFill,
            Text shieldStatus,
            GameObject surgeBanner,
            Text surgeText,
            Text callout,
            GameObject calloutRoot = null)
        {
            manager = targetManager;
            aeroSled = targetSled;
            distanceText = distance;
            scoreText = score;
            speedText = speed;
            streakText = streak;
            overdriveStatusText = overdriveStatus;
            overdriveFillImage = overdriveFill;
            shieldStatusText = shieldStatus;
            clearSurgeBanner = surgeBanner;
            clearSurgeText = surgeText;
            calloutText = callout;
            calloutContainer = calloutRoot;

            InitCalloutState();
            BindRuntime(targetManager, targetSled);
        }

        public void InvalidateCache()
        {
            lastDistanceInt = -1;
            lastScoreInt = -1;
            lastSpeedInt = -1;
            lastSpeedBoostState = -1;
            lastStreak = -1;
            lastDashState = -1;
            lastFillColorState = -1;
            lastCooldownCeil = -1;
            lastShieldState = -1;
            lastSurgeActive = -1;
            lastSurgeStage = -1;
        }

        public void SyncHud(float unscaledDt)
        {
            if (manager == null) return;

            ScoreTracker tracker = manager.ScoreTracker;

            if (distanceText != null)
            {
                int distInt = Mathf.FloorToInt(tracker.DistanceMeters);
                if (distInt != lastDistanceInt)
                {
                    lastDistanceInt = distInt;
                    distanceText.text = $"{distInt} m";
                }
            }

            if (scoreText != null)
            {
                int scoreInt = tracker.TotalScore;
                if (scoreInt != lastScoreInt)
                {
                    lastScoreInt = scoreInt;
                    scoreText.text = $"SKOR: {scoreInt}";
                }
            }

            if (speedText != null)
            {
                int speedInt = Mathf.RoundToInt(manager.CurrentSpeed);
                if (speedInt != lastSpeedInt)
                {
                    lastSpeedInt = speedInt;
                    speedText.text = $"{speedInt} m/s";
                }

                int speedBoostState = (aeroSled != null && aeroSled.IsDashActive) ? 1 : 0;
                if (speedBoostState != lastSpeedBoostState)
                {
                    lastSpeedBoostState = speedBoostState;
                    speedText.color = speedBoostState == 1 ? SpeedBoostColor : SpeedNormalColor;
                }
            }

            if (streakText != null)
            {
                int streak = Mathf.Clamp(tracker.StreakMultiplier, 1, StreakLabels.Length);
                if (streak != lastStreak)
                {
                    lastStreak = streak;
                    streakText.text = StreakLabels[streak - 1];
                }
            }

            SyncOverdriveUi();
            SyncShieldUi();
            SyncClearSurgeUi();
            TickCallout(unscaledDt);
        }

        private void SyncOverdriveUi()
        {
            if (aeroSled == null) return;

            int state;
            int cooldownCeil = 0;
            float fillAmount;

            if (aeroSled.IsDashActive)
            {
                state = 1;
                fillAmount = aeroSled.DashNormalizedRemaining;
            }
            else if (aeroSled.CanActivateDash)
            {
                state = 0;
                fillAmount = 1f;
            }
            else
            {
                state = 2;
                float rem = aeroSled.DashCooldownRemainingSeconds;
                cooldownCeil = Mathf.Clamp(Mathf.CeilToInt(rem), 0, CooldownLabels.Length - 1);
                float cooldownTotal = aeroSled.DashCooldownDuration > 0.1f
                    ? aeroSled.DashCooldownDuration
                    : Mathf.Max(0.1f, dashCooldownTotalSeconds);
                fillAmount = Mathf.Clamp01(1f - (rem / cooldownTotal));
            }

            if (overdriveFillImage != null)
            {
                if (overdriveFillImage.type == Image.Type.Filled)
                {
                    overdriveFillImage.fillAmount = fillAmount;
                }
                else
                {
                    RectTransform fillRt = overdriveFillImage.rectTransform;
                    Vector2 maxAnchor = fillRt.anchorMax;
                    maxAnchor.x = fillAmount;
                    fillRt.anchorMax = maxAnchor;
                }

                if (state != lastFillColorState)
                {
                    lastFillColorState = state;
                    if (state == 1) overdriveFillImage.color = OverdriveActiveFillColor;
                    else if (state == 0) overdriveFillImage.color = OverdriveReadyFillColor;
                    else overdriveFillImage.color = OverdriveCooldownFillColor;
                }
            }

            if (overdriveStatusText != null && (state != lastDashState || cooldownCeil != lastCooldownCeil))
            {
                lastDashState = state;
                lastCooldownCeil = cooldownCeil;

                if (state == 0) overdriveStatusText.text = OverdriveReadyLabel;
                else if (state == 1) overdriveStatusText.text = OverdriveActiveLabel;
                else overdriveStatusText.text = CooldownLabels[cooldownCeil];
            }
        }

        private void SyncShieldUi()
        {
            if (aeroSled == null || shieldStatusText == null) return;

            int shieldState = aeroSled.HasShield ? 1 : 0;
            if (shieldState != lastShieldState)
            {
                lastShieldState = shieldState;
                shieldStatusText.text = shieldState == 1 ? ShieldOnlineLabel : ShieldOfflineLabel;
            }
        }

        private void SyncClearSurgeUi()
        {
            ClearSurgeController surge = manager.ClearSurge;
            if (surge == null) return;

            int activeInt = surge.IsSurgeActive ? 1 : 0;
            if (clearSurgeBanner != null && activeInt != lastSurgeActive)
            {
                lastSurgeActive = activeInt;
                clearSurgeBanner.SetActive(activeInt == 1);
            }

            if (clearSurgeText != null && surge.StageIndex != lastSurgeStage)
            {
                lastSurgeStage = surge.StageIndex;
                int mod = ((Mathf.Max(1, surge.StageIndex) - 1) % 4);
                switch (mod)
                {
                    case 0: clearSurgeText.text = SurgeStage1Label; break;
                    case 1: clearSurgeText.text = SurgeStage2Label; break;
                    case 2: clearSurgeText.text = SurgeStage3Label; break;
                    default: clearSurgeText.text = SurgeStage4Label; break;
                }
            }
        }

        private void HandleImpactFeedback(ImpactFeedbackKind kind)
        {
            if (calloutText == null) return;

            string msg = null;
            switch (kind)
            {
                case ImpactFeedbackKind.NearMiss:
                    msg = CalloutNearMiss;
                    break;
                case ImpactFeedbackKind.BeaconCollected:
                    msg = CalloutBeacon;
                    break;
                case ImpactFeedbackKind.OverdriveDash:
                    msg = CalloutDash;
                    break;
                case ImpactFeedbackKind.ShieldCollected:
                    msg = CalloutShieldOn;
                    break;
                case ImpactFeedbackKind.ShieldAbsorbed:
                    msg = CalloutShieldAbsorb;
                    break;
                case ImpactFeedbackKind.ClearSurgeStart:
                    msg = CalloutSurgeStart;
                    break;
            }

            if (msg == null) return;

            InitCalloutState();
            calloutText.text = msg;
            calloutRemaining = Mathf.Max(0.1f, calloutDurationSeconds);
            calloutText.color = calloutBaseColor;
            GameObject targetVis = calloutContainer != null ? calloutContainer : calloutText.gameObject;
            if (!targetVis.activeSelf)
            {
                targetVis.SetActive(true);
            }
            if (!calloutText.gameObject.activeSelf)
            {
                calloutText.gameObject.SetActive(true);
            }
        }

        private void TickCallout(float unscaledDt)
        {
            if (calloutText == null) return;

            GameObject targetVis = calloutContainer != null ? calloutContainer : calloutText.gameObject;
            if (calloutRemaining <= 0f)
            {
                if (targetVis.activeSelf)
                {
                    targetVis.SetActive(false);
                }
                return;
            }

            if (unscaledDt > 0f)
            {
                calloutRemaining = Mathf.Max(0f, calloutRemaining - unscaledDt);
            }

            float alpha = Mathf.Clamp01(calloutRemaining / Mathf.Max(0.1f, calloutDurationSeconds));
            Color c = calloutBaseColor;
            c.a = calloutBaseColor.a * alpha;
            calloutText.color = c;

            if (calloutRemaining <= 0f)
            {
                targetVis.SetActive(false);
            }
        }

        private void InitCalloutState()
        {
            if (calloutColorInitialized || calloutText == null) return;

            calloutBaseColor = calloutText.color;
            if (calloutBaseColor.a <= 0.01f)
            {
                calloutBaseColor.a = 1f;
            }

            calloutColorInitialized = true;
            GameObject targetVis = calloutContainer != null ? calloutContainer : calloutText.gameObject;
            targetVis.SetActive(false);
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
