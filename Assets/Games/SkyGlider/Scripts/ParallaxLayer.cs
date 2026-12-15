using UnityEngine;

namespace Multiverse.Games.SkyGlider
{
    /// <summary>
    /// Menggerakkan dua tile latar belakang secara berulang vertikal saat kamera naik (efek parallax).
    /// Pasang pada objek anak Main Camera yang berisi 2 anak SpriteRenderer identik.
    /// </summary>
    public class ParallaxLayer : MonoBehaviour
    {
        [SerializeField] private Transform camTransform;
        [SerializeField] [Range(0f, 1f)] private float parallaxFactor = 0.2f;
        [SerializeField] private Transform tileA;
        [SerializeField] private Transform tileB;
        [SerializeField] private float tileHeight = 10.24f;

        private float startCamY;

        /// <summary>
        /// Mencatat posisi awal Y kamera sebagai titik acuan pergeseran parallax.
        /// </summary>
        private void Start()
        {
            if (camTransform == null && Camera.main != null)
                camTransform = Camera.main.transform;

            if (camTransform != null)
                startCamY = camTransform.position.y;
        }

        /// <summary>
        /// Menggulir dua tile latar secara berulang menggunakan operasi modulo agar mulus tanpa putus.
        /// </summary>
        private void LateUpdate()
        {
            if (camTransform == null || tileA == null || tileB == null || tileHeight <= 0f) return;

            // Hitung jarak naik kamera lalu kalikan parallaxFactor (< 1 agar bergerak lebih lambat dari foreground)
            float deltaY = Mathf.Max(0f, camTransform.position.y - startCamY);
            // Modulo tileHeight membuat tileA & tileB berulang mulus ke bawah tanpa celah
            float offset = (deltaY * parallaxFactor) % tileHeight;

            tileA.localPosition = new Vector3(0f, -offset, tileA.localPosition.z);
            tileB.localPosition = new Vector3(0f, tileHeight - offset, tileB.localPosition.z);
        }
    }
}