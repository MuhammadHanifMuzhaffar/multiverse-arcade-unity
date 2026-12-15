using System.Collections.Generic;
using UnityEngine;

namespace Multiverse.Games.DeepSeaExplorer
{
    // [ISI] Mengatur gerak 2.5D kapal selam di bidang X-Y, pemicu awal Diving, Sonar Ping + highlight material, lampu sorot baterai, dan invulnerability.
    // [INPUT -> OUTPUT] Input WASD/Arrow/Space + tabrakan HazardObstacle -> menggerakkan posisi kapal, memutar SFX Sonar & menukar material target, meredupkan SpotLight, dan mengurangi Hull.
    // [BISA DIUBAH] moveSpeed, waterDamping, minX/maxX, sonarRadius, sonarHighlightDuration, invulnerabilityDuration, warna highlight, dan intensitas SpotLight.
    public class SubmarineController : MonoBehaviour
    {
        private struct HighlightEntry
        {
            public Material[] OriginalMaterials;
            public float RemainingTime;
        }

        [Header("Referensi")]
        [SerializeField] private DeepSeaExplorerManager manager;
        [SerializeField] private Light spotLight;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private ParticleSystem sonarPulseVfx;

        [Header("Pergerakan 2.5D (X-Y)")]
        [SerializeField] private float moveSpeed = 4f;
        [SerializeField] private float waterDamping = 3f;
        [SerializeField] private bool useMovementBounds = true;
        [SerializeField] private float minX = -8f;
        [SerializeField] private float maxX = 8f;
        [SerializeField] private bool clampTopToStartY = true;
        [SerializeField] private float tiltAngle = 15f;

        [Header("Sonar")]
        [SerializeField] private float sonarRadius = 25f;
        [SerializeField] private float sonarHighlightDuration = 2.5f;
        [SerializeField] private LayerMask sonarLayerMask = ~0;
        [SerializeField] private string[] sonarFallbackTags = { "Collectible", "Item", "Hazard", "Obstacle" };
        [SerializeField] private Color hazardHighlightColor = new Color(1f, 0.28f, 0.1f, 1f);
        [SerializeField] private Color collectibleHighlightColor = new Color(0.1f, 0.95f, 1f, 1f);

        [Header("Lampu Sorot Baterai")]
        [SerializeField] private float minPoweredIntensity = 1.5f;
        [SerializeField] private float minPoweredRange = 8f;
        [SerializeField] private float emptyBatteryIntensity = 0.15f;
        [SerializeField] private float emptyBatteryRange = 3f;

        [Header("Benturan & Invulnerability")]
        [SerializeField] private float invulnerabilityDuration = 1f;
        [SerializeField] private float blinkInterval = 0.1f;

        private readonly Collider[] sonarHits = new Collider[64];
        private readonly Dictionary<Renderer, HighlightEntry> activeHighlights = new Dictionary<Renderer, HighlightEntry>();
        private readonly List<Renderer> highlightedRenderers = new List<Renderer>();

        private Material hazardHighlightMaterial;
        private Material collectibleHighlightMaterial;

        private Vector2 velocity;
        private float startY;
        private float fullLightIntensity = 5f;
        private float fullLightRange = 18f;
        private float invulnerabilityTimer;
        private float blinkTimer;
        private bool isBlinkVisible = true;
        private Renderer[] hullRenderers;

        public bool IsInvulnerable => invulnerabilityTimer > 0f;

        // [ISI] Menyiapkan referensi Manager/SpotLight, daftar seluruh Renderer anak untuk efek kedip, dan membuat 2 material solid Unlit untuk highlight Sonar.
        // [INPUT -> OUTPUT] Komponen scene & warna highlight di Inspector -> mengisi hullRenderers, hazardHighlightMaterial, dan collectibleHighlightMaterial.
        // [BISA DIUBAH] hazardHighlightColor (warna bahaya) dan collectibleHighlightColor (warna item) di Inspector.
        private void Awake()
        {
            if (manager == null)
            {
                manager = FindObjectOfType<DeepSeaExplorerManager>();
            }

            if (spotLight == null)
            {
                spotLight = GetComponentInChildren<Light>();
            }

            if (spotLight != null)
            {
                if (spotLight.intensity > 0f) fullLightIntensity = spotLight.intensity;
                if (spotLight.range > 0f) fullLightRange = spotLight.range;
            }

            hullRenderers = (visualRoot != null ? visualRoot : transform).GetComponentsInChildren<Renderer>();

            hazardHighlightMaterial = CreateHighlightMaterial(hazardHighlightColor);
            collectibleHighlightMaterial = CreateHighlightMaterial(collectibleHighlightColor);
        }

