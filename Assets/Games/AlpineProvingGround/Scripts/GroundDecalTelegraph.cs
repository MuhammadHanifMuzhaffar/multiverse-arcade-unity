using UnityEngine;

namespace Multiverse.Games.AlpineProvingGround
{
    /// <summary>
    /// Penanda target jatuh di permukaan dek (Y = 0.02f) menggunakan quad decal
    /// dan bayangan jatuh yang membesar selama durasi telegraf 0,8 detik.
    /// </summary>
    public class GroundDecalTelegraph : MonoBehaviour, IPoolable
    {
        public const float DecalHeightY = 0.02f;

        [SerializeField] private Transform shadowQuadTransform;
        [SerializeField] private Transform crossQuadTransform;
        [SerializeField] private float minShadowScale = 0.25f;
        [SerializeField] private float maxShadowScale = 1.0f;

        public float Progress01 { get; private set; }
        public float CurrentShadowScale { get; private set; }
        public float Duration { get; private set; } = 0.8f;

        public void SetVisualTransforms(Transform shadowQuad, Transform crossQuad)
        {
            shadowQuadTransform = shadowQuad;
            crossQuadTransform = crossQuad;
        }

        public void Configure(float worldX, float worldZ, float duration)
        {
            Duration = Mathf.Max(0.01f, duration);
            transform.position = new Vector3(worldX, DecalHeightY, worldZ);
            if (crossQuadTransform != null)
            {
                crossQuadTransform.localScale = Vector3.one;
            }

            UpdateProgress(0f, worldZ);
        }

        public void UpdateProgress(float progress01, float worldZ)
        {
            Progress01 = Mathf.Clamp01(progress01);

            Vector3 pos = transform.position;
            pos.y = DecalHeightY;
            pos.z = worldZ;
            transform.position = pos;

            CurrentShadowScale = Mathf.Lerp(minShadowScale, maxShadowScale, Progress01);
            if (shadowQuadTransform != null)
            {
                shadowQuadTransform.localScale = new Vector3(CurrentShadowScale, CurrentShadowScale, CurrentShadowScale);
            }
        }

        public void OnSpawnedFromPool()
        {
            Progress01 = 0f;
            CurrentShadowScale = minShadowScale;
            Vector3 pos = transform.position;
            pos.y = DecalHeightY;
            transform.position = pos;
        }

        public void OnReturnedToPool()
        {
            Progress01 = 0f;
            CurrentShadowScale = minShadowScale;
        }
    }
}
