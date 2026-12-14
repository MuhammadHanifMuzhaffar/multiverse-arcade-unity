using UnityEngine;

namespace Multiverse.Games.SkyGlider
{
    /// <summary>
    /// Mengendalikan glider: gerak horizontal (Input Manager lama), screen wrap,
    /// pantulan otomatis, dan mekanik glide + meter.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
    public class GliderController : MonoBehaviour
    {
        [Header("Gerak & Fisika")]
        [SerializeField] private float moveSpeed = 8.5f;
        [SerializeField] private float normalGravityScale = 3f;
        [SerializeField] private float glideGravityScale = 0.8f;
        [SerializeField] private float maxGlideFallSpeed = 2f;

        [Header("Meter Glide")]
        [SerializeField] private float maxGlideMeter = 100f;
        [SerializeField] private float glideDrainPerSecond = 40f;

        [Header("Visual Sprite")]
        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite glideSprite;
        [SerializeField] private float wrapMargin = 0.6f;

        private Rigidbody2D rb;
        private SpriteRenderer sr;
        private Camera mainCam;

        private float currentGlideMeter;
        private bool isGliding;
        private bool controlsEnabled = true;

        public float GlideRatio => maxGlideMeter > 0f ? currentGlideMeter / maxGlideMeter : 0f;
        public float NormalGravityScale => normalGravityScale;
        public bool IsGliding => isGliding;
        public event System.Action<PlatformType> OnPlatformBounced;
        public event System.Action OnUpdraftTriggered;
        private float lastUpdraftTime = -10f;
        private float lastBounceTime = -10f;

        /// <summary>
        /// Inisialisasi komponen fisika, sprite, material tanpa gesekan, dan state awal glider.
        /// </summary>
        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            sr = GetComponent<SpriteRenderer>();
            mainCam = Camera.main;

            // Material tanpa gesekan + sudut collider membulat agar tidak pernah nyangkut di tepi platform
            if (rb.sharedMaterial == null)
            {
                rb.sharedMaterial = new PhysicsMaterial2D("GliderZeroFriction")
                {
                    friction = 0f,
                    bounciness = 0f
                };
            }

            BoxCollider2D box = GetComponent<BoxCollider2D>();
            if (box != null && box.edgeRadius < 0.05f)
            {
                box.edgeRadius = 0.06f;
            }

            ResetGlider();
        }

        /// <summary>
        /// Mengembalikan meter glide, kontrol, gravitasi normal, dan kecepatan glider ke kondisi awal.
        /// </summary>
        public void ResetGlider()
        {
            currentGlideMeter = maxGlideMeter;
            isGliding = false;
            controlsEnabled = true;
            rb.gravityScale = normalGravityScale;
            rb.velocity = Vector2.zero;
            UpdateVisual(false, 0f);
        }

        /// <summary>
        /// Mengaktifkan atau mematikan kontrol pemain (dimatikan saat Game Over).
        /// </summary>
        public void SetControlsEnabled(bool enabled)
        {
            controlsEnabled = enabled;
            if (!enabled)
            {
                isGliding = false;
                rb.gravityScale = normalGravityScale;
            }
        }

        /// <summary>
        /// Membaca input horizontal (Input Manager lama) & tombol Space untuk glide setiap frame.
        /// </summary>
        private void Update()
        {
            if (!controlsEnabled || Time.timeScale <= 0f) return;

            // Gerak kiri-kanan (-1, 0, atau +1) dari tombol A/D atau Panah
            float moveInput = Input.GetAxisRaw("Horizontal");
            Vector2 vel = rb.velocity;
            vel.x = moveInput * moveSpeed;

            // Glide aktif hanya jika Space ditahan, glider sedang turun, dan meter masih tersisa
            bool wantsGlide = Input.GetKey(KeyCode.Space);
            bool isFalling = vel.y < -0.05f;

            if (wantsGlide && isFalling && currentGlideMeter > 0f)
            {
                isGliding = true;
                rb.gravityScale = glideGravityScale; // kurangi gravitasi dari 3 ke 0.8
                currentGlideMeter = Mathf.Max(0f, currentGlideMeter - glideDrainPerSecond * Time.deltaTime);

                // Batasi kecepatan jatuh maksimal agar terasa melayang
                if (vel.y < -maxGlideFallSpeed)
                {
                    vel.y = -maxGlideFallSpeed;
                }
            }
            else
            {
                isGliding = false;
                rb.gravityScale = normalGravityScale;
            }

            rb.velocity = vel;
            WrapScreenHorizontal();
            UpdateVisual(isGliding, moveInput);
        }

