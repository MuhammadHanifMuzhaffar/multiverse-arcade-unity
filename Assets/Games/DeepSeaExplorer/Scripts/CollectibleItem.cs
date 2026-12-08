using UnityEngine;

namespace Multiverse.Games.DeepSeaExplorer
{
    public enum CollectibleType
    {
        OxygenTank,
        BatteryPack,
        RepairKit,
        Treasure
    }

    /// <summary>
    /// Item yang dapat dikumpulkan kapal selam untuk memulihkan statistik atau menambah skor.
    /// </summary>
    public class CollectibleItem : MonoBehaviour, ISonarHighlightable
    {
        [Header("Konfigurasi Item")]
        [SerializeField] private CollectibleType itemType = CollectibleType.OxygenTank;
        [SerializeField] private float amountOverride = -1f;

        [Header("Visual & Sonar")]
        [SerializeField] private float rotateSpeed = 45f;
        [SerializeField] private Color sonarHighlightColor = new Color(0.2f, 1f, 0.6f, 1f);
        [SerializeField] private GameObject sonarIndicator;

        private DeepSeaExplorerManager manager;
        private Renderer[] cachedRenderers;
        private float highlightTimer;

        private void Awake()
        {
            manager = FindObjectOfType<DeepSeaExplorerManager>();
            cachedRenderers = GetComponentsInChildren<Renderer>();
            if (sonarIndicator != null) sonarIndicator.SetActive(false);
        }

        private void Update()
        {
            if (rotateSpeed != 0f)
            {
                transform.Rotate(0f, rotateSpeed * Time.deltaTime, 0f, Space.Self);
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
            if (!IsPlayerCollider(other)) return;

            if (manager == null)
            {
                manager = FindObjectOfType<DeepSeaExplorerManager>();
            }

            if (manager == null || manager.CurrentState != GameState.Diving) return;

            ApplyEffect();
            DeepSeaAudioManager.Instance?.PlayCollect();
            gameObject.SetActive(false);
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

        private void ApplyEffect()
        {
            float value = GetValue();
            switch (itemType)
            {
                case CollectibleType.OxygenTank:
                    manager.CollectOxygenTank(value);
                    break;
                case CollectibleType.BatteryPack:
                    manager.CollectBatteryPack(value);
                    break;
                case CollectibleType.RepairKit:
                    manager.CollectRepairKit(value);
                    break;
                case CollectibleType.Treasure:
                    manager.AddTreasure(Mathf.RoundToInt(value));
                    break;
            }
        }

        private float GetValue()
        {
            if (amountOverride >= 0f) return amountOverride;

            return itemType switch
            {
                CollectibleType.OxygenTank => 30f,
                CollectibleType.BatteryPack => 25f,
                CollectibleType.RepairKit => 25f,
                CollectibleType.Treasure => 100f,
                _ => 0f
            };
        }

        private static bool IsPlayerCollider(Collider other)
        {
            return other.GetComponentInParent<SubmarineController>() != null || other.CompareTag("Player");
        }
    }
}

