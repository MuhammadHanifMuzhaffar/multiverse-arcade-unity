using UnityEngine;

namespace Multiverse.Games.AlpineProvingGround
{
    /// <summary>
    /// Kapal pemain: pindah lajur dengan A/D atau panah (PRD 6.1).
    /// Input dibaca saat tombol ditekan; satu input diantrekan selama tween berjalan.
    /// </summary>
    public class AlpineLanePlayer : MonoBehaviour
    {
        [SerializeField] private AlpineProvingGroundManager manager;
        [SerializeField] private float laneWidth = 2.5f;
        [SerializeField] private int laneCount = 3;
        [SerializeField] private float switchDuration = 0.12f;

        private int currentLane;
        private int targetLane;
        private int queuedDirection;
        private float fromX;
        private float progress;
        private bool switching;

        private void Start()
        {
            currentLane = targetLane = laneCount / 2;
            Vector3 p = transform.position;
            p.x = LaneX(currentLane);
            transform.position = p;
        }

        private void Update()
        {
            if (manager != null && manager.IsGameOver) return;

            int direction = 0;
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) direction = -1;
            else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) direction = 1;

            if (direction != 0)
            {
                if (!switching) BeginSwitch(direction);
                else queuedDirection = direction;
            }

            if (!switching) return;

            progress += Time.deltaTime / Mathf.Max(0.01f, switchDuration);
            float eased = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress));
            Vector3 pos = transform.position;
            pos.x = Mathf.Lerp(fromX, LaneX(targetLane), eased);
            transform.position = pos;

            if (progress >= 1f)
            {
                switching = false;
                currentLane = targetLane;
                if (queuedDirection != 0)
                {
                    int next = queuedDirection;
                    queuedDirection = 0;
                    BeginSwitch(next);
                }
            }
        }

        private void BeginSwitch(int direction)
        {
            int next = Mathf.Clamp(currentLane + direction, 0, laneCount - 1);
            if (next == currentLane) return;

            targetLane = next;
            fromX = transform.position.x;
            progress = 0f;
            switching = true;
        }

        private float LaneX(int lane)
        {
            return (lane - (laneCount - 1) * 0.5f) * laneWidth;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (manager == null || manager.IsGameOver) return;

            if (other.GetComponent<AlpineObstacle>() != null)
            {
                manager.TriggerGameOver();
                return;
            }

            AlpinePickup pickup = other.GetComponent<AlpinePickup>();
            if (pickup != null)
            {
                manager.AddBonusDistance(pickup.BonusMeters);
                Destroy(other.gameObject);
            }
        }
    }
}
