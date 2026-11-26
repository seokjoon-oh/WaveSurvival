using UnityEngine;
using UnityEngine.UI;

// Vector UI glyphs: arrows and touch circles don't depend on font glyph coverage.
[RequireComponent(typeof(CanvasRenderer))]
public class ControlsGuideGlyph : MaskableGraphic
{
    public enum Shape { Arrow, Disc, Ring }
    private Shape shape;
    public void Configure(Shape value) { shape = value; raycastTarget = false; SetVerticesDirty(); }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear(); Rect rect = rectTransform.rect;
        if (shape == Shape.Arrow)
        {
            Vector2[] p = { new Vector2(-.16f,-.43f), new Vector2(.16f,-.43f),
                new Vector2(.16f,.02f), new Vector2(.43f,.02f), new Vector2(0,.43f),
                new Vector2(-.43f,.02f), new Vector2(-.16f,.02f) };
            foreach (var point in p) Add(vh, rect.center + Vector2.Scale(point, rect.size));
            vh.AddTriangle(0,1,2); vh.AddTriangle(0,2,6); vh.AddTriangle(5,3,4);
            return;
        }
        const int segments = 40;
        float radius = Mathf.Min(rect.width, rect.height) * .5f;
        if (shape == Shape.Disc)
        {
            Add(vh, rect.center);
            for (int i = 0; i < segments; i++) Add(vh, rect.center + Point(i, segments) * radius);
            for (int i = 0; i < segments; i++) vh.AddTriangle(0, 1 + i, 1 + (i + 1) % segments);
        }
        else
        {
            for (int i = 0; i < segments; i++)
            {
                Vector2 direction = Point(i, segments);
                Add(vh, rect.center + direction * radius); Add(vh, rect.center + direction * radius * .86f);
            }
            for (int i = 0; i < segments; i++)
            {
                int a = i * 2, b = ((i + 1) % segments) * 2;
                vh.AddTriangle(a,b,a+1); vh.AddTriangle(a+1,b,b+1);
            }
        }
    }
    private static Vector2 Point(int i, int count)
    {
        float angle = i * Mathf.PI * 2f / count;
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }
    private void Add(VertexHelper vh, Vector2 point)
    {
        var vertex = UIVertex.simpleVert; vertex.position = point; vertex.color = color; vertex.uv0 = Vector2.zero; vh.AddVert(vertex);
    }
}
