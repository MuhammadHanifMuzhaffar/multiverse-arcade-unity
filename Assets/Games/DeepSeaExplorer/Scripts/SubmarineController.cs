using System.Collections.Generic;
using UnityEngine;

namespace Multiverse.Games.DeepSeaExplorer
{
    /// <summary>
    /// Mengontrol pergerakan 2.5D kapal selam, sonar ping, lampu sorot baterai, dan invulnerability.
    /// </summary>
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
        [SerializeField] private SonarPulse sonarPulsePrefab;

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
            DeepSeaHudFeedback.Instance?.TriggerDamageVignette();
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

        private void TriggerSonarPing()
        {
            DeepSeaAudioManager.Instance?.PlaySonar();

            if (sonarPulseVfx != null)
            {
                sonarPulseVfx.Play();
            }

            if (sonarPulsePrefab != null)
            {
                SonarPulse pulse = Instantiate(sonarPulsePrefab, transform.position, Quaternion.identity);
                pulse.Play(sonarRadius);
            }
            else
            {
                SonarPulse.Spawn(transform.position, sonarRadius);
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
