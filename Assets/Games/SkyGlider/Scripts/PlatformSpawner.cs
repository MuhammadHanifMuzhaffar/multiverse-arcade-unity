using System.Collections.Generic;
using UnityEngine;

namespace Multiverse.Games.SkyGlider
{
    /// <summary>
    /// Mengelola spawn platform & updraft menggunakan Object Pooling,
    /// eskalasi kesulitan per ketinggian, dan jaminan jarak selalu terjangkau lompatan normal.
    /// </summary>
    public class PlatformSpawner : MonoBehaviour
    {
        [Header("Referensi")]
        [SerializeField] private CameraFollowUp cameraFollow;
        [SerializeField] private GliderController glider;
        [SerializeField] private GameObject startPlatform;

        [Header("Prefab Platform & Updraft")]
        [SerializeField] private Platform cloudPrefab;
        [SerializeField] private Platform movingPrefab;
        [SerializeField] private Platform fragilePrefab;
        [SerializeField] private Platform bouncePrefab;
        [SerializeField] private UpdraftZone updraftPrefab;

        [Header("Batas & Pooling")]
        [SerializeField] private float spawnAheadDistance = 14f;
        [SerializeField] private float despawnBelowMargin = 0.4f;
        [SerializeField] private float horizontalPadding = 1.6f;
        [SerializeField] private float maxHorizontalStep = 4.5f;
        [SerializeField] private int initialPoolPerType = 12;

        private readonly Dictionary<PlatformType, Queue<Platform>> platformPools = new Dictionary<PlatformType, Queue<Platform>>();
        private readonly List<Platform> activePlatforms = new List<Platform>();
        private readonly Queue<UpdraftZone> updraftPool = new Queue<UpdraftZone>();
        private readonly List<UpdraftZone> activeUpdrafts = new List<UpdraftZone>();

        private float highestSpawnedY;
        private float lastSpawnedX;
        private float startY;
        private float maxReachableStep;
        private bool prevWasFragile;

        /// <summary>
        /// Menyiapkan antrean Object Pool untuk semua jenis platform dan updraft di awal scene.
        /// </summary>
        private void Awake()
        {
            // Pool dibuat di awal agar tidak ada lag Instantiate/Destroy saat main
            InitPool(PlatformType.Cloud, cloudPrefab, initialPoolPerType);
            InitPool(PlatformType.Moving, movingPrefab, 8);
            InitPool(PlatformType.Fragile, fragilePrefab, 8);
            InitPool(PlatformType.Bounce, bouncePrefab, 6);

            if (updraftPrefab != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    UpdraftZone u = Instantiate(updraftPrefab, transform);
                    u.gameObject.SetActive(false); // simpan nonaktif dulu di antrean
                    updraftPool.Enqueue(u);
                }
            }
        }

        /// <summary>
        /// Menghitung batas tinggi lompatan maksimum normal (h = v^2 / 2g) dan mengisi platform awal di atas layar.
        /// </summary>
        private void Start()
        {
            startY = startPlatform != null ? startPlatform.transform.position.y : -3.5f;
            highestSpawnedY = startY;
            lastSpawnedX = 0f;
            prevWasFragile = false;

            // Hitung tinggi lompatan normal maksimum: h = v^2 / (2 * g)
            float jumpVel = cloudPrefab != null ? cloudPrefab.GetBounceVelocity() : 16.5f;
            float gravity = (glider != null ? glider.NormalGravityScale : 3f) * Mathf.Abs(Physics2D.gravity.y);
            float maxJumpHeight = (jumpVel * jumpVel) / (2f * Mathf.Max(0.1f, gravity));
            // Ambil 90% tinggi maks supaya setiap platform pasti bisa dicapai tanpa wajib glide
            maxReachableStep = maxJumpHeight * 0.90f;

            FillAboveCamera();
        }

        /// <summary>
        /// Terus memastikan platform baru tersedia di atas kamera dan mendaur ulang yang lewat di bawah.
        /// </summary>
        private void Update()
        {
            FillAboveCamera();
            RecycleBelowCamera();
        }

        /// <summary>
        /// Memastikan area hingga jarak tertentu di atas tepi kamera selalu terisi platform.
        /// </summary>
        private void FillAboveCamera()
        {
            float topTarget = (cameraFollow != null ? cameraFollow.GetTopEdgeY() : 6f) + spawnAheadDistance;
            while (highestSpawnedY < topTarget)
            {
                SpawnNextRow();
            }
        }