        private void Start()
        {
            startY = transform.position.y;
            UpdateSpotLight();
        }

        // [ISI] Loop utama kontrol pemain: memperbarui timer highlight/invulnerability/lampu, memulai state Diving saat tombol gerak ditekan, menggerakkan kapal, dan memicu Sonar (Space).
        // [INPUT -> OUTPUT] Input.GetAxis / GetKeyDown(Space) + state Manager -> memanggil StartDive(), MoveSubmarine(), dan TriggerSonarPing().
        // [BISA DIUBAH] KeyCode.Space jika ingin mengganti tombol aktivasi Sonar.
        private void Update()
        {
            if (manager == null) return;

            UpdateHighlights(Time.deltaTime);
            UpdateInvulnerability(Time.deltaTime);
            UpdateSpotLight();

            if (manager.CurrentState == GameState.Paused || manager.CurrentState == GameState.Failed)
            {
                return;
            }

            Vector2 input = ReadMovementInput();

            if (manager.CurrentState == GameState.Ready)
            {
                if (input.sqrMagnitude > 0.001f || HasMovementKeyDown())
                {
                    manager.StartDive();
                }
                else
                {
                    return;
                }
            }

            MoveSubmarine(input, Time.deltaTime);

            if (Input.GetKeyDown(KeyCode.Space) && manager.TryUseSonar())
            {
                TriggerSonarPing();
            }
        }

        private void OnDisable()
        {
            SetHullRenderersVisible(true);
            ClearAllHighlights();
        }

        private void OnDestroy()
        {
            ClearAllHighlights();
            if (hazardHighlightMaterial != null) Destroy(hazardHighlightMaterial);
            if (collectibleHighlightMaterial != null) Destroy(collectibleHighlightMaterial);
        }

        // [ISI] Menerima damage dari rintangan jika tidak sedang invulnerable, mengaktifkan kebal sesaat, serta memicu audio hit.
        // [INPUT -> OUTPUT] Nilai damage dari HazardObstacle -> memanggil PlayHit(), TakeHullDamage(), dan memulai invulnerabilityTimer.
        // [BISA DIUBAH] invulnerabilityDuration (durasi kebal dalam detik) dan blinkInterval (kecepatan kedip) di Inspector.
        public bool TryApplyDamage(float damage)
        {
            if (manager == null || manager.CurrentState != GameState.Diving || IsInvulnerable)
            {
                return false;
            }

            invulnerabilityTimer = invulnerabilityDuration;
            blinkTimer = 0f;
            isBlinkVisible = true;
            DeepSeaAudioManager.Instance?.PlayHit();
            manager.TakeHullDamage(damage);
            return true;
        }

        private static Vector2 ReadMovementInput()
        {
            Vector2 input = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
            if (input.sqrMagnitude > 1f)
            {
                input.Normalize();
            }
            return input;
        }

