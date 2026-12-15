using UnityEngine;

namespace Multiverse.Games.SkyGlider
{
    public enum PlatformType
    {
        Start,
        Cloud,
        Moving,
        Fragile,
        Bounce
    }

    /// <summary>
    /// Mengatur perilaku setiap jenis platform saat dipijak maupun saat bergerak.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Platform : MonoBehaviour
    {
        [Header("Konfigurasi Platform")]
        [SerializeField] private PlatformType platformType = PlatformType.Cloud;
        [SerializeField] private float normalBounceVelocity = 16.5f;
        [SerializeField] private float bounceMultiplier = 1.8f;

        [Header("Platform Bergerak")]
        [SerializeField] private float moveSpeed = 2.5f;
        [SerializeField] private float moveMargin = 1.4f;

        private float moveDirection = 1f;
        private float halfWidthLimit = 6f;
        private bool isBroken;

        public PlatformType Type => platformType;

        /// <summary>
        /// Memastikan PlatformEffector2D bersifat one-way (tembus dari bawah) dan bebas nyangkut di samping.
        /// </summary>
        private void Awake()
        {
            // 120 derajat (bukan 160+) agar samping platform tidak mengganjal glider dari sisi kiri/kanan
            PlatformEffector2D effector = GetComponent<PlatformEffector2D>();
            if (effector != null)
            {
                effector.useOneWay = true;
                effector.surfaceArc = 120f;
                effector.useSideFriction = false;
                effector.useSideBounce = false;
            }
        }

        /// <summary>
        /// Mereset kondisi platform tiap kali diaktifkan kembali dari object pool.
        /// </summary>
        private void OnEnable()
        {
            isBroken = false;
            moveDirection = Random.value > 0.5f ? 1f : -1f;
            RecalculateHorizontalBounds();
        }

        /// <summary>
        /// Menggeser platform tipe Moving bolak-balik kiri-kanan dalam batas lebar layar.
        /// </summary>
        private void Update()
        {
            if (platformType != PlatformType.Moving || Time.timeScale <= 0f) return;

            Vector3 pos = transform.position;
            pos.x += moveDirection * moveSpeed * Time.deltaTime;

            if (pos.x >= halfWidthLimit)
            {
                pos.x = halfWidthLimit;
                moveDirection = -1f;
            }
            else if (pos.x <= -halfWidthLimit)
            {
                pos.x = -halfWidthLimit;
                moveDirection = 1f;
            }

            transform.position = pos;
        }

        /// <summary>
        /// Mengembalikan kecepatan pantulan: 1.8x lebih kuat untuk platform pantul, normal untuk lainnya.
        /// </summary>
        public float GetBounceVelocity()
        {
            return platformType == PlatformType.Bounce
                ? normalBounceVelocity * bounceMultiplier
                : normalBounceVelocity;
        }

        /// <summary>
        /// Dipanggil oleh GliderController saat glider mendarat dari atas.
        /// </summary>
        public void OnLanded()
        {
            if (platformType == PlatformType.Fragile && !isBroken)
            {
                isBroken = true;
                // Efek partikel & SFX hancur dipicu lewat event OnPlatformBounced di GliderController
                gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Menghitung batas gerak kiri-kanan platform bergerak berdasarkan lebar kamera ortografis.
        /// </summary>
        private void RecalculateHorizontalBounds()
        {
            Camera cam = Camera.main;
            if (cam == null || !cam.orthographic) return;

            // Pastikan tetap di dalam batas horizontal agar tidak berbalik arah di luar layar
            float halfCamWidth = cam.orthographicSize * cam.aspect;
            halfWidthLimit = Mathf.Max(1.5f, halfCamWidth - moveMargin);
        }
    }
}