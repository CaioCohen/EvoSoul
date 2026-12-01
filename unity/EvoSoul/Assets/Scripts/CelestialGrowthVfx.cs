using UnityEngine;

/// <summary>Brief lightweight rising spiral for celestial fruit growth.</summary>
public sealed class CelestialGrowthVfx : MonoBehaviour
{
    private const int Count = 12;
    private readonly Transform[] sparks = new Transform[Count];
    private readonly LineRenderer[] ribbons = new LineRenderer[2];
    private Material material;
    private float elapsed;

    public static void Play(Vector3 position)
    {
        var root = new GameObject("CelestialGrowthVFX");
        root.transform.position = position;
        root.AddComponent<CelestialGrowthVfx>();
    }

    private void Awake()
    {
        var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
        material = new Material(shader) { color = new Color(1f, .82f, .34f, 1f) };
        for (int strand = 0; strand < ribbons.Length; strand++)
        {
            var line = new GameObject("RisingSpiral").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.useWorldSpace = false;
            line.positionCount = 33;
            line.startWidth = .065f;
            line.endWidth = .025f;
            line.sharedMaterial = material;
            ribbons[strand] = line;
        }
        for (int i = 0; i < Count; i++)
        {
            var spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spark.name = "GrowthSpark";
            spark.transform.SetParent(transform, false);
            Destroy(spark.GetComponent<Collider>());
            spark.GetComponent<Renderer>().sharedMaterial = material;
            sparks[i] = spark.transform;
        }
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed);
        float size = .14f * Mathf.Sin(Mathf.PI * t);
        // Reveal two ascending helical trails, rather than moving a horizontal ring.
        float height = 1.7f * Mathf.SmoothStep(0f, 1f, t);
        for (int strand = 0; strand < ribbons.Length; strand++)
        {
            for (int j = 0; j < ribbons[strand].positionCount; j++)
            {
                float u = j / 32f;
                float angle = u * Mathf.PI * 4.5f + strand * Mathf.PI + t * 2f;
                float radius = .72f - .16f * u;
                ribbons[strand].SetPosition(j, new Vector3(Mathf.Cos(angle) * radius, .08f + height * u, Mathf.Sin(angle) * radius));
            }
            ribbons[strand].widthMultiplier = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((t - .75f) * 4f));
        }
        for (int i = 0; i < Count; i++)
        {
            float u = Mathf.Repeat(t * 1.4f + i / (float)Count, 1f) * t;
            float angle = u * Mathf.PI * 4.5f + t * 2f;
            float radius = .72f - .16f * u;
            sparks[i].localPosition = new Vector3(Mathf.Cos(angle) * radius, .08f + height * u, Mathf.Sin(angle) * radius);
            sparks[i].localScale = Vector3.one * size;
        }
        if (elapsed >= 1f) Destroy(gameObject);
    }

    private void OnDestroy() { if (material != null) Destroy(material); }
}