        private static bool HasMovementKeyDown()
        {
            return Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.S) ||
                   Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.D) ||
                   Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow) ||
                   Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow);
        }

        // [ISI] Menggerakkan kapal selam di sumbu X-Y dengan interpolasi inersia air, membatasi area X/atas, dan memiringkan visualRoot.
        // [INPUT -> OUTPUT] Vektor input WASD/Arrow + deltaTime -> memperbarui transform.position dan visualRoot.localRotation.
        // [BISA DIUBAH] moveSpeed (kecepatan maksimal), waterDamping (kelambanan air), minX/maxX (batas kiri-kanan), tiltAngle (sudut miring).
        private void MoveSubmarine(Vector2 input, float deltaTime)
        {
            Vector2 targetVelocity = input * moveSpeed;
            float blend = 1f - Mathf.Exp(-waterDamping * deltaTime);
            velocity = Vector2.Lerp(velocity, targetVelocity, blend);

            Vector3 pos = transform.position;
            pos.x += velocity.x * deltaTime;
            pos.y += velocity.y * deltaTime;

            if (useMovementBounds)
            {
                pos.x = Mathf.Clamp(pos.x, minX, maxX);
            }

            if (clampTopToStartY && pos.y > startY)
            {
                pos.y = startY;
                if (velocity.y > 0f) velocity.y = 0f;
            }

            transform.position = pos;

            if (visualRoot != null)
            {
                float normalizedSpeedY = moveSpeed > 0f ? Mathf.Clamp(velocity.y / moveSpeed, -1f, 1f) : 0f;
                Quaternion targetRot = Quaternion.Euler(0f, 0f, normalizedSpeedY * tiltAngle);
                visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, targetRot, blend);
            }
        }

        // [ISI] Memutar efek audio/partikel Sonar, mendeteksi HazardObstacle & CollectibleItem di sekitar, lalu menukar seluruh slot materialnya sementara.
        // [INPUT -> OUTPUT] OverlapSphereNonAlloc di sekitar kapal -> memutar PlaySonar(), efek partikel opsional, dan mengganti sharedMaterials target selama 2.5 detik.
        // [BISA DIUBAH] sonarRadius (jarak deteksi), sonarHighlightDuration (lama sorotan), sonarLayerMask, dan sonarFallbackTags.
        private void TriggerSonarPing()
        {
            DeepSeaAudioManager.Instance?.PlaySonar();

            if (sonarPulseVfx != null)
            {
                sonarPulseVfx.Play();
            }

            int hitCount = Physics.OverlapSphereNonAlloc(transform.position, sonarRadius, sonarHits, sonarLayerMask);
            for (int i = 0; i < hitCount; i++)
            {
                Collider col = sonarHits[i];
                if (col == null || col.transform.IsChildOf(transform)) continue;

                HazardObstacle hazard = col.GetComponentInParent<HazardObstacle>();
                if (hazard != null)
                {
                    HighlightObject(hazard.gameObject, hazardHighlightMaterial);
                    hazard.TriggerSonarHighlight(sonarHighlightDuration);
                    continue;
                }

                CollectibleItem collectible = col.GetComponentInParent<CollectibleItem>();
                if (collectible != null)
                {
                    HighlightObject(collectible.gameObject, collectibleHighlightMaterial);
                    collectible.TriggerSonarHighlight(sonarHighlightDuration);
                    continue;
                }

                if (MatchesFallbackSonarFilter(col.gameObject))
                {
                    HighlightObject(col.gameObject, collectibleHighlightMaterial);
                }
            }
        }

        private bool MatchesFallbackSonarFilter(GameObject obj)
        {
            if (sonarLayerMask.value != ~0 && ((1 << obj.layer) & sonarLayerMask.value) != 0)
            {
                return true;
            }

            for (int i = 0; i < sonarFallbackTags.Length; i++)
            {
                string tagName = sonarFallbackTags[i];
                if (!string.IsNullOrEmpty(tagName) && string.Equals(obj.tag, tagName, System.StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        // [ISI] Menyimpan array sharedMaterials asli setiap Renderer lalu mengganti seluruh slot materialnya, serta mengembalikannya saat durasi habis.
        // [INPUT -> OUTPUT] GameObject target + highlightMaterial + deltaTime -> menukar/memulihkan Renderer.sharedMaterials dan membersihkan material buatan di OnDestroy.
        // [BISA DIUBAH] Shader di CreateHighlightMaterial (Unlit/Color atau Standard) jika ingin tampilan highlight berbeda.
        private void HighlightObject(GameObject target, Material highlightMaterial)
        {
            if (target == null || highlightMaterial == null) return;

            Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;

                if (!activeHighlights.TryGetValue(r, out HighlightEntry entry))
                {
                    Material[] originalMaterials = r.sharedMaterials;
                    Material[] swapMaterials = new Material[originalMaterials.Length];
                    for (int m = 0; m < swapMaterials.Length; m++)
                    {
                        swapMaterials[m] = highlightMaterial;
                    }

                    activeHighlights[r] = new HighlightEntry
                    {
                        OriginalMaterials = originalMaterials,
                        RemainingTime = sonarHighlightDuration
                    };
                    highlightedRenderers.Add(r);
                    r.sharedMaterials = swapMaterials;
                }
                else
                {
                    entry.RemainingTime = sonarHighlightDuration;
                    activeHighlights[r] = entry;
                }
            }
        }

        private void UpdateHighlights(float deltaTime)
        {
            for (int i = highlightedRenderers.Count - 1; i >= 0; i--)
            {
                Renderer r = highlightedRenderers[i];
                if (r == null)
                {
                    activeHighlights.Remove(r);
                    highlightedRenderers.RemoveAt(i);
                    continue;
                }

                HighlightEntry entry = activeHighlights[r];
                entry.RemainingTime -= deltaTime;
                if (entry.RemainingTime <= 0f)
                {
                    r.sharedMaterials = entry.OriginalMaterials;
                    activeHighlights.Remove(r);
                    highlightedRenderers.RemoveAt(i);
                }
                else
                {
                    activeHighlights[r] = entry;
                }
            }
        }

        private void ClearAllHighlights()
        {
            for (int i = 0; i < highlightedRenderers.Count; i++)
            {
                Renderer r = highlightedRenderers[i];
                if (r != null && activeHighlights.TryGetValue(r, out HighlightEntry entry))
                {
                    r.sharedMaterials = entry.OriginalMaterials;
                }
            }
            activeHighlights.Clear();
            highlightedRenderers.Clear();
        }

        private static Material CreateHighlightMaterial(Color color)
        {
            Shader shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Standard");

            Material mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color);
            }
            return mat;
        }

        // [ISI] Menghubungkan intensitas dan jangkauan Spot Light kapal selam dengan rasio baterai tersisa.
        // [INPUT -> OUTPUT] manager.CurrentBattery & BatteryRatio -> mengatur spotLight.intensity dan spotLight.range (sangat redup jika baterai 0).
        // [BISA DIUBAH] minPoweredIntensity, minPoweredRange, emptyBatteryIntensity, dan emptyBatteryRange di Inspector.
        private void UpdateSpotLight()
        {
            if (spotLight == null || manager == null) return;

            if (manager.CurrentBattery <= 0f)
            {
                spotLight.intensity = emptyBatteryIntensity;
                spotLight.range = emptyBatteryRange;
                return;
            }

            float ratio = Mathf.Clamp01(manager.BatteryRatio);
            spotLight.intensity = Mathf.Lerp(minPoweredIntensity, fullLightIntensity, ratio);
            spotLight.range = Mathf.Lerp(minPoweredRange, fullLightRange, ratio);
        }

        // [ISI] Mengatur hitung mundur invulnerability dan mengedipkan seluruh mesh anak kapal selam secara serempak selama masa kebal.
        // [INPUT -> OUTPUT] invulnerabilityTimer & deltaTime -> mengaktifkan/menonaktifkan Renderer.enabled pada hullRenderers lalu memastikannya tampil kembali saat selesai.
        // [BISA DIUBAH] blinkInterval dan invulnerabilityDuration di Inspector.
        private void UpdateInvulnerability(float deltaTime)
        {
            if (invulnerabilityTimer <= 0f) return;

            invulnerabilityTimer -= deltaTime;
            if (invulnerabilityTimer <= 0f)
            {
                invulnerabilityTimer = 0f;
                isBlinkVisible = true;
                SetHullRenderersVisible(true);
                return;
            }

            blinkTimer += deltaTime;
            if (blinkTimer >= blinkInterval)
            {
                blinkTimer = 0f;
                isBlinkVisible = !isBlinkVisible;
                SetHullRenderersVisible(isBlinkVisible);
            }
        }

        private void SetHullRenderersVisible(bool visible)
        {
            if (hullRenderers == null) return;
            for (int i = 0; i < hullRenderers.Length; i++)
            {
                Renderer r = hullRenderers[i];
                if (r == null || (sonarPulseVfx != null && r.gameObject == sonarPulseVfx.gameObject)) continue;
                r.enabled = visible;
            }
        }
    }
}
