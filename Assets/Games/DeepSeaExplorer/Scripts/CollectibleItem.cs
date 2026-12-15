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

    // [ISI] Komponen item koleksi bawah laut (O2, Baterai, RepairKit, Treasure) yang memulihkan statistik atau menambah skor saat diambil.
    // [INPUT -> OUTPUT] Trigger tabrakan dengan kapal selam -> memanggil fungsi pemulihan/skor di Manager, PlayCollect(), dan menonaktifkan item untuk pooling.
    // [BISA DIUBAH] itemType, amountOverride (jika >= 0 menimpa nilai default), dan rotateSpeed di Inspector.
    public class CollectibleItem : MonoBehaviour
    {
        [Header("Konfigurasi Item")]
        [SerializeField] private CollectibleType itemType = CollectibleType.OxygenTank;
        [SerializeField] private float amountOverride = -1f;

        [Header("Visual & Sonar")]
        [SerializeField] private float rotateSpeed = 45f;
        [SerializeField] private GameObject sonarIndicator;

        private DeepSeaExplorerManager manager;
        private float highlightTimer;

        private void Awake()
        {
            manager = FindObjectOfType<DeepSeaExplorerManager>();
            if (sonarIndicator != null) sonarIndicator.SetActive(false);
        }

        // [ISI] Memutar rotasi item tiap frame dan mematikan indikator opsional Sonar saat durasi sorotan habis.
        // [INPUT -> OUTPUT] Time.deltaTime -> memutar transform item dan mereset sonarIndicator saat highlightTimer <= 0.
        // [BISA DIUBAH] rotateSpeed (kecepatan putar dalam derajat/detik) di Inspector.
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

        // [ISI] Mendeteksi sentuhan kapal selam pada collider trigger item lalu memberikan efeknya ke Manager.
        // [INPUT -> OUTPUT] Collider pemain saat state Diving -> memanggil ApplyEffect(), PlayCollect(), dan SetActive(false) agar siap didaur ulang spawner.
        // [BISA DIUBAH] Nilai default efek di GetValue() (+30 O2, +25 Battery, +25 Hull, +100 Treasure) atau lewat amountOverride di Inspector.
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
            if (sonarIndicator != null) sonarIndicator.SetActive(true);
        }

        private void ClearSonarHighlight()
        {
            highlightTimer = 0f;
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

