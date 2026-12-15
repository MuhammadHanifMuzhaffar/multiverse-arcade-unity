using System.Collections.Generic;
using UnityEngine;

namespace Multiverse.Games.DeepSeaExplorer
{
    // [ISI] Sistem spawn chunk level vertikal secara endless di bawah kapal selam menggunakan Object Pooling sederhana.
    // [INPUT -> OUTPUT] Posisi Y submarineTransform -> mengambil/menginstansiasi chunk di bawah kapal dan mendaur ulang chunk yang jauh di atas kapal.
    // [BISA DIUBAH] chunkPrefabs, chunkHeight, firstChunkOffsetY, spawnAheadDistance, recycleAboveDistance, dan initialPoolPerPrefab di Inspector.
    public class LevelChunkSpawner : MonoBehaviour
    {
        private sealed class PooledChunk
        {
            public int PrefabIndex;
            public GameObject Instance;
            public CollectibleItem[] Collectibles;
            public HazardObstacle[] Hazards;

            public void ResetContents()
            {
                for (int i = 0; i < Collectibles.Length; i++)
                {
                    if (Collectibles[i] != null) Collectibles[i].gameObject.SetActive(true);
                }

                for (int i = 0; i < Hazards.Length; i++)
                {
                    if (Hazards[i] != null) Hazards[i].gameObject.SetActive(true);
                }
            }
        }

        [Header("Referensi")]
        [SerializeField] private Transform submarineTransform;
        [SerializeField] private GameObject[] chunkPrefabs;

        [Header("Konfigurasi Spawning & Pooling")]
        [SerializeField] private float chunkHeight = 20f;
        [SerializeField] private float firstChunkOffsetY = -15f;
        [SerializeField] private float spawnAheadDistance = 45f;
        [SerializeField] private float recycleAboveDistance = 30f;
        [SerializeField] private int initialPoolPerPrefab = 2;

        private readonly List<Queue<PooledChunk>> pools = new List<Queue<PooledChunk>>();
        private readonly List<PooledChunk> activeChunks = new List<PooledChunk>();

        private float nextSpawnY;
        private int lastPrefabIndex = -1;
        private bool isInitialized;

        private void Awake()
        {
            if (submarineTransform == null)
            {
                SubmarineController sub = FindObjectOfType<SubmarineController>();
                if (sub != null) submarineTransform = sub.transform;
            }
        }

        // [ISI] Membuat pool awal di Start() dan terus mendaur ulang chunk terlewat serta memunculkan chunk baru di Update().
        // [INPUT -> OUTPUT] chunkPrefabs & posisi Y kapal selam -> mengisi antrean pool lalu memicu RecyclePassedChunks() dan SpawnNeededChunks().
        // [BISA DIUBAH] initialPoolPerPrefab (jumlah cadangan awal per prefab) di Inspector.
        private void Start()
        {
            if (submarineTransform == null || chunkPrefabs == null || chunkPrefabs.Length == 0)
            {
                Debug.LogWarning("[DeepSeaExplorer] LevelChunkSpawner belum dikonfigurasi dengan submarineTransform dan chunkPrefabs.");
                return;
            }

            InitializePool();
            nextSpawnY = submarineTransform.position.y + firstChunkOffsetY;
            isInitialized = true;

            SpawnNeededChunks();
        }

        private void Update()
        {
            if (!isInitialized || submarineTransform == null) return;

            RecyclePassedChunks();
            SpawnNeededChunks();
        }

        private void InitializePool()
        {
            pools.Clear();
            for (int i = 0; i < chunkPrefabs.Length; i++)
            {
                Queue<PooledChunk> queue = new Queue<PooledChunk>();
                pools.Add(queue);

                if (chunkPrefabs[i] == null) continue;

                for (int j = 0; j < initialPoolPerPrefab; j++)
                {
                    PooledChunk chunk = CreateChunkInstance(i);
                    chunk.Instance.SetActive(false);
                    queue.Enqueue(chunk);
                }
            }
        }

        private PooledChunk CreateChunkInstance(int prefabIndex)
        {
            GameObject instance = Instantiate(chunkPrefabs[prefabIndex], transform);
            return new PooledChunk
            {
                PrefabIndex = prefabIndex,
                Instance = instance,
                Collectibles = instance.GetComponentsInChildren<CollectibleItem>(true),
                Hazards = instance.GetComponentsInChildren<HazardObstacle>(true)
            };
        }

        // [ISI] Memilih prefab chunk secara acak tanpa pengulangan berurutan, mengaktifkan ulang seluruh item/bahaya di dalamnya, dan menaruhnya di nextSpawnY.
        // [INPUT -> OUTPUT] submarineTransform.position.y & spawnAheadDistance -> memposisikan chunk aktif berderet ke bawah dan mengurangi nextSpawnY sebesar chunkHeight.
        // [BISA DIUBAH] chunkHeight (harus sama dengan tinggi prefab), spawnAheadDistance, dan recycleAboveDistance di Inspector.
        private void SpawnNeededChunks()
        {
            float spawnThresholdY = submarineTransform.position.y - spawnAheadDistance;
            while (nextSpawnY > spawnThresholdY)
            {
                int prefabIndex = PickPrefabIndex();
                if (prefabIndex < 0) break;

                PooledChunk chunk = AcquireChunk(prefabIndex);
                Vector3 origin = transform.position;
                chunk.Instance.transform.position = new Vector3(origin.x, nextSpawnY, origin.z);
                chunk.ResetContents();
                chunk.Instance.SetActive(true);

                activeChunks.Add(chunk);
                nextSpawnY -= chunkHeight;
            }
        }

        private void RecyclePassedChunks()
        {
            float recycleThresholdY = submarineTransform.position.y + recycleAboveDistance;
            for (int i = activeChunks.Count - 1; i >= 0; i--)
            {
                PooledChunk chunk = activeChunks[i];
                if (chunk.Instance.transform.position.y > recycleThresholdY)
                {
                    chunk.Instance.SetActive(false);
                    pools[chunk.PrefabIndex].Enqueue(chunk);
                    activeChunks.RemoveAt(i);
                }
            }
        }

        private PooledChunk AcquireChunk(int prefabIndex)
        {
            Queue<PooledChunk> queue = pools[prefabIndex];
            if (queue.Count > 0)
            {
                return queue.Dequeue();
            }

            return CreateChunkInstance(prefabIndex);
        }

        private int PickPrefabIndex()
        {
            int count = chunkPrefabs.Length;
            if (count == 0) return -1;
            if (count == 1) return chunkPrefabs[0] != null ? 0 : -1;

            int candidate = Random.Range(0, count);
            if (candidate == lastPrefabIndex)
            {
                candidate = (candidate + 1) % count;
            }

            for (int offset = 0; offset < count; offset++)
            {
                int index = (candidate + offset) % count;
                if (chunkPrefabs[index] != null)
                {
                    lastPrefabIndex = index;
                    return index;
                }
            }

            return -1;
        }
    }
}

