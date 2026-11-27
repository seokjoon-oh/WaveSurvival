using System.Collections.Generic;
using UnityEngine;

// Non-colliding floor cues use the same bounds as player/camera clamping.
[DisallowMultipleComponent]
[RequireComponent(typeof(WorldBounds2D))]
public class ArenaFloorVisual : MonoBehaviour
{
    [SerializeField, Min(1f)] private float gridSpacing = 4f;
    [SerializeField] private int sortingOrder = -10;
    private WorldBounds2D bounds;
    private GameObject root;
    private Mesh mesh;
    private Material material;
    private Vector2 lastCenter, lastSize;
    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<Color> colors = new List<Color>();
    private readonly List<int> triangles = new List<int>();
    private void Start()
    {
        bounds = GetComponent<WorldBounds2D>();
        var shader = Shader.Find("Sprites/Default");
        if (shader == null) { Debug.LogWarning("ArenaFloorVisual: Sprites/Default shader missing.", this); enabled = false; return; }
        material = new Material(shader);
        root = new GameObject("Arena Floor Cues", typeof(MeshFilter), typeof(MeshRenderer));
        // Vertices are world coordinates. Keep this object at world identity.
        var renderer = root.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material; renderer.sortingOrder = sortingOrder;
        mesh = new Mesh { name = "Arena floor grid and boundary" };
        root.GetComponent<MeshFilter>().sharedMesh = mesh;
        Rebuild();
    }
    private void LateUpdate()
    {
        if (bounds != null && root != null && (bounds.Center != lastCenter || bounds.Size != lastSize)) Rebuild();
    }
    private void Rebuild()
    {
        vertices.Clear(); colors.Clear(); triangles.Clear();
        lastCenter = bounds.Center; lastSize = bounds.Size;
        Vector2 min = bounds.Min, max = bounds.Max;
        float step = Mathf.Max(1f, gridSpacing, Mathf.Max(lastSize.x, lastSize.y) / 80f);
        Color grid = new Color(.25f, .38f, .43f, .24f);
        Color border = new Color(.42f, .60f, .62f, .7f);
        for (float x = min.x + step; x < max.x; x += step) Line(new Vector2(x,min.y), new Vector2(x,max.y), .035f, grid);
        for (float y = min.y + step; y < max.y; y += step) Line(new Vector2(min.x,y), new Vector2(max.x,y), .035f, grid);
        // Boundary strip is just inside the true movement limit, with visible posts.
        float inset = Mathf.Min(.2f, Mathf.Min(lastSize.x, lastSize.y) * .1f);
        Vector2 low = min + Vector2.one * inset, high = max - Vector2.one * inset;
        Line(low, new Vector2(high.x,low.y), .14f, border);
        Line(new Vector2(high.x,low.y), high, .14f, border);
        Line(high, new Vector2(low.x,high.y), .14f, border);
        Line(new Vector2(low.x,high.y), low, .14f, border);
        for (float x = low.x; x <= high.x; x += step)
        { Post(new Vector2(x,low.y), border); Post(new Vector2(x,high.y), border); }
        for (float y = low.y; y <= high.y; y += step)
        { Post(new Vector2(low.x,y), border); Post(new Vector2(high.x,y), border); }
        float emblemSize = Mathf.Min(1.6f, Mathf.Min(lastSize.x, lastSize.y) * .12f);
        Color emblem = new Color(.30f,.58f,.61f,.4f);
        Vector2 c = lastCenter;
        Vector2[] points = { c+Vector2.up*emblemSize, c+Vector2.right*emblemSize, c+Vector2.down*emblemSize, c+Vector2.left*emblemSize };
        for (int i = 0; i < 4; i++) Line(points[i], points[(i+1)%4], .09f, emblem);
        Line(c + Vector2.left*emblemSize*.45f, c+Vector2.right*emblemSize*.45f, .06f, emblem);
        Line(c + Vector2.down*emblemSize*.45f, c+Vector2.up*emblemSize*.45f, .06f, emblem);
        // Distinct cracks at four locations give camera movement a stable reference.
        for (int i = 0; i < 4; i++)
        {
            Vector2 p = c + new Vector2((i%2 == 0 ? -.26f : .26f)*lastSize.x, (i<2 ? -.26f : .26f)*lastSize.y);
            float scale = Mathf.Min(1f, Mathf.Min(lastSize.x,lastSize.y)*.1f);
            Color crack = new Color(.18f,.29f,.32f,.6f);
            Line(p+new Vector2(-.7f,-.3f)*scale, p+new Vector2(.05f,.25f)*scale, .08f, crack);
            Line(p+new Vector2(.05f,.25f)*scale, p+new Vector2(.65f,.10f)*scale, .08f, crack);
            Line(p+new Vector2(.05f,.25f)*scale, p+new Vector2(.15f,.7f)*scale, .06f, crack);
        }
        mesh.Clear(); mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(triangles,0);
        mesh.SetUVs(0, new List<Vector2>(new Vector2[vertices.Count])); mesh.RecalculateBounds();
    }
    private void Post(Vector2 p, Color color) { Line(p-Vector2.up*.15f, p+Vector2.up*.15f, .30f, color); }
    private void Line(Vector2 a, Vector2 b, float width, Color color)
    {
        Vector2 d = b-a; if (d.sqrMagnitude < .00001f) return;
        Vector2 n = new Vector2(-d.y,d.x).normalized * width * .5f;
        int start = vertices.Count;
        vertices.Add(a-n); vertices.Add(a+n); vertices.Add(b+n); vertices.Add(b-n);
        for (int i=0;i<4;i++) colors.Add(color);
        triangles.Add(start); triangles.Add(start+1); triangles.Add(start+2);
        triangles.Add(start); triangles.Add(start+2); triangles.Add(start+3);
    }
    private void OnEnable() { if (root != null) root.SetActive(true); }
    private void OnDisable() { if (root != null) root.SetActive(false); }
    private void OnDestroy()
    {
        if (root != null) Destroy(root);
        if (mesh != null) Destroy(mesh);
        if (material != null) Destroy(material);
    }
}
