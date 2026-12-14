using UnityEngine;

namespace Multiverse.Games.AlpineProvingGround
{
    /// <summary>
    /// Kapsul Telemetry Data Beacon (+50 * multiplier skor) dengan flag anti-ambil ganda.
    /// </summary>
    public class TelemetryBeaconPickup : MonoBehaviour, IPoolable
    {
        [SerializeField] private float spinDegreesPerSecond = 90f;
        [SerializeField] private float despawnZ = -12f;

        public int LaneIndex { get; private set; }
        public bool IsCollected { get; private set; }

        public void Configure(int lane, float laneSpacing, float heightY = 0.7f)
        {
            LaneIndex = Mathf.Clamp(lane, 0, ObstaclePatternGenerator.LaneCount - 1);
            IsCollected = false;

            Vector3 pos = transform.position;
            pos.x = ObstacleBase.LaneToWorldX(LaneIndex, laneSpacing);
            pos.y = heightY;
            transform.position = pos;
        }

        public bool TryCollect()
        {
            if (IsCollected) return false;

            IsCollected = true;
            gameObject.SetActive(false);
            return true;
        }

        public void TickPickup(float dt, float trackSpeed)
        {
            if (dt <= 0f) return;

            if (trackSpeed > 0f)
            {
                Vector3 pos = transform.position;
                pos.z -= trackSpeed * dt;
                transform.position = pos;
            }

            transform.Rotate(0f, spinDegreesPerSecond * dt, 0f, Space.World);
        }

        public bool ShouldDespawn()
        {
            return transform.position.z <= despawnZ;
        }

        public void OnSpawnedFromPool()
        {
            IsCollected = false;
        }

        public void OnReturnedToPool()
        {
            IsCollected = false;
        }
    }
}
