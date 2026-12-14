using System;
using System.Collections.Generic;
using UnityEngine;

namespace Multiverse.Games.AlpineProvingGround
{
    [Serializable]
    public struct PoolPrewarmEntry
    {
        public PoolKey Key;
        public GameObject Prefab;
        public int Count;
    }

    /// <summary>
    /// Object pool pre-warmed tanpa alokasi berulang saat runtime gameplay.
    /// Meng-cache referensi IPoolable saat pembuatan instance.
    /// </summary>
    public class PoolManager : MonoBehaviour
    {
        private sealed class PooledEntry
        {
            public PoolKey Key;
            public GameObject Instance;
            public IPoolable[] Poolables;
            public bool IsActive;
            public int ActiveListIndex;
        }

        [Header("Prewarm Terkonfigurasi (Scene)")]
        [SerializeField] private PoolPrewarmEntry[] prewarmEntries;
        [SerializeField] private bool prewarmOnAwake = true;

        private readonly Dictionary<PoolKey, GameObject> prefabs = new Dictionary<PoolKey, GameObject>(8);
        private readonly Dictionary<PoolKey, Stack<PooledEntry>> pools = new Dictionary<PoolKey, Stack<PooledEntry>>(8);
        private readonly Dictionary<GameObject, PooledEntry> entryByGameObject = new Dictionary<GameObject, PooledEntry>(128);
        private readonly List<PooledEntry> activeEntries = new List<PooledEntry>(128);

        private bool configuredPoolsPrewarmed;

        public int ActiveCount => activeEntries.Count;
        public int RuntimeExpansionCount { get; private set; }

        private void Awake()
        {
            if (prewarmOnAwake)
            {
                PrewarmConfiguredPools();
            }
        }

        public void SetPrewarmEntries(PoolPrewarmEntry[] entries)
        {
            prewarmEntries = entries;
            configuredPoolsPrewarmed = false;
        }

        public void PrewarmConfiguredPools()
        {
            if (configuredPoolsPrewarmed || prewarmEntries == null) return;

            configuredPoolsPrewarmed = true;
            for (int i = 0; i < prewarmEntries.Length; i++)
            {
                PoolPrewarmEntry entry = prewarmEntries[i];
                if (entry.Prefab != null && entry.Count > 0)
                {
                    Prewarm(entry.Key, entry.Prefab, entry.Count);
                }
            }
        }

        public int GetPooledCount(PoolKey key)
        {
            return pools.TryGetValue(key, out Stack<PooledEntry> stack) ? stack.Count : 0;
        }

        public void Prewarm(PoolKey key, GameObject prefab, int count)
        {
            if (prefab == null || count < 0) return;

            prefabs[key] = prefab;

            if (!pools.TryGetValue(key, out Stack<PooledEntry> stack))
            {
                stack = new Stack<PooledEntry>(Mathf.Max(count, 4));
                pools[key] = stack;
            }

            for (int i = 0; i < count; i++)
            {
                PooledEntry entry = CreateEntry(key, prefab);
                stack.Push(entry);
            }
        }

        public GameObject Spawn(PoolKey key, Vector3 position, Quaternion rotation)
        {
            if (!pools.TryGetValue(key, out Stack<PooledEntry> stack))
            {
                stack = new Stack<PooledEntry>(4);
                pools[key] = stack;
            }

            PooledEntry entry;
            if (stack.Count > 0)
            {
                entry = stack.Pop();
            }
            else
            {
                if (!prefabs.TryGetValue(key, out GameObject prefab) || prefab == null)
                {
                    return null;
                }

                entry = CreateEntry(key, prefab);
                RuntimeExpansionCount++;
            }

            entry.Instance.transform.SetPositionAndRotation(position, rotation);
            entry.IsActive = true;
            entry.ActiveListIndex = activeEntries.Count;
            activeEntries.Add(entry);
            entry.Instance.SetActive(true);

            IPoolable[] poolables = entry.Poolables;
            for (int i = 0; i < poolables.Length; i++)
            {
                poolables[i].OnSpawnedFromPool();
            }

            return entry.Instance;
        }

        public void Return(PoolKey key, GameObject instance)
        {
            if (instance == null) return;

            if (!entryByGameObject.TryGetValue(instance, out PooledEntry entry))
            {
                instance.SetActive(false);
                return;
            }

            if (!entry.IsActive) return;

            RemoveFromActiveListO1(entry);

            IPoolable[] poolables = entry.Poolables;
            for (int i = 0; i < poolables.Length; i++)
            {
                poolables[i].OnReturnedToPool();
            }

            entry.IsActive = false;
            entry.Instance.SetActive(false);

            PoolKey targetKey = entry.Key;
            if (key == targetKey || !pools.ContainsKey(key))
            {
                if (!pools.TryGetValue(targetKey, out Stack<PooledEntry> stack))
                {
                    stack = new Stack<PooledEntry>(4);
                    pools[targetKey] = stack;
                }

                stack.Push(entry);
            }
            else
            {
                pools[key].Push(entry);
            }
        }

        public void ReturnAllActive()
        {
            for (int i = activeEntries.Count - 1; i >= 0; i--)
            {
                PooledEntry entry = activeEntries[i];
                if (entry == null || !entry.IsActive) continue;

                IPoolable[] poolables = entry.Poolables;
                for (int j = 0; j < poolables.Length; j++)
                {
                    poolables[j].OnReturnedToPool();
                }

                entry.IsActive = false;
                entry.ActiveListIndex = -1;
                if (entry.Instance != null)
                {
                    entry.Instance.SetActive(false);
                }

                if (!pools.TryGetValue(entry.Key, out Stack<PooledEntry> stack))
                {
                    stack = new Stack<PooledEntry>(4);
                    pools[entry.Key] = stack;
                }

                stack.Push(entry);
            }

            activeEntries.Clear();
        }

        public void ResetMetrics()
        {
            RuntimeExpansionCount = 0;
        }

        private PooledEntry CreateEntry(PoolKey key, GameObject prefab)
        {
            GameObject go = Instantiate(prefab, transform);
            go.SetActive(false);

            IPoolable[] poolables = go.GetComponentsInChildren<IPoolable>(true);
            PooledEntry entry = new PooledEntry
            {
                Key = key,
                Instance = go,
                Poolables = poolables,
                IsActive = false,
                ActiveListIndex = -1
            };

            entryByGameObject[go] = entry;
            return entry;
        }

        private void RemoveFromActiveListO1(PooledEntry entry)
        {
            int idx = entry.ActiveListIndex;
            int lastIdx = activeEntries.Count - 1;
            if (idx >= 0 && idx <= lastIdx)
            {
                if (idx != lastIdx)
                {
                    PooledEntry moved = activeEntries[lastIdx];
                    activeEntries[idx] = moved;
                    moved.ActiveListIndex = idx;
                }

                activeEntries.RemoveAt(lastIdx);
            }

            entry.ActiveListIndex = -1;
        }
    }
}
