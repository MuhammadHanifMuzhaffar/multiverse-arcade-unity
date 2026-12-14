using System.Collections.Generic;
using UnityEngine;

namespace Multiverse.Games.AlpineProvingGround
{
    /// <summary>
    /// Mengelola segmen jembatan modular Alpine Proving Ground menggunakan PoolManager.
    /// Menggeser segmen sepanjang -Z dan me-recycle tanpa alokasi saat runtime.
    /// </summary>
    public class TrackPoolScroller : MonoBehaviour
    {
        [SerializeField] private AlpineProvingGroundManager manager;
        [SerializeField] private PoolManager poolManager;
        [SerializeField] private int segmentCount = 8;
        [SerializeField] private float segmentLength = 20f;
        [SerializeField] private float startZ = -20f;

        private readonly List<Transform> activeSegments = new List<Transform>(16);

        public int ActiveSegmentCount => activeSegments.Count;
        public int RecycleCount { get; private set; }
        public float SegmentLength => segmentLength;

        public void Configure(
            AlpineProvingGroundManager targetManager,
            PoolManager targetPool,
            int count = -1,
            float length = -1f,
            float? initialZ = null)
        {
            if (targetManager != null) manager = targetManager;
            if (targetPool != null) poolManager = targetPool;
            if (count > 0) segmentCount = Mathf.Max(2, count);
            if (length > 0f) segmentLength = Mathf.Max(1f, length);
            if (initialZ.HasValue) startZ = initialZ.Value;
        }

        public void ResetTrack()
        {
            if (poolManager != null)
            {
                for (int i = activeSegments.Count - 1; i >= 0; i--)
                {
                    Transform seg = activeSegments[i];
                    if (seg != null)
                    {
                        poolManager.Return(PoolKey.TrackSegment, seg.gameObject);
                    }
                }
            }

            activeSegments.Clear();
            RecycleCount = 0;

            if (poolManager == null) return;

            poolManager.PrewarmConfiguredPools();

            for (int i = 0; i < segmentCount; i++)
            {
                Vector3 pos = new Vector3(0f, 0f, startZ + (i * segmentLength));
                GameObject segGo = poolManager.Spawn(PoolKey.TrackSegment, pos, Quaternion.identity);
                if (segGo != null)
                {
                    activeSegments.Add(segGo.transform);
                }
            }
        }

        public void TickTrack(float dt)
        {
            if (dt <= 0f || manager == null || activeSegments.Count == 0) return;

            float moveZ = manager.CurrentSpeed * dt;
            if (moveZ <= 0f) return;

            float maxZ = float.MinValue;
            for (int i = 0; i < activeSegments.Count; i++)
            {
                Transform seg = activeSegments[i];
                if (seg == null) continue;

                Vector3 pos = seg.position;
                pos.z -= moveZ;
                seg.position = pos;

                if (pos.z > maxZ)
                {
                    maxZ = pos.z;
                }
            }

            float recycleThreshold = -segmentLength;
            for (int i = 0; i < activeSegments.Count; i++)
            {
                Transform seg = activeSegments[i];
                if (seg == null) continue;

                Vector3 pos = seg.position;
                if (pos.z <= recycleThreshold)
                {
                    while (pos.z <= recycleThreshold)
                    {
                        pos.z = maxZ + segmentLength;
                        maxZ = pos.z;
                        RecycleCount++;
                    }

                    seg.position = pos;
                }
            }
        }
    }
}
