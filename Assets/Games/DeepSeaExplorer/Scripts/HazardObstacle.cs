using UnityEngine;

namespace Multiverse.Games.DeepSeaExplorer
{
    public enum HazardType
    {
        Coral,
        SeaMine
    }

    /// <summary>
    /// Rintangan bawah laut (Coral dan SeaMine) yang mengurangi Hull kapal selam saat tersentuh.
    /// </summary>
    public class HazardObstacle : MonoBehaviour, ISonarHighlightable
    {
        [Header("Konfigurasi Bahaya")]
        [SerializeField] private HazardType hazardType = HazardType.Coral;
        [SerializeField] private float damageOverride = -1f;
        [SerializeField] private bool deactivateMineOnHit = true;

        [Header("Gerakan SeaMine")]
        [SerializeField] private float bobAmplitude = 0.6f;
        [SerializeField] private float bobFrequency = 1.5f;
        [SerializeField] private bool randomizeBobPhase = true;

        [Header("Visual Sonar")]
        [SerializeField] private Color sonarHighlightColor = new Color(1f, 0.25f, 0.2f, 1f);
        [SerializeField] private GameObject sonarIndicator;

        private Vector3 initialLocalPosition;
        private float bobPhase;
        private Renderer[] cachedRenderers;
        private float highlightTimer;

        private void Awake()
        {
            initialLocalPosition = transform.localPosition;
            bobPhase = randomizeBobPhase ? Random.Range(0f, Mathf.PI * 2f) : 0f;
            cachedRenderers = GetComponentsInChildren<Renderer>();
            if (sonarIndicator != null) sonarIndicator.SetActive(false);
        }

        private void OnEnable()
        {
            transform.localPosition = initialLocalPosition;
        }

        private void Update()
        {
            if (hazardType == HazardType.SeaMine && bobAmplitude > 0f && bobFrequency > 0f)
            {
                float offsetY = Mathf.Sin(Time.time * bobFrequency + bobPhase) * bobAmplitude;
                transform.localPosition = initialLocalPosition + Vector3.up * offsetY;
            }

            if (highlightTimer > 0f)
            {
                highlightTimer -= Time.deltaTime;
                if (highlightTimer <= 0f)
                {
                    ClearSonarHighlight();
                }
            }
        }

        private void OnDisable()
        {
            ClearSonarHighlight();
        }

        private void OnTriggerEnter(Collider other)
        {
            HandleCollision(other);
        }

        private void OnCollisionEnter(Collision collision)
        {
            HandleCollision(collision.collider);
        }

        public void TriggerSonarHighlight(float duration)
        {
            highlightTimer = Mathf.Max(highlightTimer, duration);
            SonarVisualUtility.ApplyHighlight(cachedRenderers, sonarHighlightColor);
            if (sonarIndicator != null) sonarIndicator.SetActive(true);
        }

        private void ClearSonarHighlight()
        {
            highlightTimer = 0f;
            SonarVisualUtility.ClearHighlight(cachedRenderers);
            if (sonarIndicator != null) sonarIndicator.SetActive(false);
        }

        private void HandleCollision(Collider other)
        {
            if (other == null) return;

            SubmarineController sub = other.GetComponentInParent<SubmarineController>();
            float damage = GetDamage();

            if (sub != null)
            {
                if (sub.TryApplyDamage(damage) && hazardType == HazardType.SeaMine && deactivateMineOnHit)
                {
                    gameObject.SetActive(false);
                }
                return;
            }

            if (other.CompareTag("Player"))
            {
                DeepSeaExplorerManager manager = FindObjectOfType<DeepSeaExplorerManager>();
                if (manager != null && manager.CurrentState == GameState.Diving)
                {
                    DeepSeaAudioManager.Instance?.PlayHit();
                    manager.TakeHullDamage(damage);
                    if (hazardType == HazardType.SeaMine && deactivateMineOnHit)
                    {
                        gameObject.SetActive(false);
                    }
                }
            }
        }

        private float GetDamage()
        {
            if (damageOverride >= 0f) return damageOverride;

            return hazardType switch
            {
                HazardType.Coral => 15f,
                HazardType.SeaMine => 40f,
                _ => 15f
            };
        }
    }
}

