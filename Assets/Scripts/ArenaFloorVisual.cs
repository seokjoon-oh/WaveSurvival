using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class ArenaFloorVisual : MonoBehaviour
{
    public static ArenaFloorVisual Active { get; private set; }
    public int Region { get; private set; }
    public string RegionName => Region == 0 ? "이끼 낀 성채" : Region == 1 ? "잿불 지하성" : "공허의 균열";
    public float WallThickness => bounds!=null ? Mathf.Min(1.4f,Mathf.Min(bounds.Size.x,bounds.Size.y)*.05f) : 1.4f;
    public Vector2 WalkMin => bounds!=null ? bounds.Min+Vector2.one*WallThickness : Vector2.zero;
    public Vector2 WalkMax => bounds!=null ? bounds.Max-Vector2.one*WallThickness : Vector2.zero;
    private GameObject scenery;
    [SerializeField] private int sortingOrder=-5;
    private WorldBounds2D bounds;
    public readonly List<Rect> Obstacles = new List<Rect>();
    private void Awake(){Active=this;bounds=GetComponent<WorldBounds2D>();}
    private void Start(){if(scenery==null)Build(0);}
    public void Build(int region)
    {
        Region=Mathf.Clamp(region,0,2);Obstacles.Clear();
        if(scenery!=null){scenery.SetActive(false);Destroy(scenery);}
        if(bounds==null)bounds=WorldBounds2D.Active;
        if(bounds==null)return;
        scenery=new GameObject(Region==2 ? "Endless Void Rift" : "Expedition Region "+(Region+1));
        var floorSprite = Region == 2
            ? ExpeditionArt.Cell("EndlessTerrainAtlas", 2, 1, 0, 0, 6f)
            : ExpeditionArt.Cell("TerrainAtlas", 2, 2, Region, 0, 6f);
        var floor=Add("Courtyard Floor",bounds.Center,bounds.Size,floorSprite,sortingOrder,false);
        floor.color=Region==0?new Color(.68f,.72f,.72f):Region==1?new Color(.77f,.70f,.68f):new Color(.82f,.78f,.92f);
        Vector2 min=bounds.Min,max=bounds.Max;float wallSize=WallThickness;
        var wall = Region == 2
            ? ExpeditionArt.Cell("EndlessTerrainAtlas", 2, 1, 1, 0, 2f)
            : ExpeditionArt.Cell("TerrainAtlas", 2, 2, Region, 1, 2f);
        // Walls occupy the INSIDE edge of the original camera bounds, so they stay visible.
        Add("North Boundary",new Vector2(bounds.Center.x,max.y-wallSize*.5f),new Vector2(bounds.Size.x,wallSize),wall,4,true);
        Add("South Boundary",new Vector2(bounds.Center.x,min.y+wallSize*.5f),new Vector2(bounds.Size.x,wallSize),wall,4,true);
        Add("West Boundary",new Vector2(min.x+wallSize*.5f,bounds.Center.y),new Vector2(wallSize,bounds.Size.y),wall,4,true);
        Add("East Boundary",new Vector2(max.x-wallSize*.5f,bounds.Center.y),new Vector2(wallSize,bounds.Size.y),wall,4,true);
        // Four perimeter caps share the material, without blocking extra interior space.
        Color capTint = Region == 2 ? new Color(.74f,.68f,.92f) : new Color(.80f,.78f,.69f);
        foreach(var corner in new[]{new Vector2(min.x+wallSize*.5f,min.y+wallSize*.5f),new Vector2(min.x+wallSize*.5f,max.y-wallSize*.5f),new Vector2(max.x-wallSize*.5f,min.y+wallSize*.5f),new Vector2(max.x-wallSize*.5f,max.y-wallSize*.5f)})
            Add("Boundary Cap",corner,Vector2.one*wallSize,wall,5,false).color=capTint;
        Vector2[] offsets=Region==0?new[]{
            new Vector2(-.22f,.18f),new Vector2(.22f,-.18f),new Vector2(-.27f,-.25f),new Vector2(.27f,.25f),
            new Vector2(-.06f,.33f),new Vector2(.07f,-.33f),new Vector2(-.36f,.02f),new Vector2(.36f,-.02f)}
            :Region==1?new[]{
            new Vector2(-.23f,0),new Vector2(.23f,0),new Vector2(-.13f,.27f),new Vector2(.13f,-.27f),
            new Vector2(.30f,.30f),new Vector2(-.30f,-.30f),new Vector2(-.34f,.25f),new Vector2(.34f,-.25f),
            new Vector2(.02f,.37f),new Vector2(-.02f,-.37f)}
            :new[]{
            new Vector2(-.20f,.22f),new Vector2(.20f,.22f),new Vector2(-.20f,-.22f),new Vector2(.20f,-.22f),
            new Vector2(0f,.34f),new Vector2(0f,-.34f),new Vector2(-.35f,0f),new Vector2(.35f,0f)};
        for(int i=0;i<offsets.Length;i++)
        {
            Vector2 pos=bounds.Center+Vector2.Scale(bounds.Size,offsets[i]);
            int column=i%4;
            Vector2 size=column==1?new Vector2(1.5f,1.5f):column==2?new Vector2(3.4f,1.25f):new Vector2(2.5f,1.8f);
            size=Vector2.Min(size,bounds.Size*.07f);
            var footprint=new Rect(pos-size*.5f,size);Obstacles.Add(footprint);
            AddProp(Region==2 ? "Void Ruin "+i : "Solid Ruin "+i,pos,size,column);
        }
    }
    private void AddProp(string name,Vector2 pos,Vector2 footprint,int column)
    {
        var obj=new GameObject(name);obj.transform.SetParent(scenery.transform,false);obj.transform.position=pos;
        var collider=obj.AddComponent<BoxCollider2D>();collider.size=footprint;
        var art=new GameObject("Art");art.transform.SetParent(obj.transform,false);
        // Footprint is the base of the object; taller art rises above it.
        var sr=art.AddComponent<SpriteRenderer>();
        sr.sprite = Region == 2
            ? ExpeditionArt.Cell("EndlessPropsAtlas", 4, 1, column, 0, 1)
            : ExpeditionArt.Cell("PropsAtlas", 4, 2, column, Region, 1);
        sr.sortingOrder=4;
        float height=column==1?footprint.y*1.75f:footprint.y*1.35f;
        art.transform.localScale=new Vector3(footprint.x/ .82f,height,1);
        art.transform.localPosition=new Vector3(0,(height-footprint.y)*.30f,0);
    }
    private SpriteRenderer Add(string label,Vector2 position,Vector2 size,Sprite sprite,int order,bool solid)
    {
        var obj=new GameObject(label);obj.transform.SetParent(scenery.transform,false);obj.transform.position=position;
        var sr=obj.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sortingOrder=order;sr.drawMode=SpriteDrawMode.Tiled;sr.size=size;
        if(solid){var box=obj.AddComponent<BoxCollider2D>();box.size=size;}
        return sr;
    }
    private void OnDestroy(){if(Active==this)Active=null;if(scenery!=null)Destroy(scenery);}
}