        /// <summary>
        /// Menentukan posisi dan jenis platform berikutnya (dengan batas jarak horizontal & vertikal yang pasti terjangkau).
        /// </summary>
        private void SpawnNextRow()
        {
            float altitude = Mathf.Max(0f, highestSpawnedY - startY);
            float minGap, maxGap;
            PlatformType type = ChoosePlatformType(altitude, out minGap, out maxGap);

            // Pastikan jarak selalu <= maxReachableStep (bisa dicapai tanpa glide)
            minGap = Mathf.Min(minGap, maxReachableStep);
            maxGap = Mathf.Min(maxGap, maxReachableStep);

            float dy = Random.Range(minGap, maxGap);
            highestSpawnedY += dy;

            // Lebar setengah layar dihitung dinamis agar batas kiri-kanan spawn aman di berbagai resolusi
            Camera cam = Camera.main;
            float halfWidth = (cam != null && cam.orthographic) ? cam.orthographicSize * cam.aspect : 8.5f;
            float maxX = Mathf.Max(1.5f, halfWidth - horizontalPadding);

            // Batasi jarak horizontal dari platform sebelumnya; jika lewat tepi, pantulkan arahnya ke dalam
            float stepLimit = altitude < 100f ? Mathf.Min(maxHorizontalStep, 3.8f) : maxHorizontalStep;
            float dx = Random.Range(-stepLimit, stepLimit);
            float x = lastSpawnedX + dx;
            if (x > maxX || x < -maxX)
            {
                x = Mathf.Clamp(lastSpawnedX - dx, -maxX, maxX);
            }
            lastSpawnedX = x;

            SpawnPlatform(type, new Vector3(x, highestSpawnedY, 0f));

            // Tambah 1 awan cadangan sesekali di zona awal agar jalur naik lebih ramah
            if (altitude < 180f && Random.value < 0.35f)
            {
                float altX = Mathf.Clamp(x + (x > 0f ? -4.2f : 4.2f), -maxX, maxX);
                if (Mathf.Abs(altX - x) > 2.6f)
                {
                    SpawnPlatform(PlatformType.Cloud, new Vector3(altX, highestSpawnedY + Random.Range(-0.25f, 0.25f), 0f));
                }
            }

            // Peluang updraft mulai muncul sejak 25 m agar boost lebih terasa dan mudah didemokan
            float updraftChance = altitude >= 250f ? 0.15f : (altitude >= 100f ? 0.11f : (altitude >= 25f ? 0.06f : 0f));
            if (Random.value < updraftChance)
            {
                float ux = Mathf.Clamp(x + (x > 0 ? -3f : 3f), -maxX, maxX);
                SpawnUpdraft(new Vector3(ux, highestSpawnedY + 1.1f, 0f));
            }
        }

        /// <summary>
        /// Memilih jenis platform dan rentang jarak vertikal berdasarkan zona ketinggian saat ini.
        /// </summary>
        private PlatformType ChoosePlatformType(float alt, out float minGap, out float maxGap)
        {
            float r = Random.value;
            PlatformType chosen;

            // Eskalasi kesulitan: makin tinggi -> jarak vertikal makin lebar & komposisi platform makin bervariasi
            if (alt < 50f)
            {
                minGap = 2.0f; maxGap = 2.5f;
                if (r < 0.15f) chosen = PlatformType.Moving;
                else if (r < 0.25f) chosen = PlatformType.Bounce;
                else chosen = PlatformType.Cloud;
            }
            else if (alt < 150f)
            {
                minGap = 2.3f; maxGap = 2.9f;
                if (r < 0.15f) chosen = PlatformType.Fragile;
                else if (r < 0.35f) chosen = PlatformType.Moving;
                else if (r < 0.47f) chosen = PlatformType.Bounce;
                else chosen = PlatformType.Cloud;
            }
            else if (alt < 350f)
            {
                minGap = 2.8f; maxGap = 3.5f;
                if (r < 0.22f) chosen = PlatformType.Fragile;
                else if (r < 0.47f) chosen = PlatformType.Moving;
                else if (r < 0.60f) chosen = PlatformType.Bounce;
                else chosen = PlatformType.Cloud;
            }
            else
            {
                minGap = 3.3f; maxGap = 4.1f;
                if (r < 0.25f) chosen = PlatformType.Fragile;
                else if (r < 0.55f) chosen = PlatformType.Moving;
                else if (r < 0.70f) chosen = PlatformType.Bounce;
                else chosen = PlatformType.Cloud;
            }

            // Hindari dua batu rapuh berurutan
            if (chosen == PlatformType.Fragile && prevWasFragile)
                chosen = PlatformType.Cloud;

            prevWasFragile = (chosen == PlatformType.Fragile);
            return chosen;
        }

