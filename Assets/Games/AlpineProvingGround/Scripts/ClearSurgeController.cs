using System;
using UnityEngine;

namespace Multiverse.Games.AlpineProvingGround
{
    /// <summary>
    /// Mengelola fase zona bonus Clear Surge setiap kelipatan 1.000 m
    /// beserta deretan melengkung Telemetry Data Beacon dan pergeseran tahap visual.
    /// </summary>
    public sealed class ClearSurgeController
    {
        private static readonly int[] CurvedBeaconLanes = { 0, 1, 2, 1 };

        private readonly float milestoneIntervalMeters;
        private readonly float surgeDurationSeconds;
        private readonly float beaconIntervalSeconds;

        private float beaconTimer;
        private int beaconStepIndex;

        public bool IsSurgeActive { get; private set; }
        public int StageIndex { get; private set; }
        public float NextMilestoneMeters { get; private set; }
        public float RemainingSeconds { get; private set; }
        public float CurrentEnvironmentBlend { get; private set; }

        public float NormalizedProgress
        {
            get
            {
                if (!IsSurgeActive || surgeDurationSeconds <= 0f) return 0f;
                return Mathf.Clamp01(1f - (RemainingSeconds / surgeDurationSeconds));
            }
        }

        public event Action<int> OnSurgeStarted;
        public event Action<int> OnSurgeEnded;
        public event Action<int> OnSurgeBeaconDue;

        public ClearSurgeController(
            float milestoneInterval = 1000f,
            float surgeDuration = 4.5f,
            float beaconInterval = 0.45f)
        {
            milestoneIntervalMeters = Mathf.Max(100f, milestoneInterval);
            surgeDurationSeconds = Mathf.Max(0.5f, surgeDuration);
            beaconIntervalSeconds = Mathf.Max(0.1f, beaconInterval);
            Reset();
        }

        public void Reset()
        {
            IsSurgeActive = false;
            StageIndex = 0;
            NextMilestoneMeters = milestoneIntervalMeters;
            RemainingSeconds = 0f;
            CurrentEnvironmentBlend = 0f;
            beaconTimer = 0f;
            beaconStepIndex = 0;
        }

        public void Tick(float dt, float currentDistanceMeters)
        {
            if (dt < 0f) return;

            if (!IsSurgeActive)
            {
                if (currentDistanceMeters >= NextMilestoneMeters)
                {
                    IsSurgeActive = true;
                    StageIndex++;
                    while (NextMilestoneMeters <= currentDistanceMeters)
                    {
                        NextMilestoneMeters += milestoneIntervalMeters;
                    }

                    RemainingSeconds = surgeDurationSeconds;
                    beaconTimer = 0f;
                    OnSurgeStarted?.Invoke(StageIndex);
                }
            }

            if (!IsSurgeActive) return;

            if (dt > 0f)
            {
                float targetBlend = (StageIndex % 4) / 3f;
                CurrentEnvironmentBlend = Mathf.MoveTowards(
                    CurrentEnvironmentBlend,
                    targetBlend,
                    dt / surgeDurationSeconds);

                RemainingSeconds -= dt;
                beaconTimer -= dt;

                while (beaconTimer <= 0f && RemainingSeconds > 0f)
                {
                    int lane = CurvedBeaconLanes[beaconStepIndex % CurvedBeaconLanes.Length];
                    beaconStepIndex++;
                    beaconTimer += beaconIntervalSeconds;
                    OnSurgeBeaconDue?.Invoke(lane);
                }

                if (RemainingSeconds <= 0f)
                {
                    RemainingSeconds = 0f;
                    IsSurgeActive = false;
                    OnSurgeEnded?.Invoke(StageIndex);
                }
            }
        }
    }
}
