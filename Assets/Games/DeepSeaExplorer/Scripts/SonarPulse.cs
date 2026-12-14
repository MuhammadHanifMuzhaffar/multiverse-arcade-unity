using UnityEngine;

namespace Multiverse.Games.DeepSeaExplorer
{
    [RequireComponent(typeof(LineRenderer))]
    public class SonarPulse : MonoBehaviour
    {
        [SerializeField] private float maxRadius = 25f;
        [SerializeField] private float duration = 0.8f;
        [SerializeField] private int segments = 48;
        [SerializeField] private float lineWidth = 0.15f;
        [SerializeField] private Color pulseColor = new Color(0.2f, 0.95f, 1f, 0.9f);
        [SerializeField] private bool destroyOnComplete = true;

        private static Material defaultLineMaterial;

        private LineRenderer lineRenderer;
        private float elapsed;
        private bool isPlaying;

        public static SonarPulse Spawn(Vector3 position, float radius)
        {
            GameObject go = new GameObject("SonarPulse");
            go.transform.position = position;
            SonarPulse pulse = go.AddComponent<SonarPulse>();
            pulse.Play(radius);
            return pulse;
        }

        private void Awake()
        {
            lineRenderer = GetComponent<LineRenderer>();
            lineRenderer.useWorldSpace = false;
            lineRenderer.loop = true;
            lineRenderer.positionCount = segments;
            lineRenderer.startWidth = lineWidth;
            lineRenderer.endWidth = lineWidth;

            if (lineRenderer.sharedMaterial == null)
            {
                if (defaultLineMaterial == null)
                {
                    Shader shader = Shader.Find("Sprites/Default");
                    if (shader != null) defaultLineMaterial = new Material(shader);
                }
                lineRenderer.sharedMaterial = defaultLineMaterial;
            }
        }

        private void Update()
        {
            if (!isPlaying) return;

            elapsed += Time.deltaTime;
            float t = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
            float currentRadius = Mathf.Lerp(0.5f, maxRadius, t);

            UpdateCircle(currentRadius);

            Color c = pulseColor;
            c.a = pulseColor.a * (1f - t);
            lineRenderer.startColor = c;
            lineRenderer.endColor = c;

            if (t >= 1f)
            {
                isPlaying = false;
                if (destroyOnComplete)
                {
                    Destroy(gameObject);
                }
                else
                {
                    gameObject.SetActive(false);
                }
            }
        }

        public void Play(float targetRadius)
        {
            maxRadius = targetRadius;
            elapsed = 0f;
            isPlaying = true;
            gameObject.SetActive(true);
            UpdateCircle(0.5f);
        }

        private void UpdateCircle(float radius)
        {
            if (lineRenderer == null || segments < 3) return;

            float step = Mathf.PI * 2f / segments;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * step;
                lineRenderer.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
            }
        }
    }
}
