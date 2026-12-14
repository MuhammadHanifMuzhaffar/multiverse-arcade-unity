using UnityEngine;

namespace Multiverse.Games.AlpineProvingGround
{
    /// <summary>
    /// Kelas dasar rintangan Alpine Proving Ground dengan dukungan object pooling
    /// dan pelacakan Near-Miss anti-ganda.
    /// </summary>
    public abstract class ObstacleBase : MonoBehaviour, IPoolable
    {
        [SerializeField] private float despawnZ = -12f;

        public abstract ObstacleKind Kind { get; }
        public abstract PoolKey PoolKey { get; }
        public virtual bool CanBeBypassedByDash => true;

        public int LaneIndex { get; protected set; }
        public float LaneSpacing { get; protected set; } = 3.0f;
        public bool NearMissAwarded { get; private set; }
        public bool IsHazardActive { get; protected set; }
        public bool WasDeactivatedByShield { get; protected set; }

        public float DespawnZ
        {
            get => despawnZ;
            set => despawnZ = value;
        }

        public static float LaneToWorldX(int lane, float spacing = 3.0f)
        {
            return (lane - 1) * spacing;
        }

        public void MarkNearMissAwarded()
        {
            NearMissAwarded = true;
        }

        public void ResetNearMiss()
        {
            NearMissAwarded = false;
        }

        public virtual bool CoversLane(int lane)
        {
            return IsHazardActive && lane == LaneIndex;
        }

        public virtual float GetWorldCenterX()
        {
            return transform.position.x;
        }

        public virtual void TickObstacle(float dt, float trackSpeed)
        {
            if (dt <= 0f || trackSpeed <= 0f) return;

            Vector3 pos = transform.position;
            pos.z -= trackSpeed * dt;
            transform.position = pos;
        }

        public bool ShouldDespawn()
        {
            return transform.position.z <= despawnZ;
        }

        public virtual void DeactivateByShield()
        {
            IsHazardActive = false;
            WasDeactivatedByShield = true;
            gameObject.SetActive(false);
        }

        public virtual void OnSpawnedFromPool()
        {
            NearMissAwarded = false;
            WasDeactivatedByShield = false;
            IsHazardActive = true;
        }

        public virtual void OnReturnedToPool()
        {
            NearMissAwarded = false;
            WasDeactivatedByShield = false;
            IsHazardActive = false;
        }
    }
}
