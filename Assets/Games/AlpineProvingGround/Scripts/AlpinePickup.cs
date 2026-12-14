using UnityEngine;

namespace Multiverse.Games.AlpineProvingGround
{
    /// <summary>Pickup teal: bonus jarak (PRD 6.1: +50 m).</summary>
    public class AlpinePickup : MonoBehaviour
    {
        [SerializeField] private float bonusMeters = 50f;

        public float BonusMeters => bonusMeters;

        private void Update()
        {
            transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
        }
    }
}
