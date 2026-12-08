using System.Collections.Generic;
using UnityEngine;

namespace Multiverse.Games.DeepSeaExplorer
{
    public interface ISonarHighlightable
    {
        void TriggerSonarHighlight(float duration);
    }

    internal static class SonarVisualUtility
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static MaterialPropertyBlock sharedBlock;

        public static void ApplyHighlight(Renderer[] renderers, Color color)
        {
            if (renderers == null) return;
            sharedBlock ??= new MaterialPropertyBlock();

            sharedBlock.Clear();
            sharedBlock.SetColor(ColorId, color);
            sharedBlock.SetColor(BaseColorId, color);
            sharedBlock.SetColor(EmissionColorId, color * 2f);

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;

                if (r.sharedMaterial != null && !r.sharedMaterial.IsKeywordEnabled("_EMISSION"))
                {
                    r.material.EnableKeyword("_EMISSION");
                }
                r.SetPropertyBlock(sharedBlock);
            }
        }

        public static void ClearHighlight(Renderer[] renderers)
        {
            if (renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].SetPropertyBlock(null);
                }
            }
        }
    }

    /// <summary>
    /// Mengontrol pergerakan 2.5D kapal selam, sonar ping, lampu sorot baterai, dan invulnerability.
    /// </summary>
    public class SubmarineController : MonoBehaviour
    {
        private struct FallbackHighlight
        {
            public Renderer[] Renderers;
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
        [SerializeField] private Color fallbackSonarColor = Color.cyan;

        [Header("Lampu Sorot Baterai")]
        [SerializeField] private float minPoweredIntensity = 1.5f;
        [SerializeField] private float minPoweredRange = 8f;
        [SerializeField] private float emptyBatteryIntensity = 0.15f;
        [SerializeField] private float emptyBatteryRange = 3f;

        [Header("Benturan & Invulnerability")]
        [SerializeField] private float invulnerabilityDuration = 1f;
        [SerializeField] private float blinkInterval = 0.1f;

        private readonly Collider[] sonarHits = new Collider[64];
        private readonly List<FallbackHighlight> activeFallbackHighlights = new List<FallbackHighlight>();

        private Vector2 velocity;
        private float startY;
        private float fullLightIntensity = 5f;
        private float fullLightRange = 18f;
        private float invulnerabilityTimer;
        private float blinkTimer;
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

            hullRenderers = visualRoot != null
                ? visualRoot.GetComponentsInChildren<Renderer>()
                : GetComponentsInChildren<Renderer>();
        }

        private void Start()
        {
            startY = transform.position.y;
            UpdateSpotLight();
        }

        private void Update()
        {
            if (manager == null) return;

            UpdateFallbackHighlights(Time.deltaTime);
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
            ClearAllFallbackHighlights();
        }

        public bool TryApplyDamage(float damage)
        {
            if (manager == null || manager.CurrentState != GameState.Diving || IsInvulnerable)
            {
                return false;
            }

            invulnerabilityTimer = invulnerabilityDuration;
            blinkTimer = 0f;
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

                ISonarHighlightable target = col.GetComponentInParent<ISonarHighlightable>();
                if (target != null)
                {
                    target.TriggerSonarHighlight(sonarHighlightDuration);
                    continue;
                }

                if (MatchesFallbackSonarFilter(col.gameObject))
                {
                    HighlightFallbackObject(col.gameObject);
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

        private void HighlightFallbackObject(GameObject obj)
        {
            Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
            if (renderers == null || renderers.Length == 0) return;

            SonarVisualUtility.ApplyHighlight(renderers, fallbackSonarColor);
            activeFallbackHighlights.Add(new FallbackHighlight
            {
                Renderers = renderers,
                RemainingTime = sonarHighlightDuration
            });
        }

        private void UpdateFallbackHighlights(float deltaTime)
        {
            for (int i = activeFallbackHighlights.Count - 1; i >= 0; i--)
            {
                FallbackHighlight entry = activeFallbackHighlights[i];
                entry.RemainingTime -= deltaTime;
                if (entry.RemainingTime <= 0f)
                {
                    SonarVisualUtility.ClearHighlight(entry.Renderers);
                    activeFallbackHighlights.RemoveAt(i);
                }
                else
                {
                    activeFallbackHighlights[i] = entry;
                }
            }
        }

        private void ClearAllFallbackHighlights()
        {
            for (int i = 0; i < activeFallbackHighlights.Count; i++)
            {
                SonarVisualUtility.ClearHighlight(activeFallbackHighlights[i].Renderers);
            }
            activeFallbackHighlights.Clear();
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
                SetHullRenderersVisible(true);
                return;
            }

            blinkTimer += deltaTime;
            if (blinkTimer >= blinkInterval)
            {
                blinkTimer = 0f;
                ToggleHullRenderersVisible();
            }
        }

        private void SetHullRenderersVisible(bool visible)
        {
            if (hullRenderers == null) return;
            for (int i = 0; i < hullRenderers.Length; i++)
            {
                if (hullRenderers[i] != null) hullRenderers[i].enabled = visible;
            }
        }

        private void ToggleHullRenderersVisible()
        {
            if (hullRenderers == null) return;
            for (int i = 0; i < hullRenderers.Length; i++)
            {
                if (hullRenderers[i] != null) hullRenderers[i].enabled = !hullRenderers[i].enabled;
            }
        }
    }
}
