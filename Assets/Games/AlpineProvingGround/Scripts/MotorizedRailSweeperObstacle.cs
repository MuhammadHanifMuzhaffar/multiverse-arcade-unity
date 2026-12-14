using UnityEngine;

namespace Multiverse.Games.AlpineProvingGround
{
    /// <summary>
    /// Kereta inspeksi rel bermotor yang bergeser berirama secara sinusoidal antara dua lajur.
    /// </summary>
    public class MotorizedRailSweeperObstacle : ObstacleBase
    {
        public override ObstacleKind Kind => ObstacleKind.MotorizedRailSweeper;
        public override PoolKey PoolKey => PoolKey.MotorizedRailSweeper;

        public int LaneA { get; private set; }
        public int LaneB { get; private set; }
        public float Frequency { get; private set; } = 1.5f;
        public float InitialPhase { get; private set; }
        public float ElapsedTime { get; private set; }
        public int CurrentEffectiveLane { get; private set; }

        public void Configure(
            int laneA,
            int laneB,
            float laneSpacing,
            float frequency,
            float initialPhase)
        {
            LaneA = Mathf.Clamp(laneA, 0, ObstaclePatternGenerator.LaneCount - 1);
            LaneB = Mathf.Clamp(laneB, 0, ObstaclePatternGenerator.LaneCount - 1);
            LaneSpacing = laneSpacing;
            Frequency = Mathf.Max(0.1f, frequency);
            InitialPhase = initialPhase;
            ElapsedTime = 0f;
            IsHazardActive = true;
            WasDeactivatedByShield = false;

            UpdateLateralPosition();
        }

        public override void TickObstacle(float dt, float trackSpeed)
        {
            base.TickObstacle(dt, trackSpeed);

            if (dt <= 0f) return;

            ElapsedTime += dt;
            UpdateLateralPosition();
        }

        public override bool CoversLane(int lane)
        {
            if (!IsHazardActive || lane < 0 || lane >= ObstaclePatternGenerator.LaneCount)
            {
                return false;
            }

            if (lane == CurrentEffectiveLane) return true;

            float laneX = LaneToWorldX(lane, LaneSpacing);
            return Mathf.Abs(laneX - transform.position.x) <= LaneSpacing * 0.4f;
        }

        public override void OnSpawnedFromPool()
        {
            base.OnSpawnedFromPool();
            LaneA = 0;
            LaneB = 1;
            Frequency = 1.5f;
            InitialPhase = 0f;
            ElapsedTime = 0f;
            CurrentEffectiveLane = 0;
        }

        public override void OnReturnedToPool()
        {
            ElapsedTime = 0f;
            base.OnReturnedToPool();
        }

        private void UpdateLateralPosition()
        {
            float t = 0.5f + 0.5f * Mathf.Sin(InitialPhase + ElapsedTime * Frequency * Mathf.PI * 2f);
            float xA = LaneToWorldX(LaneA, LaneSpacing);
            float xB = LaneToWorldX(LaneB, LaneSpacing);

            Vector3 pos = transform.position;
            pos.x = Mathf.Lerp(xA, xB, t);
            transform.position = pos;

            CurrentEffectiveLane = t < 0.5f ? LaneA : LaneB;
            LaneIndex = CurrentEffectiveLane;
        }
    }
}
