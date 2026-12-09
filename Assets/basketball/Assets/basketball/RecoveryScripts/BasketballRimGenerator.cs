using UnityEngine;

public class BasketballRimGenerator : MonoBehaviour
{
    public float radius = 0.45f;
    public float tubeRadius = 0.025f;
    public int segments = 48;
    public Material rimMaterial;
    private Mesh mesh;
    private Material generatedMaterial;
    void Awake() { Generate(); }
    void Generate()
    {
        int n = Mathf.Clamp(segments, 12, 128), sides = 12;
        radius = Mathf.Max(0.05f, radius);
        tubeRadius = Mathf.Clamp(tubeRadius, 0.005f, radius * 0.5f);
        var root = new GameObject("GeneratedRim");
        root.transform.SetParent(transform, false);
        root.layer = gameObject.layer;
        var v = new Vector3[(n + 1) * (sides + 1)];
        var normals = new Vector3[v.Length];
        var uv = new Vector2[v.Length];
        var tris = new int[n * sides * 6];
        for (int i = 0; i <= n; i++)
        {
            float a = i * Mathf.PI * 2 / n;
            Vector3 radial = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            for (int j = 0; j <= sides; j++)
            {
                float b = j * Mathf.PI * 2 / sides;
                int k = i * (sides + 1) + j;
                normals[k] = radial * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                v[k] = radial * radius + normals[k] * tubeRadius;
                uv[k] = new Vector2(i / (float)n, j / (float)sides);
            }
        }
        int t = 0;
        for (int i = 0; i < n; i++)
        for (int j = 0; j < sides; j++)
        {
            int a = i * (sides + 1) + j, b = a + 1, c = a + sides + 1, d = c + 1;
            tris[t++] = a; tris[t++] = b; tris[t++] = c;
            tris[t++] = b; tris[t++] = d; tris[t++] = c;
        }
        mesh = new Mesh { name = "Basketball rim" };
        mesh.vertices = v; mesh.normals = normals; mesh.uv = uv; mesh.triangles = tris; mesh.RecalculateBounds();
        root.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = root.AddComponent<MeshRenderer>();
        if (!rimMaterial)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            if (shader)
            {
                generatedMaterial = new Material(shader);
                generatedMaterial.color = new Color(0.95f, 0.25f, 0.04f);
            }
        }
        renderer.sharedMaterial = rimMaterial ? rimMaterial : generatedMaterial;
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n;
            Vector3 p = radius * new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            Vector3 q = radius * new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
            var piece = new GameObject("RimCollider");
            piece.transform.SetParent(root.transform, false);
            piece.layer = root.layer;
            piece.transform.localPosition = (p + q) * 0.5f;
            piece.transform.localRotation = Quaternion.FromToRotation(Vector3.up, q - p);
            var collider = piece.AddComponent<CapsuleCollider>();
            collider.radius = tubeRadius;
            collider.height = Vector3.Distance(p, q) + 2 * tubeRadius;
        }
    }
    void OnDestroy() { if (mesh) Destroy(mesh); if (generatedMaterial) Destroy(generatedMaterial); }
}
