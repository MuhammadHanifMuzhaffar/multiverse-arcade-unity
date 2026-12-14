using UnityEngine;

namespace Multiverse.Games.DeepSeaExplorer
{
    /// <summary>
    /// Menggerakkan kamera mengikuti target kapal selam secara halus pada bidang X-Y dengan batas horizontal.
    /// </summary>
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

        private void Awake()
        {
            fixedZ = transform.position.z;

            if (target == null)
            {
                SubmarineController sub = FindObjectOfType<SubmarineController>();
                if (sub != null) target = sub.transform;
            }
        }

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

