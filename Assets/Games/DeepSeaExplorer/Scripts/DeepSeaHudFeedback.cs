using UnityEngine;
using UnityEngine.UI;

namespace Multiverse.Games.DeepSeaExplorer
{
    public class DeepSeaHudFeedback : MonoBehaviour
    {
        public static DeepSeaHudFeedback Instance { get; private set; }

        [SerializeField] private Canvas targetCanvas;
        [SerializeField] private float vignetteDuration = 0.35f;
        [SerializeField, Range(0f, 1f)] private float maxVignetteAlpha = 0.7f;

        private RawImage vignetteImage;
        private Texture2D vignetteTexture;
        private float vignetteTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            ResolveCanvas();
        }

        private void Start()
        {
            SetupVignette();
        }

        private void Update()
        {
            if (vignetteImage == null || vignetteTimer <= 0f) return;

            vignetteTimer = Mathf.Max(0f, vignetteTimer - Time.deltaTime);
            float alpha = vignetteDuration > 0f ? (vignetteTimer / vignetteDuration) * maxVignetteAlpha : 0f;
            SetVignetteAlpha(alpha);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (vignetteTexture != null) Destroy(vignetteTexture);
        }

        public void TriggerDamageVignette()
        {
            vignetteTimer = vignetteDuration;
            SetVignetteAlpha(maxVignetteAlpha);
        }

        private void ResolveCanvas()
        {
            if (targetCanvas != null) return;

            Canvas[] canvases = FindObjectsOfType<Canvas>(true);
            for (int i = 0; i < canvases.Length; i++)
            {
                if (canvases[i].isRootCanvas && canvases[i].renderMode != RenderMode.WorldSpace)
                {
                    targetCanvas = canvases[i];
                    return;
                }
            }

            GameObject canvasGo = new GameObject("DeepSeaFeedbackCanvas");
            targetCanvas = canvasGo.AddComponent<Canvas>();
            targetCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        private void SetupVignette()
        {
            if (targetCanvas == null) return;

            GameObject go = new GameObject("DamageVignette");
            go.transform.SetParent(targetCanvas.transform, false);
            go.transform.SetAsFirstSibling();

            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            vignetteTexture = CreateVignetteTexture(128);
            vignetteImage = go.AddComponent<RawImage>();
            vignetteImage.texture = vignetteTexture;
            vignetteImage.raycastTarget = false;
            SetVignetteAlpha(0f);
        }

        private void SetVignetteAlpha(float alpha)
        {
            if (vignetteImage != null)
            {
                vignetteImage.color = new Color(1f, 1f, 1f, alpha);
            }
        }

        private static Texture2D CreateVignetteTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float edge = Mathf.SmoothStep(0.45f, 1.35f, dist);
                    pixels[y * size + x] = new Color(0.95f, 0.08f, 0.08f, edge);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }
    }
}
