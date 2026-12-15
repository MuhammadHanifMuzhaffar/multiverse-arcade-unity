using UnityEngine;

namespace Multiverse.Games.DeepSeaExplorer
{
    // [ISI] Menggerakkan kamera mengikuti posisi target kapal selam secara halus pada bidang X-Y dengan tetap menjaga jarak Z kamera.
    // [INPUT -> OUTPUT] Posisi Transform target -> memperbarui transform.position kamera melalui Vector3.SmoothDamp di LateUpdate.
    // [BISA DIUBAH] offset, smoothTime (kelambatan kamera), followX, minX, dan maxX di Inspector.
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector2 offset = new Vector2(0f, -1.5f);
        [SerializeField] private float smoothTime = 0.2f;

        [Header("Batas Horizontal")]
        [SerializeField] private bool followX = true;
        [SerializeField] private float minX = -3.5f;
        [SerializeField] private float maxX = 3.5f;

        private float fixedZ;
        private Vector3 velocity;

        // [ISI] Menyimpan posisi Z awal kamera dan mencari SubmarineController otomatis jika target kosong.
        // [INPUT -> OUTPUT] transform.position.z & SubmarineController di scene -> mengisi fixedZ dan target.
        // [BISA DIUBAH] Target Transform dapat langsung di-assign di Inspector.
        private void Awake()
        {
            fixedZ = transform.position.z;

            if (target == null)
            {
                SubmarineController sub = FindObjectOfType<SubmarineController>();
                if (sub != null) target = sub.transform;
            }
        }

        // [ISI] Menghitung posisi tujuan kamera setelah pergerakan frame selesai lalu menginterpolasinya secara halus.
        // [INPUT -> OUTPUT] target.position + offset -> menggeser posisi X-Y kamera dengan batas minX/maxX sambil mempertahankan fixedZ.
        // [BISA DIUBAH] smoothTime (makin besar makin lambat mengejar) dan minX/maxX di Inspector.
        private void LateUpdate()
        {
            if (target == null) return;

            float targetX = followX
                ? Mathf.Clamp(target.position.x + offset.x, minX, maxX)
                : transform.position.x;
            float targetY = target.position.y + offset.y;

            Vector3 desired = new Vector3(targetX, targetY, fixedZ);
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
        }
    }
}

