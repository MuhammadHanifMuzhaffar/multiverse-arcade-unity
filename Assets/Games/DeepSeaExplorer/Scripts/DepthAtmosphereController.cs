using UnityEngine;

namespace Multiverse.Games.DeepSeaExplorer
{
    // [ISI] Mengatur atmosfer bawah laut (warna kamera, kabut fog, ambient, dan cahaya directional) secara halus sesuai kedalaman kapal selam.
    // [INPUT -> OUTPUT] Kedalaman posisi Y submarineTransform -> menginterpolasi Camera.backgroundColor, RenderSettings.fog, ambientIntensity, dan directionalLight.intensity.
    // [BISA DIUBAH] midZoneDepth, abyssZoneDepth, transitionSpeed, warna zona, fogDensity, dan intensitas cahaya di Inspector.
    public class DepthAtmosphereController : MonoBehaviour
    {
        [Header("Referensi")]
        [SerializeField] private Transform submarineTransform;
        [SerializeField] private Camera targetCamera;
        [SerializeField] private Light directionalLight;

        [Header("Batas Kedalaman (Meter)")]
        [SerializeField] private float midZoneDepth = 100f;
        [SerializeField] private float abyssZoneDepth = 250f;
        [SerializeField] private float transitionSpeed = 3f;

        [Header("Warna Zona (Dangkal -> Tengah -> Abisal)")]
        [SerializeField] private Color shallowColor = new Color(0.06f, 0.36f, 0.56f, 1f);
        [SerializeField] private Color midColor = new Color(0.02f, 0.13f, 0.25f, 1f);
        [SerializeField] private Color abyssColor = new Color(0.005f, 0.015f, 0.03f, 1f);

        [Header("Kabut (Fog Density)")]
        [SerializeField] private float shallowFogDensity = 0.01f;
        [SerializeField] private float midFogDensity = 0.04f;
        [SerializeField] private float abyssFogDensity = 0.08f;

        [Header("Intensitas Cahaya")]
        [SerializeField] private float shallowLightIntensity = 1.1f;
        [SerializeField] private float midLightIntensity = 0.45f;
        [SerializeField] private float abyssLightIntensity = 0.05f;
        [SerializeField] private float shallowAmbientIntensity = 1f;
        [SerializeField] private float midAmbientIntensity = 0.35f;
        [SerializeField] private float abyssAmbientIntensity = 0.05f;

        private float startY;

        // [ISI] Mengaktifkan fog eksponensial pada Start() dan mencari kamera/kapal selam jika referensi Inspector kosong.
        // [INPUT -> OUTPUT] Camera.main & SubmarineController -> menginisialisasi RenderSettings.fog dan menerapkan warna awal zona dangkal.
        // [BISA DIUBAH] targetCamera dan directionalLight di Inspector.
        private void Awake()
        {
            if (targetCamera == null) targetCamera = Camera.main;

            if (submarineTransform == null)
            {
                SubmarineController sub = FindObjectOfType<SubmarineController>();
                if (sub != null) submarineTransform = sub.transform;
            }
        }

        private void Start()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;

            startY = submarineTransform != null ? submarineTransform.position.y : 0f;
            ApplyAtmosphere(1f);
        }

        private void Update()
        {
            if (submarineTransform == null) return;

            float blend = 1f - Mathf.Exp(-transitionSpeed * Time.deltaTime);
            ApplyAtmosphere(blend);
        }

        // [ISI] Menghitung transisi antar 3 zona kedalaman (dangkal -> tengah -> abisal) lalu me-lerp warna background, kabut, dan cahaya.
        // [INPUT -> OUTPUT] Kedalaman meter (startY - submarineTransform.position.y) -> memperbarui backgroundColor, fogColor, fogDensity, ambientIntensity, dan intensity.
        // [BISA DIUBAH] shallow/mid/abyss FogDensity (0.01 -> 0.08) dan AmbientIntensity (1 -> 0.05) untuk mengatur gelapnya laut dalam.
        private void ApplyAtmosphere(float blend)
        {
            float depth = submarineTransform != null
                ? Mathf.Max(0f, startY - submarineTransform.position.y)
                : 0f;

            Color targetColor = EvaluateColor(shallowColor, midColor, abyssColor, depth);
            float targetFog = EvaluateFloat(shallowFogDensity, midFogDensity, abyssFogDensity, depth);
            float targetLight = EvaluateFloat(shallowLightIntensity, midLightIntensity, abyssLightIntensity, depth);
            float targetAmbient = EvaluateFloat(shallowAmbientIntensity, midAmbientIntensity, abyssAmbientIntensity, depth);

            if (targetCamera != null)
            {
                targetCamera.backgroundColor = Color.Lerp(targetCamera.backgroundColor, targetColor, blend);
            }

            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, targetColor, blend);
            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, targetFog, blend);
            RenderSettings.ambientIntensity = Mathf.Lerp(RenderSettings.ambientIntensity, targetAmbient, blend);

            if (directionalLight != null)
            {
                directionalLight.intensity = Mathf.Lerp(directionalLight.intensity, targetLight, blend);
            }
        }

        private Color EvaluateColor(Color shallow, Color mid, Color abyss, float depth)
        {
            return IsInShallowZone(depth, out float t)
                ? Color.Lerp(shallow, mid, t)
                : Color.Lerp(mid, abyss, t);
        }

        private float EvaluateFloat(float shallow, float mid, float abyss, float depth)
        {
            return IsInShallowZone(depth, out float t)
                ? Mathf.Lerp(shallow, mid, t)
                : Mathf.Lerp(mid, abyss, t);
        }

        private bool IsInShallowZone(float depth, out float t)
        {
            if (depth <= midZoneDepth)
            {
                t = midZoneDepth > 0f ? Mathf.Clamp01(depth / midZoneDepth) : 1f;
                return true;
            }

            float range = abyssZoneDepth - midZoneDepth;
            t = range > 0f ? Mathf.Clamp01((depth - midZoneDepth) / range) : 1f;
            return false;
        }
    }
}
