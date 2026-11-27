using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class ArenaFloorVisual : MonoBehaviour
{
    public static ArenaFloorVisual Active { get; private set; }
    public int Region { get; private set; }
    public string RegionName => Region == 0 ? "이끼 낀 성채" : "잿불 지하성";
    private GameObject scenery;
    [SerializeField] private int sortingOrder=-5;
    private WorldBounds2D bounds;
    public readonly List<Rect> Obstacles = new List<Rect>();
    private void Awake() { Active = this; bounds = GetComponent<WorldBounds2D>(); }
    private void Start() { if (scenery == null) Build(0); }
    public void Build(int region)
    {
        Region = Mathf.Clamp(region,0,1); Obstacles.Clear();
        if (scenery != null) { scenery.SetActive(false); Destroy(scenery); }
        if (bounds == null) bounds = WorldBounds2D.Active;
        if (bounds == null) return;
        scenery = new GameObject("Expedition Region " + (Region+1));
        var floor = Add("Courtyard Floor",bounds.Center,bounds.Size,
            ExpeditionArt.Cell("TerrainAtlas",2,2,Region,0,6f),sortingOrder,false);
        floor.color = Region == 0 ? new Color(.68f,.72f,.72f) : new Color(.77f,.70f,.68f);
        Vector2 min = bounds.Min, max = bounds.Max;
        var wall = ExpeditionArt.Cell("TerrainAtlas",2,2,Region,1,2f);
        Add("North Wall",new Vector2(bounds.Center.x,max.y+.6f),new Vector2(bounds.Size.x+2,1.2f),wall,-5,false);
        Add("South Wall",new Vector2(bounds.Center.x,min.y-.6f),new Vector2(bounds.Size.x+2,1.2f),wall,-5,false);
        Add("West Wall",new Vector2(min.x-.6f,bounds.Center.y),new Vector2(1.2f,bounds.Size.y),wall,-5,false);
        Add("East Wall",new Vector2(max.x+.6f,bounds.Center.y),new Vector2(1.2f,bounds.Size.y),wall,-5,false);
        // Open central lane and broad perimeter routes; no sealed rooms or spawn pockets.
        Vector2[] offsets = Region == 0 ? new[] {new Vector2(-.22f,.18f),new Vector2(.22f,-.18f),new Vector2(-.27f,-.25f),new Vector2(.27f,.25f)} :
            new[] {new Vector2(-.23f,0),new Vector2(.23f,0),new Vector2(-.13f,.27f),new Vector2(.13f,-.27f),new Vector2(.30f,.30f),new Vector2(-.30f,-.30f)};
        for(int i=0;i<offsets.Length;i++)
        {
            Vector2 pos = bounds.Center + Vector2.Scale(bounds.Size,offsets[i]);
            Vector2 size = i%2 == 0 ? new Vector2(3.4f,1.7f) : new Vector2(1.8f,3.2f);
            size = Vector2.Min(size,bounds.Size*.08f);
            Rect rect = new Rect(pos-size*.5f,size); Obstacles.Add(rect);
            Add("Ruined Barricade "+i,pos,size,wall,4,true);
        }
    }
    private SpriteRenderer Add(string label, Vector2 position, Vector2 size, Sprite sprite, int order, bool solid)
    {
        var obj = new GameObject(label); obj.transform.SetParent(scenery.transform,false); obj.transform.position=position;
        var sr=obj.AddComponent<SpriteRenderer>(); sr.sprite=sprite; sr.sortingOrder=order;
        sr.drawMode=SpriteDrawMode.Tiled; sr.size=size;
        if(solid) {var box=obj.AddComponent<BoxCollider2D>(); box.size=size;}
        return sr;
    }
    private void OnDestroy() {if(Active==this)Active=null;if(scenery!=null)Destroy(scenery);}
}
