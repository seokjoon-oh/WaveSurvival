using System.Collections.Generic;
using UnityEngine;

// The pattern owns warning progress. Rendering and damage share the same locked geometry.
public class CombatTelegraph : MonoBehaviour
{
    private static Material sharedInk;
    private LineRenderer line;
    private Mesh mesh;
    private MeshFilter meshFilter;
    private float remaining;
    private bool managedWarning, capsule;
    private Vector3 center, end;
    private Vector2 direction;
    private float radius, angle;
    private Color tint;
    private readonly List<Vector3> vertices = new List<Vector3>(52);
    private readonly List<int> triangles = new List<int>(150);
    private readonly List<Color> colors = new List<Color>(52);
    private readonly List<Vector2> uvs = new List<Vector2>(52);
    private void Awake()
    {
        if (sharedInk == null)
        {
            var shader = Shader.Find("Sprites/Default");
            if (shader != null) sharedInk = new Material(shader);
        }
        line = gameObject.AddComponent<LineRenderer>();
        if (sharedInk != null) line.sharedMaterial = sharedInk;
        line.useWorldSpace = true; line.sortingOrder = 25;
        line.startWidth = line.endWidth = .06f;
    }
    public static CombatTelegraph Sector(Vector3 center, Vector2 direction, float radius, float angle, Color color, float duration)
    {
        var effect = new GameObject("Combat Area").AddComponent<CombatTelegraph>();
        effect.remaining = duration; effect.tint = color;
        effect.line.startColor = effect.line.endColor = color;
        effect.DrawSector(center, direction, radius, angle);
        return effect;
    }
    public static CombatTelegraph WarningSector(Vector3 center, Vector2 direction, float radius, float angle, Color color)
    {
        var effect = Sector(center,direction,radius,angle,color,0f);
        effect.managedWarning = true; effect.PrepareFill(); effect.SetProgress(0f); return effect;
    }
    public static CombatTelegraph WarningCapsule(Vector3 from, Vector3 to, float radius, Color color)
    {
        var effect = new GameObject("Combat Path Warning").AddComponent<CombatTelegraph>();
        effect.managedWarning = true; effect.capsule = true;
        effect.center = from; effect.end = to; effect.radius = Mathf.Max(.01f,radius); effect.tint = color;
        var boundary = effect.CapsuleBoundary(from,to,effect.radius);
        effect.line.loop = true; effect.line.positionCount = boundary.Count;
        effect.line.SetPositions(boundary.ToArray());
        effect.PrepareFill(); effect.SetProgress(0f); return effect;
    }
    public void DrawSector(Vector3 center, Vector2 direction, float radius, float angle)
    {
        this.center = center; this.direction = direction.sqrMagnitude > .00001f ? direction.normalized : Vector2.right;
        this.radius = Mathf.Max(0f,radius); this.angle = Mathf.Clamp(angle,0f,360f); capsule = false;
        var points = SectorBoundary(this.radius);
        bool circle = this.angle >= 359.9f;
        line.loop = true; line.positionCount = points.Count + (circle ? 0 : 1);
        if (!circle) line.SetPosition(0,center);
        for (int i = 0; i < points.Count; i++) line.SetPosition(i + (circle ? 0 : 1),points[i]);
    }
    private void PrepareFill()
    {
        if (meshFilter != null) return;
        var fill = new GameObject("Charging Area"); fill.transform.SetParent(transform,false);
        meshFilter = fill.AddComponent<MeshFilter>();
        mesh = new Mesh(); mesh.name = "Combat Warning Fill"; mesh.MarkDynamic(); meshFilter.sharedMesh = mesh;
        var renderer = fill.AddComponent<MeshRenderer>();
        if (sharedInk != null) renderer.sharedMaterial = sharedInk;
        renderer.sortingOrder = 24;
    }
    public void SetProgress(float progress)
    {
        if (!managedWarning || mesh == null) return;
        progress = Mathf.Clamp01(progress);
        Color color = Color.Lerp(tint,new Color(1f,.22f,.12f,tint.a),progress);
        line.startColor = line.endColor = color;
        color.a = Mathf.Lerp(.10f,.30f,progress);
        if (capsule)
        {
            Vector3 tip = Vector3.Lerp(center,end,progress);
            Fill((center + tip) * .5f,CapsuleBoundary(center,tip,radius),color,true);
        }
        else Fill(center,SectorBoundary(radius * progress),color,angle >= 359.9f);
    }
    public void Impact(float seconds = .18f)
    {
        SetProgress(1f); managedWarning = false; remaining = seconds;
        line.startColor = line.endColor = new Color(1f,.18f,.08f);
    }
    private List<Vector3> SectorBoundary(float r)
    {
        const int segments = 48;
        float facing = Mathf.Atan2(direction.y,direction.x) * Mathf.Rad2Deg;
        bool circle = angle >= 359.9f;
        var points = new List<Vector3>(segments + 1);
        for (int i = 0; i < (circle ? segments : segments + 1); i++)
        {
            float radians = (facing - angle * .5f + angle * i / segments) * Mathf.Deg2Rad;
            points.Add(center + new Vector3(Mathf.Cos(radians),Mathf.Sin(radians),0f) * r);
        }
        return points;
    }
    private List<Vector3> CapsuleBoundary(Vector3 from, Vector3 to, float r)
    {
        const int halfSegments = 24;
        Vector2 delta = to - from;
        float facing = Mathf.Atan2(delta.y,delta.x);
        var points = new List<Vector3>(50);
        for (int cap = 0; cap < 2; cap++)
            for (int i = 0; i <= halfSegments; i++)
            {
                float a = facing - Mathf.PI * .5f + cap * Mathf.PI + Mathf.PI * i / halfSegments;
                points.Add((cap == 0 ? to : from) + new Vector3(Mathf.Cos(a),Mathf.Sin(a),0f) * r);
            }
        return points;
    }
    private void Fill(Vector3 pivot, List<Vector3> boundary, Color color, bool close)
    {
        vertices.Clear(); triangles.Clear(); colors.Clear(); uvs.Clear();
        vertices.Add(transform.InverseTransformPoint(pivot)); colors.Add(color); uvs.Add(Vector2.zero);
        foreach (var point in boundary)
        { vertices.Add(transform.InverseTransformPoint(point)); colors.Add(color); uvs.Add(Vector2.zero); }
        int segments = close ? boundary.Count : boundary.Count - 1;
        for (int i = 0; i < segments; i++)
        { triangles.Add(0); triangles.Add(i+1); triangles.Add(1 + (i+1) % boundary.Count); }
        mesh.Clear(); mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetUVs(0,uvs); mesh.SetTriangles(triangles,0);
        mesh.RecalculateBounds();
    }
    public static bool ContainsSector(Vector2 point, Vector2 origin, Vector2 facing, float radius, float degrees)
    {
        Vector2 offset = point - origin;
        if (offset.sqrMagnitude > radius * radius) return false;
        if (offset.sqrMagnitude < .000001f || degrees >= 359.9f) return true;
        if (facing.sqrMagnitude < .000001f) facing = Vector2.right;
        return Mathf.Abs(Vector2.SignedAngle(facing,offset)) <= degrees * .5f;
    }
    public static bool ContainsCapsule(Vector2 point, Vector2 from, Vector2 to, float radius)
    {
        Vector2 delta = to - from;
        float t = Mathf.Clamp01(Vector2.Dot(point-from,delta) / Mathf.Max(.000001f,delta.sqrMagnitude));
        return (point - (from + delta*t)).sqrMagnitude <= radius * radius;
    }
    private void Update()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.IsGameOver) { Destroy(gameObject); return; }
        if (gm != null && gm.IsGameplayBlocked) return;
        if (managedWarning) return;
        remaining -= Time.deltaTime;
        if (remaining <= 0f) Destroy(gameObject);
    }
    private void OnDestroy() { if (mesh != null) Destroy(mesh); }
}
