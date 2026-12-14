using UnityEngine;

namespace Multiverse.Games.AlpineProvingGround
{
    /// <summary>
    /// Palang baja hidrolik yang menutup 1 atau 2 lajur dan dapat ditembus Phase Dash.
    /// </summary>
    public class HydraulicBlastGateObstacle : ObstacleBase
    {
        [Header("Referensi Visual & Hitbox")]
        [SerializeField] private Transform gateBeamTransform;
        [SerializeField] private Transform leftPostTransform;
        [SerializeField] private Transform rightPostTransform;
        [SerializeField] private BoxCollider gateCollider;
        [SerializeField] private float singleLaneWidth = 2.7f;
        [SerializeField] private float twoLaneWidth = 5.7f;

        public override ObstacleKind Kind => ObstacleKind.HydraulicBlastGate;
        public override PoolKey PoolKey => PoolKey.HydraulicBlastGate;
        public override bool CanBeBypassedByDash => true;

        public int StartLane { get; private set; }
        public int SpanLanes { get; private set; } = 1;

        private void Awake()
        {
            if (gateCollider == null)
            {
                TryGetComponent(out gateCollider);
            }
        }

        public void SetVisualReferences(
            Transform beamTransform,
            BoxCollider boxCollider,
            Transform leftPost = null,
            Transform rightPost = null)
        {
            gateBeamTransform = beamTransform;
            gateCollider = boxCollider;
            leftPostTransform = leftPost;
            rightPostTransform = rightPost;
        }

        public void Configure(int startLane, int spanLanes, float laneSpacing)
        {
            StartLane = Mathf.Clamp(startLane, 0, ObstaclePatternGenerator.LaneCount - 1);
            SpanLanes = Mathf.Clamp(spanLanes, 1, 2);
            if (StartLane + SpanLanes > ObstaclePatternGenerator.LaneCount)
            {
                SpanLanes = ObstaclePatternGenerator.LaneCount - StartLane;
            }

            LaneIndex = StartLane;
            LaneSpacing = laneSpacing;
            IsHazardActive = true;
            WasDeactivatedByShield = false;

            float leftX = LaneToWorldX(StartLane, LaneSpacing);
            float rightX = LaneToWorldX(StartLane + SpanLanes - 1, LaneSpacing);

            Vector3 pos = transform.position;
            pos.x = (leftX + rightX) * 0.5f;
            transform.position = pos;

            SyncWidthToSpan();
        }

        public override bool CoversLane(int lane)
        {
            return IsHazardActive && lane >= StartLane && lane < StartLane + SpanLanes;
        }

        public override void OnSpawnedFromPool()
        {
            base.OnSpawnedFromPool();
            StartLane = 0;
            SpanLanes = 1;
            SyncWidthToSpan();
        }

        public override void OnReturnedToPool()
        {
            StartLane = 0;
            SpanLanes = 1;
            SyncWidthToSpan();
            base.OnReturnedToPool();
        }

        private void SyncWidthToSpan()
        {
            float targetWidth = SpanLanes >= 2 ? twoLaneWidth : singleLaneWidth;

            if (gateBeamTransform != null)
            {
                Vector3 scale = gateBeamTransform.localScale;
                scale.x = targetWidth;
                gateBeamTransform.localScale = scale;
            }

            if (gateCollider != null)
            {
                Vector3 size = gateCollider.size;
                size.x = targetWidth;
                gateCollider.size = size;
            }

            float halfSpan = targetWidth * 0.5f;
            if (leftPostTransform != null)
            {
                Vector3 lp = leftPostTransform.localPosition;
                lp.x = -halfSpan;
                leftPostTransform.localPosition = lp;
            }

            if (rightPostTransform != null)
            {
                Vector3 rp = rightPostTransform.localPosition;
                rp.x = halfSpan;
                rightPostTransform.localPosition = rp;
            }
        }
    }
}
