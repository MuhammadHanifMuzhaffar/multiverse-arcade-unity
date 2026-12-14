using UnityEngine;

namespace Multiverse.Games.SkyGlider
{
    /// <summary>
    /// Kamera ortografis yang hanya bergerak ke atas mengikuti ketinggian tertinggi glider,
    /// sekaligus menggeser warna latar per zona ketinggian.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollowUp : MonoBehaviour
    {
        [Header("Target & Posisi")]
        [SerializeField] private Transform target;
        [SerializeField] private float cameraOffsetFromPeak = -0.25f;
        [SerializeField] private float smoothSpeed = 8f;

        [Header("Warna Latar per Zona Ketinggian")]
        [SerializeField] private Color lowSkyColor = new Color(0.894f, 0.925f, 0.937f, 1f);   // #E4ECEF
        [SerializeField] private Color midSkyColor = new Color(0.820f, 0.890f, 0.925f, 1f);   // Langit tengah
        [SerializeField] private Color highSkyColor = new Color(0.737f, 0.835f, 0.902f, 1f);  // Stratosfer

        private Camera cam;
        private float highestCameraY;
        private float startY;

        /// <summary>
        /// Menyimpan posisi awal dan warna latar langit zona rendah saat scene dimuat.
        /// </summary>
        private void Awake()
        {
            cam = GetComponent<Camera>();
            startY = transform.position.y;
            highestCameraY = startY;
            if (cam != null) cam.backgroundColor = lowSkyColor;
        }

        /// <summary>
        /// Menggerakkan kamera hanya ke atas (mengikuti ketinggian puncak tertinggi) setelah target bergerak.
        /// </summary>
        private void LateUpdate()
        {
            if (target == null) return;

            // Kamera hanya boleh naik: update highestCameraY hanya jika desiredY lebih tinggi
            float desiredY = target.position.y + cameraOffsetFromPeak;
            if (desiredY > highestCameraY)
            {
                highestCameraY = Mathf.Lerp(highestCameraY, desiredY, smoothSpeed * Time.deltaTime);
            }

            Vector3 pos = transform.position;
            pos.y = highestCameraY;
            transform.position = pos;

            UpdateSkyColor();
        }

        /// <summary>
        /// Menggeser warna latar langit secara halus sesuai zona ketinggian (0 m -> 300 m -> 600 m).
        /// </summary>
        private void UpdateSkyColor()
        {
            if (cam == null) return;
            float alt = Mathf.Max(0f, highestCameraY - startY);

            // Zona 0-300 m transisi warna rendah -> tengah; > 300 m transisi tengah -> tinggi
            if (alt < 300f)
                cam.backgroundColor = Color.Lerp(lowSkyColor, midSkyColor, alt / 300f);
            else
                cam.backgroundColor = Color.Lerp(midSkyColor, highSkyColor, Mathf.Clamp01((alt - 300f) / 300f));
        }

        /// <summary>
        /// Mengembalikan koordinat Y tepi bawah layar kamera saat ini (untuk batas jatuh & despawn).
        /// </summary>
        public float GetBottomEdgeY()
        {
            if (cam == null) cam = GetComponent<Camera>();
            return transform.position.y - cam.orthographicSize;
        }

        /// <summary>
        /// Mengembalikan koordinat Y tepi atas layar kamera saat ini (untuk batas spawn di atas layar).
        /// </summary>
        public float GetTopEdgeY()
        {
            if (cam == null) cam = GetComponent<Camera>();
            return transform.position.y + cam.orthographicSize;
        }
    }
}