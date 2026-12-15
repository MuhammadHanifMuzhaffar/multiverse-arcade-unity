using UnityEngine;

namespace Multiverse.Games.DeepSeaExplorer
{
    public enum HazardType
    {
        Coral,
        SeaMine
    }

    // [ISI] Komponen rintangan laut (Coral dan SeaMine) yang memberi damage ke Hull kapal selam serta menggerakkan ranjau naik-turun.
    // [INPUT -> OUTPUT] Tabrakan Trigger/Collision dengan kapal selam -> memanggil TryApplyDamage() dan menonaktifkan SeaMine jika meledak.
    // [BISA DIUBAH] hazardType, damageOverride, deactivateMineOnHit, bobAmplitude, dan bobFrequency di Inspector.
    public class HazardObstacle : MonoBehaviour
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
        [SerializeField] private GameObject sonarIndicator;

        private Vector3 initialLocalPosition;
        private float bobPhase;
        private float highlightTimer;

        private void Awake()
        {
            initialLocalPosition = transform.localPosition;
            bobPhase = randomizeBobPhase ? Random.Range(0f, Mathf.PI * 2f) : 0f;
            if (sonarIndicator != null) sonarIndicator.SetActive(false);
        }

        private void OnEnable()
        {
            transform.localPosition = initialLocalPosition;
        }

        // [ISI] Menggerakkan SeaMine bergoyang naik-turun menggunakan gelombang sinus dan mengatur timer indikator Sonar opsional.
        // [INPUT -> OUTPUT] Time.time & bobPhase -> mengubah transform.localPosition pada sumbu Y khusus untuk tipe SeaMine.
        // [BISA DIUBAH] bobAmplitude (jarak ayunan), bobFrequency (kecepatan ayunan), dan randomizeBobPhase di Inspector.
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
            if (sonarIndicator != null) sonarIndicator.SetActive(true);
        }

        private void ClearSonarHighlight()
        {
            highlightTimer = 0f;
            if (sonarIndicator != null) sonarIndicator.SetActive(false);
        }

        // [ISI] Menangani benturan Trigger maupun Physics Collision dengan kapal selam dan menyalurkan damage sesuai tipe rintangan.
        // [INPUT -> OUTPUT] Collider pemain -> memanggil SubmarineController.TryApplyDamage() (atau TakeHullDamage fallback) dan menonaktifkan SeaMine jika deactivateMineOnHit aktif.
        // [BISA DIUBAH] Nilai damage default di GetDamage() (-15 Coral, -40 SeaMine) atau via damageOverride di Inspector.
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