        /// <summary>
        /// Membuat instance awal ke dalam antrean pool agar tidak terjadi Instantiate berulang saat bermain.
        /// </summary>
        private void InitPool(PlatformType type, Platform prefab, int count)
        {
            var queue = new Queue<Platform>();
            platformPools[type] = queue;
            if (prefab == null) return;

            for (int i = 0; i < count; i++)
            {
                Platform p = Instantiate(prefab, transform);
                p.gameObject.SetActive(false);
                queue.Enqueue(p);
            }
        }

        /// <summary>
        /// Mengambil 1 platform dari pool (atau membuat cadangan jika pool kosong) dan mengaktifkannya.
        /// </summary>
        private void SpawnPlatform(PlatformType type, Vector3 pos)
        {
            if (!platformPools.TryGetValue(type, out Queue<Platform> queue)) return;

            // Dequeue jika masih ada stok di pool; Instantiate baru hanya jika semua sedang terpakai
            Platform p = queue.Count > 0 ? queue.Dequeue() : Instantiate(GetPrefab(type), transform);
            p.transform.position = pos;
            p.gameObject.SetActive(true);
            activePlatforms.Add(p);
        }

        /// <summary>
        /// Mengembalikan referensi prefab sesuai jenis platform.
        /// </summary>
        private Platform GetPrefab(PlatformType type)
        {
            switch (type)
            {
                case PlatformType.Moving: return movingPrefab;
                case PlatformType.Fragile: return fragilePrefab;
                case PlatformType.Bounce: return bouncePrefab;
                default: return cloudPrefab;
            }
        }

        /// <summary>
        /// Mengambil 1 zona updraft dari pool dan menempatkannya di atas platform terkait.
        /// </summary>
        private void SpawnUpdraft(Vector3 pos)
        {
            if (updraftPrefab == null) return;
            UpdraftZone u = updraftPool.Count > 0 ? updraftPool.Dequeue() : Instantiate(updraftPrefab, transform);
            u.transform.position = pos;
            u.gameObject.SetActive(true);
            activeUpdrafts.Add(u);
        }

        /// <summary>
        /// Menonaktifkan platform/updraft yang sudah keluar di bawah layar dan mengembalikannya ke pool.
        /// </summary>
        private void RecycleBelowCamera()
        {
            // Cutoff ketat (<= 0.25 di bawah layar) agar platform di luar layar tidak memantulkan glider balik
            float camBottom = cameraFollow != null ? cameraFollow.GetBottomEdgeY() : -5f;
            float cutoffY = camBottom - Mathf.Min(despawnBelowMargin, 0.25f);
            float updraftCutoffY = camBottom - 1.2f;

            // Loop mundur karena ada RemoveAt(i) agar indeks list tidak bergeser
            for (int i = activePlatforms.Count - 1; i >= 0; i--)
            {
                Platform p = activePlatforms[i];
                if (!p.gameObject.activeSelf || p.transform.position.y < cutoffY)
                {
                    p.gameObject.SetActive(false); // matikan & kembalikan ke Queue pool
                    platformPools[p.Type].Enqueue(p);
                    activePlatforms.RemoveAt(i);
                }
            }

            for (int i = activeUpdrafts.Count - 1; i >= 0; i--)
            {
                UpdraftZone u = activeUpdrafts[i];
                if (u.transform.position.y < updraftCutoffY)
                {
                    u.gameObject.SetActive(false);
                    updraftPool.Enqueue(u);
                    activeUpdrafts.RemoveAt(i);
                }
            }

            if (startPlatform != null && startPlatform.activeSelf && startPlatform.transform.position.y < camBottom - 0.35f)
            {
                startPlatform.SetActive(false);
            }
        }
    }
}