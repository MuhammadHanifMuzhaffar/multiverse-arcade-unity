using System;
using UnityEngine;

namespace Multiverse.Games.AlpineProvingGround
{
    /// <summary>
    /// Peti ballast baja yang jatuh dari udara dengan telegraf decal 0,8 detik.
    /// Non-hazard saat masih turun di udara, dan aktif sebagai bahaya setelah mendarat di dek.
    /// </summary>
    public class BallastCrateObstacle : ObstacleBase
    {
        [SerializeField] private float telegraphDuration = 0.8f;
        [SerializeField] private float dropStartHeight = 16f;
        [SerializeField] private float landedY = 0.75f;

        private PoolManager poolManager;

        public override ObstacleKind Kind => ObstacleKind.BallastCrate;
        public override PoolKey PoolKey => PoolKey.BallastCrate;

        public float TelegraphDuration => telegraphDuration;
        public float ElapsedDropTime { get; private set; }
        public bool HasLanded { get; private set; }
        public GroundDecalTelegraph ActiveDecal { get; private set; }

        public event Action<BallastCrateObstacle> OnLanded;

        public void Configure(
            int lane,
            float laneSpacing,
            GroundDecalTelegraph decal = null,
            PoolManager targetPool = null)
        {
            LaneIndex = Mathf.Clamp(lane, 0, ObstaclePatternGenerator.LaneCount - 1);
            LaneSpacing = laneSpacing;
            ElapsedDropTime = 0f;
            HasLanded = false;
            IsHazardActive = false;
            WasDeactivatedByShield = false;
            poolManager = targetPool;
            ActiveDecal = decal;

            Vector3 pos = transform.position;
            pos.x = LaneToWorldX(LaneIndex, LaneSpacing);
            pos.y = dropStartHeight;
            transform.position = pos;

            if (ActiveDecal != null)
            {
                ActiveDecal.Configure(pos.x, pos.z, telegraphDuration);
            }
        }

        public override void TickObstacle(float dt, float trackSpeed)
        {
            base.TickObstacle(dt, trackSpeed);

            if (dt <= 0f || HasLanded) return;

            ElapsedDropTime += dt;
            float duration = Mathf.Max(0.01f, telegraphDuration);
            float t = Mathf.Clamp01(ElapsedDropTime / duration);

            Vector3 pos = transform.position;
            pos.y = Mathf.Lerp(dropStartHeight, landedY, t * t);
            transform.position = pos;

            if (ActiveDecal != null)
            {
                ActiveDecal.UpdateProgress(t, pos.z);
            }

            if (ElapsedDropTime >= duration)
            {
                HasLanded = true;
                IsHazardActive = true;
                pos.y = landedY;
                transform.position = pos;
                ReleaseDecal();
                OnLanded?.Invoke(this);
            }
        }

        public override void DeactivateByShield()
        {
            ReleaseDecal();
            base.DeactivateByShield();
        }

        public override void OnSpawnedFromPool()
        {
            base.OnSpawnedFromPool();
            ElapsedDropTime = 0f;
            HasLanded = false;
            IsHazardActive = false;
            ActiveDecal = null;
            poolManager = null;
        }

        public override void OnReturnedToPool()
        {
            ReleaseDecal();
            ElapsedDropTime = 0f;
            HasLanded = false;
            poolManager = null;
            base.OnReturnedToPool();
        }

        private void ReleaseDecal()
        {
            if (ActiveDecal == null) return;

            if (poolManager != null)
            {
                poolManager.Return(PoolKey.GroundDecal, ActiveDecal.gameObject);
            }
            else
            {
                ActiveDecal.gameObject.SetActive(false);
            }

            ActiveDecal = null;
        }
    }
}
