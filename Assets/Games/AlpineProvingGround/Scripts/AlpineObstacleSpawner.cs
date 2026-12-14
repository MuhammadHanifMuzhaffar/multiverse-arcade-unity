using UnityEngine;

namespace Multiverse.Games.AlpineProvingGround
{
    /// <summary>
    /// Memunculkan balok rintangan dari tabel pola tetap (PRD 6.1).
    /// Tidak pernah menutup semua lajur sekaligus. Jarak antar pola mengecil
    /// seiring kecepatan naik (12 -> 6 unit). Pickup muncul rata-rata tiap 25 detik.
    /// </summary>
    public class AlpineObstacleSpawner : MonoBehaviour
    {
        [SerializeField] private AlpineProvingGroundManager manager;

        [Header("Template (objek di scene, boleh non-aktif)")]
        [SerializeField] private Transform obstacleTemplate;
        [SerializeField] private Transform pickupTemplate;
        [SerializeField] private Transform laneTickTemplate;

        [Header("Lajur")]
        [SerializeField] private float laneWidth = 2.5f;
        [SerializeField] private int laneCount = 3;
        [SerializeField] private float spawnZ = 60f;

        [Header("Kurva Kesulitan")]
        [SerializeField] private float startGap = 12f;
        [SerializeField] private float minGap = 6f;
        [SerializeField] private float baseSpeed = 15f;
        [SerializeField] private float maxSpeed = 40f;
        [SerializeField] private float warmupSeconds = 1.5f;

        [Header("Pickup dan Dekor")]
        [SerializeField] private float pickupInterval = 25f;
        [SerializeField] private float tickSpacing = 4f;

        // Delapan pola: satu lajur, dua lajur. Zig-zag muncul dari pola berurutan.
        private static readonly int[][] Patterns =
        {
            new[] { 0 }, new[] { 1 }, new[] { 2 },
            new[] { 0, 1 }, new[] { 1, 2 }, new[] { 0, 2 },
            new[] { 0 }, new[] { 2 }
        };

        private float distanceSinceSpawn;
        private float gapTarget;
        private float pickupTimer;
        private float tickDistance;
        private float elapsed;

        private void Start()
        {
            gapTarget = startGap;
            pickupTimer = pickupInterval;
        }

        private void Update()
        {
            if (manager == null || manager.IsGameOver) return;

            float speed = manager.CurrentSpeed;
            float step = speed * Time.deltaTime;
            elapsed += Time.deltaTime;

            // Garis melintang yang bergerak agar laju terasa.
            tickDistance += step;
            if (laneTickTemplate != null && tickDistance >= tickSpacing)
            {
                tickDistance -= tickSpacing;
                Spawn(laneTickTemplate, new Vector3(0f, 0.01f, spawnZ));
            }

            if (elapsed < warmupSeconds) return;

            distanceSinceSpawn += step;
            if (distanceSinceSpawn >= gapTarget)
            {
                distanceSinceSpawn = 0f;
                SpawnPattern();
                float ratio = Mathf.InverseLerp(baseSpeed, maxSpeed, speed);
                gapTarget = Mathf.Lerp(startGap, minGap, ratio);
            }

            pickupTimer -= Time.deltaTime;
            if (pickupTemplate != null && pickupTimer <= 0f)
            {
                pickupTimer = pickupInterval * Random.Range(0.8f, 1.2f);
                int lane = Random.Range(0, laneCount);
                Spawn(pickupTemplate, new Vector3(LaneX(lane), 0.6f, spawnZ + gapTarget * 0.5f));
            }
        }

        private void SpawnPattern()
        {
            if (obstacleTemplate == null) return;

            int[] pattern = Patterns[Random.Range(0, Patterns.Length)];
            if (pattern.Length >= laneCount) return; // jaminan: tidak semua lajur tertutup

            foreach (int lane in pattern)
            {
                if (lane >= laneCount) continue;
                Spawn(obstacleTemplate, new Vector3(LaneX(lane), 0.75f, spawnZ));
            }
        }

        private void Spawn(Transform template, Vector3 position)
        {
            Transform instance = Instantiate(template, position, template.rotation, transform);
            instance.gameObject.SetActive(true);

            AlpineScroller scroller = instance.GetComponent<AlpineScroller>();
            if (scroller == null) scroller = instance.gameObject.AddComponent<AlpineScroller>();
            scroller.Init(manager);
        }

        private float LaneX(int lane)
        {
            return (lane - (laneCount - 1) * 0.5f) * laneWidth;
        }
    }
}
