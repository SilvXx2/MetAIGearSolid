using UnityEngine;

// Dibuja anillos expansivos rojos sobre el piso mientras una cámara de vigilancia emite alarma táctica.
[DisallowMultipleComponent]
public class RadioAlertWaveEffect : MonoBehaviour
{
    [SerializeField] private Material waveMaterial;
    [SerializeField, Range(16, 64)] private int segments = 40;
    [SerializeField] private float groundOffset = 0.09f;
    [SerializeField] private float minRadius = 0.6f;
    [SerializeField] private float defaultMaxRadius = 11f;
    [SerializeField] private float ringThickness = 0.45f;
    [SerializeField] private float pulseFrequency = 0.9f;

    private const int RingCount = 2;

    private Collider bodyCollider;
    private GameObject waveObject;
    private Mesh mesh;
    private Vector3[] vertices;
    private Color[] colors;
    private int[] triangles;

    private bool isActive;
    private float maxRadius;
    private float phaseTimer;

    private void Awake()
    {
        bodyCollider = GetComponent<Collider>();
        maxRadius = defaultMaxRadius;
    }

    public void SetWaveActive(bool active, float radius = -1f)
    {
        if (radius > 0f)
        {
            maxRadius = radius;
        }

        if (isActive == active) return;
        isActive = active;

        if (isActive)
        {
            EnsureMeshObject();
            phaseTimer = 0f;
            waveObject.SetActive(true);
            RebuildRings();
        }
        else if (waveObject != null)
        {
            waveObject.SetActive(false);
        }
    }

    private void LateUpdate()
    {
        if (!isActive || mesh == null) return;

        phaseTimer += Time.deltaTime * pulseFrequency;
        RebuildRings();
    }

    private void EnsureMeshObject()
    {
        if (waveObject != null) return;

        if (waveMaterial == null)
        {
            waveMaterial = FeedbackMaterials.CreateTransparentVertexColor("RadioAlertWave_Runtime");
        }

        waveObject = new GameObject($"{name}_AlertWave");
        mesh = new Mesh { name = "RadioAlertWave" };
        mesh.MarkDynamic();
        waveObject.AddComponent<MeshFilter>().sharedMesh = mesh;

        var renderer = waveObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = waveMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        int vertsPerRing = (segments + 1) * 2;
        int trisPerRing = segments * 6;
        vertices = new Vector3[vertsPerRing * RingCount];
        colors = new Color[vertsPerRing * RingCount];
        triangles = new int[trisPerRing * RingCount];

        for (int r = 0; r < RingCount; r++)
        {
            int vBase = r * vertsPerRing;
            int tBase = r * trisPerRing;
            for (int i = 0; i < segments; i++)
            {
                int i0 = vBase + i * 2;
                int i1 = i0 + 1;
                int i2 = i0 + 2;
                int i3 = i0 + 3;

                int t = tBase + i * 6;
                triangles[t] = i0;
                triangles[t + 1] = i2;
                triangles[t + 2] = i1;
                triangles[t + 3] = i2;
                triangles[t + 4] = i3;
                triangles[t + 5] = i1;
            }
        }
    }

    private void RebuildRings()
    {
        float groundY = bodyCollider != null ? bodyCollider.bounds.min.y : transform.position.y;
        Vector3 center = new Vector3(transform.position.x, groundY + groundOffset, transform.position.z);

        int vertsPerRing = (segments + 1) * 2;
        Color baseColor = NpcAlertPalette.Hostile;

        for (int r = 0; r < RingCount; r++)
        {
            float t = Mathf.Repeat(phaseTimer + (float)r / RingCount, 1f);
            float outerR = Mathf.Lerp(minRadius, maxRadius, t);
            float innerR = Mathf.Max(0.1f, outerR - ringThickness);
            float alpha = (1f - t) * 0.72f;

            Color innerColor = baseColor;
            innerColor.a = alpha * 0.15f;
            Color outerColor = baseColor;
            outerColor.a = alpha;

            int vBase = r * vertsPerRing;
            for (int i = 0; i <= segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

                int vIdx = vBase + i * 2;
                vertices[vIdx] = center + dir * innerR;
                vertices[vIdx + 1] = center + dir * outerR;
                colors[vIdx] = innerColor;
                colors[vIdx + 1] = outerColor;
            }
        }

        mesh.Clear();
        mesh.vertices = vertices;
        mesh.colors = colors;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
    }

    private void OnDisable()
    {
        if (waveObject != null) waveObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (waveObject != null) Destroy(waveObject);
        if (mesh != null) Destroy(mesh);
    }
}
