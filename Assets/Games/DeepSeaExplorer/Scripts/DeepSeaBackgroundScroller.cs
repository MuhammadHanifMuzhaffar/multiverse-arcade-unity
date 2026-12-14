using UnityEngine;

namespace Multiverse.Games.DeepSeaExplorer
{
    /// <summary>
    /// Menggulirkan background laut bawah air prosedural secara kontinu dan meredupkannya sesuai kedalaman.
    /// </summary>
    public class DeepSeaBackgroundScroller : MonoBehaviour
    {
        [Header("Referensi")]
        [SerializeField] private DeepSeaExplorerManager manager;
        [SerializeField] private Transform submarineTransform;
        [SerializeField] private Renderer targetRenderer;

        [Header("Scrolling & Kedalaman")]
        [SerializeField] private float depthScrollFactor = 0.03f;
        [SerializeField] private float driftScrollSpeed = 0.02f;
        [SerializeField] private float maxAbyssDepth = 250f;
        [SerializeField] private Color shallowTint = new Color(0.2f, 0.55f, 0.78f, 1f);
        [SerializeField] private Color abyssTint = new Color(0.015f, 0.03f, 0.06f, 1f);

        private Material runtimeMaterial;
        private Texture2D proceduralTexture;
        private float startY;
        private float driftOffset;

        private void Awake()
        {
            if (manager == null) manager = FindObjectOfType<DeepSeaExplorerManager>();
            if (targetRenderer == null) targetRenderer = GetComponent<Renderer>();

            if (submarineTransform == null)
            {
                SubmarineController sub = FindObjectOfType<SubmarineController>();
                if (sub != null) submarineTransform = sub.transform;
            }
        }

        private void Start()
        {
            startY = submarineTransform != null ? submarineTransform.position.y : 0f;
            InitializeMaterial();
            UpdateVisuals(0f);
        }

        private void Update()
        {
            UpdateVisuals(Time.deltaTime);
        }

        private void OnDestroy()
        {
            if (runtimeMaterial != null) Destroy(runtimeMaterial);
            if (proceduralTexture != null) Destroy(proceduralTexture);
        }

        private void InitializeMaterial()
        {
            if (targetRenderer == null) return;

            if (targetRenderer.sharedMaterial != null)
            {
                runtimeMaterial = targetRenderer.material;
            }
            else
            {
                Shader shader = Shader.Find("Standard");
                if (shader == null) shader = Shader.Find("Unlit/Texture");
                runtimeMaterial = new Material(shader);
                targetRenderer.sharedMaterial = runtimeMaterial;
            }

            if (runtimeMaterial.mainTexture == null)
            {
                proceduralTexture = CreateSeamlessOceanTexture(256);
                runtimeMaterial.mainTexture = proceduralTexture;
            }

            if (runtimeMaterial.HasProperty("_EmissionColor") && runtimeMaterial.mainTexture != null)
            {
                runtimeMaterial.EnableKeyword("_EMISSION");
                runtimeMaterial.SetTexture("_EmissionMap", runtimeMaterial.mainTexture);
            }
        }

        private void UpdateVisuals(float deltaTime)
        {
            if (runtimeMaterial == null) return;

            float depth = manager != null
                ? manager.DepthMeters
                : (submarineTransform != null ? Mathf.Max(0f, startY - submarineTransform.position.y) : 0f);

            bool canDrift = manager == null || manager.CurrentState == GameState.Diving || manager.CurrentState == GameState.Ready;
            if (canDrift)
            {
                driftOffset += driftScrollSpeed * deltaTime;
            }

            float scrollY = Mathf.Repeat(-(depth * depthScrollFactor + driftOffset), 1f);
            runtimeMaterial.mainTextureOffset = new Vector2(0f, scrollY);

            float t = maxAbyssDepth > 0f ? Mathf.Clamp01(depth / maxAbyssDepth) : 1f;
            Color currentTint = Color.Lerp(shallowTint, abyssTint, t);
            runtimeMaterial.color = currentTint;

            if (runtimeMaterial.HasProperty("_EmissionColor"))
            {
                runtimeMaterial.SetColor("_EmissionColor", currentTint * Mathf.Lerp(0.5f, 0.04f, t));
            }
        }

        private static Texture2D CreateSeamlessOceanTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            Color[] pixels = new Color[size * size];
            Color baseDark = new Color(0.05f, 0.16f, 0.28f, 1f);
            Color baseLight = new Color(0.12f, 0.36f, 0.54f, 1f);
            Color bubbleTint = new Color(0.45f, 0.78f, 0.95f, 1f);

            Vector3[] bubbles =
            {
                new Vector3(0.18f, 0.22f, 0.035f),
                new Vector3(0.72f, 0.14f, 0.025f),
                new Vector3(0.42f, 0.55f, 0.042f),
                new Vector3(0.84f, 0.68f, 0.030f),
                new Vector3(0.28f, 0.85f, 0.022f),
                new Vector3(0.60f, 0.38f, 0.028f)
            };

            float twoPi = Mathf.PI * 2f;
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;

                    float waveA = Mathf.Sin(twoPi * (u * 2f + v * 1f)) * 0.5f + 0.5f;
                    float waveB = Mathf.Cos(twoPi * (u * 3f - v * 2f)) * 0.5f + 0.5f;
                    float verticalBand = Mathf.Sin(twoPi * v) * 0.5f + 0.5f;
                    float pattern = waveA * 0.45f + waveB * 0.35f + verticalBand * 0.2f;

                    Color c = Color.Lerp(baseDark, baseLight, pattern);

                    float bubbleStrength = 0f;
                    for (int b = 0; b < bubbles.Length; b++)
                    {
                        float dx = Mathf.Abs(u - bubbles[b].x);
                        float dy = Mathf.Abs(v - bubbles[b].y);
                        if (dx > 0.5f) dx = 1f - dx;
                        if (dy > 0.5f) dy = 1f - dy;

                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float r = bubbles[b].z;
                        if (dist < r)
                        {
                            float edge = 1f - (dist / r);
                            bubbleStrength = Mathf.Max(bubbleStrength, edge * edge * 0.35f);
                        }
                    }

                    pixels[y * size + x] = Color.Lerp(c, bubbleTint, bubbleStrength);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }
    }
}