        /// <summary>
        /// Memindahkan glider ke sisi layar seberang saat keluar tepi kiri/kanan (screen wrap).
        /// </summary>
        private void WrapScreenHorizontal()
        {
            if (mainCam == null) mainCam = Camera.main;
            if (mainCam == null || !mainCam.orthographic) return;

            // Lebar setengah layar dihitung dinamis dari kamera agar aman di semua rasio aspek
            float halfWidth = mainCam.orthographicSize * mainCam.aspect + wrapMargin;
            float targetX = halfWidth - 0.25f; // buffer 0.25 unit agar tidak bolak-balik di batas
            Vector2 pos = rb.position;
            bool wrapped = false;

            if (pos.x > halfWidth && rb.velocity.x >= 0f)
            {
                pos.x = -targetX;
                wrapped = true;
            }
            else if (pos.x < -halfWidth && rb.velocity.x <= 0f)
            {
                pos.x = targetX;
                wrapped = true;
            }

            if (wrapped)
            {
                rb.position = pos;
                transform.position = new Vector3(pos.x, pos.y, transform.position.z);
            }
        }

        /// <summary>
        /// Menukar sprite normal/glide dan memiringkan badan glider sesuai arah gerak.
        /// </summary>
        private void UpdateVisual(bool gliding, float moveInput)
        {
            if (sr != null)
            {
                if (gliding && glideSprite != null) sr.sprite = glideSprite;
                else if (idleSprite != null) sr.sprite = idleSprite;
            }

            // Miring sedikit ke arah gerak agar terasa responsif
            float targetAngle = -moveInput * (gliding ? 12f : 8f);
            transform.rotation = Quaternion.Euler(0f, 0f, targetAngle);
        }

        /// <summary>
        /// Dipanggil Unity saat collider pertama kali menyentuh objek lain.
        /// </summary>
        private void OnCollisionEnter2D(Collision2D collision)
        {
            TryBounceFromCollision(collision);
        }

        /// <summary>
        /// Cadangan saat glider masih menempel di atas permukaan agar tidak pernah nyangkut.
        /// </summary>
        private void OnCollisionStay2D(Collision2D collision)
        {
            TryBounceFromCollision(collision);
        }

        /// <summary>
        /// Mengecek apakah glider mendarat dari atas platform, lalu memicu pantulan & isi ulang meter glide.
        /// </summary>
        private void TryBounceFromCollision(Collision2D collision)
        {
            // Hanya memantul saat tidak sedang naik kencang dan beri jeda 0.05s agar tidak terpicu ganda
            if (!controlsEnabled || collision.contactCount == 0) return;
            if (rb.velocity.y > 0.5f || Time.time - lastBounceTime < 0.05f) return;

            // Normal kontak mengarah ke atas (> 0.15) menandakan pijakan dari sisi atas platform
            bool landedFromAbove = false;
            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y > 0.15f)
                {
                    landedFromAbove = true;
                    break;
                }
            }
            if (!landedFromAbove) return;

            Platform platform = collision.collider.GetComponent<Platform>();
            if (platform == null) return;

            lastBounceTime = Time.time;
            ApplyBounce(platform.GetBounceVelocity());
            currentGlideMeter = maxGlideMeter; // isi penuh meter glide tiap kali mendarat
            platform.OnLanded();
            OnPlatformBounced?.Invoke(platform.Type); // beri tahu audio & VFX
        }

        /// <summary>
        /// Memberi kecepatan lompat ke atas secara langsung ke Rigidbody2D glider.
        /// </summary>
        public void ApplyBounce(float upwardVelocity)
        {
            Vector2 vel = rb.velocity;
            vel.y = upwardVelocity;
            rb.velocity = vel;
        }

        /// <summary>
        /// Melontarkan glider saat masuk zona updraft dan memicu event audio dengan jeda anti-spam.
        /// </summary>
        public void ApplyUpdraft(float boostVelocity)
        {
            // Hanya dorong ke atas jika kecepatan naik glider masih di bawah target updraft
            if (rb.velocity.y < boostVelocity)
            {
                Vector2 vel = rb.velocity;
                vel.y = boostVelocity;
                rb.velocity = vel;
                currentGlideMeter = maxGlideMeter;

                // Cooldown 0.35 detik agar SFX updraft tidak terputar berulang-ulang setiap frame
                if (Time.time - lastUpdraftTime > 0.35f)
                {
                    lastUpdraftTime = Time.time;
                    OnUpdraftTriggered?.Invoke();
                }
            }
        }
    }
}