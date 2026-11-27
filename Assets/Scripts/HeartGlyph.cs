using UnityEngine;
using UnityEngine.UI;

// Code-native UI glyph: independent of TMP font coverage.
public class HeartGlyph : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();Rect rect=rectTransform.rect;
        Vector2 center=rect.center;vh.AddVert(center,color,Vector2.zero);
        const int count=48;
        for(int i=0;i<=count;i++)
        {
            float t=i*Mathf.PI*2/count;
            float x=16*Mathf.Pow(Mathf.Sin(t),3);
            float y=13*Mathf.Cos(t)-5*Mathf.Cos(2*t)-2*Mathf.Cos(3*t)-Mathf.Cos(4*t);
            Vector2 point=center+new Vector2(x/34f*rect.width,(y+2)/34f*rect.height);
            vh.AddVert(point,color,Vector2.zero);
            if(i>0)vh.AddTriangle(0,i,i+1);
        }
    }
}
