using UnityEngine;

namespace Multiverse.Games.AlpineProvingGround
{
    /// <summary>
    /// Menggerakkan objek ke arah pemain (-Z) sesuai kecepatan manager, lalu menghapusnya
    /// setelah lewat. Dipasang otomatis oleh AlpineObstacleSpawner.
    /// </summary>
    public class AlpineScroller : MonoBehaviour
    {
        [SerializeField] private float despawnZ = -10f;

        private AlpineProvingGroundManager manager;

        public void Init(AlpineProvingGroundManager gameManager)
        {
            manager = gameManager;
        }

        private void Update()
        {
            if (manager == null || manager.IsGameOver) return;

            transform.position += Vector3.back * (manager.CurrentSpeed * Time.deltaTime);
            if (transform.position.z < despawnZ)
            {
                Destroy(gameObject);
            }
        }
    }
}
