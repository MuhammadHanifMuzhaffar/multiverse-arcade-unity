using UnityEngine;

namespace Multiverse.Games.SkyGlider
{
    /// <summary>
    /// Zona arus angin naik yang melontarkan glider ke atas.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class UpdraftZone : MonoBehaviour
    {
        [SerializeField] private float boostVelocity = 22f;

        /// <summary>
        /// Memicu dorongan angin saat glider baru memasuki area trigger updraft.
        /// </summary>
        private void OnTriggerEnter2D(Collider2D other)
        {
            TryBoost(other);
        }

        /// <summary>
        /// Menjaga dorongan tetap aktif selama glider masih berada di dalam zona updraft.
        /// </summary>
        private void OnTriggerStay2D(Collider2D other)
        {
            TryBoost(other);
        }

        /// <summary>
        /// Mengecek apakah objek yang masuk adalah glider, lalu memberikan kecepatan naik.
        /// </summary>
        private void TryBoost(Collider2D other)
        {
            GliderController glider = other.GetComponent<GliderController>();
            if (glider != null)
            {
                glider.ApplyUpdraft(boostVelocity);
            }
        }
    }
}