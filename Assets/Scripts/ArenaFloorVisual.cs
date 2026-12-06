using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class ArenaFloorVisual : MonoBehaviour
{
    public static ArenaFloorVisual Active { get; private set; }
    public int Region { get; private set; }
    public string RegionName => Region == 0 ? "이끼 낀 성채" : Region == 1 ? "잿불 지하성" : Region == 2 ? "만년설의 요새" : "공허의 균열";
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
        Region=Mathf.Clamp(region,0,3);Obstacles.Clear();
        if(scenery!=null){scenery.SetActive(false);Destroy(scenery);}
        if(bounds==null)bounds=WorldBounds2D.Active;
        if(bounds==null)return;
        scenery=new GameObject(Region>=3 ? "Endless Void Rift" : "Expedition Region "+(Region+1));
        if (Region == 2) FrostWeatherFX.Ensure();
        var floorSprite = Region >= 3
            ? ExpeditionArt.Cell("EndlessTerrainAtlas", 2, 1, 0, 0, 6f)
            : Region == 2
                ? ExpeditionArt.Cell("FrostTerrainAtlas", 2, 1, 0, 0, 6f)
                : ExpeditionArt.Cell("TerrainAtlas", 2, 2, Region, 0, 6f);
        var floor=Add("Courtyard Floor",bounds.Center,bounds.Size,floorSprite,sortingOrder,false);
        floor.color=Region==0?new Color(.68f,.72f,.72f):Region==1?new Color(.77f,.70f,.68f):Region==2?new Color(.82f,.89f,.96f):new Color(.82f,.78f,.92f);
        Vector2 min=bounds.Min,max=bounds.Max;float wallSize=WallThickness;
        var wall = Region >= 3
            ? ExpeditionArt.Cell("EndlessTerrainAtlas", 2, 1, 1, 0, 2f)
            : Region == 2
                ? ExpeditionArt.Cell("FrostTerrainAtlas", 2, 1, 1, 0, 2f)
                : ExpeditionArt.Cell("TerrainAtlas", 2, 2, Region, 1, 2f);
        // Walls occupy the INSIDE edge of the original camera bounds, so they stay visible.
        Add("North Boundary",new Vector2(bounds.Center.x,max.y-wallSize*.5f),new Vector2(bounds.Size.x,wallSize),wall,4,true);
        Add("South Boundary",new Vector2(bounds.Center.x,min.y+wallSize*.5f),new Vector2(bounds.Size.x,wallSize),wall,4,true);
        Add("West Boundary",new Vector2(min.x+wallSize*.5f,bounds.Center.y),new Vector2(wallSize,bounds.Size.y),wall,4,true);
        Add("East Boundary",new Vector2(max.x-wallSize*.5f,bounds.Center.y),new Vector2(wallSize,bounds.Size.y),wall,4,true);
        // Four perimeter caps share the material, without blocking extra interior space.
        Color capTint = Region >= 3 ? new Color(.74f,.68f,.92f) : Region == 2 ? new Color(.76f,.88f,.98f) : new Color(.80f,.78f,.69f);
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
            AddProp(Region>=3 ? "Void Ruin "+i : Region==2 ? "Frost Ruin "+i : "Solid Ruin "+i,pos,size,column);
        }
        if (Region == 1)
        {
            // Region 2 (Ember Fortress) environmental magma/fire pools.
            Vector2[] lavaOffsets = {
                new Vector2(-.25f, .22f), new Vector2(.25f, -.22f),
                new Vector2(.27f, .21f), new Vector2(-.27f, -.21f)
            };
            for (int i = 0; i < lavaOffsets.Length; i++)
            {
                Vector2 lp = bounds.Center + Vector2.Scale(bounds.Size, lavaOffsets[i]);
                EmberLavaPool.Spawn(scenery.transform, lp, 1.55f);
            }
        }
    }
    private void AddProp(string name,Vector2 pos,Vector2 footprint,int column)
    {
        var obj=new GameObject(name);obj.transform.SetParent(scenery.transform,false);obj.transform.position=pos;
        var collider=obj.AddComponent<BoxCollider2D>();collider.size=footprint;
        var art=new GameObject("Art");art.transform.SetParent(obj.transform,false);
        // Footprint is the base of the object; taller art rises above it.
        var sr=art.AddComponent<SpriteRenderer>();
        sr.sprite = Region >= 3
            ? ExpeditionArt.Cell("EndlessPropsAtlas", 4, 1, column, 0, 1)
            : Region == 2
                ? ExpeditionArt.Cell("FrostPropsAtlas", 4, 1, column, 0, 1)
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

// Environmental fire/magma pool for Region 2 (Ember Fortress): deals 1 damage if the player lingers inside.
public sealed class EmberLavaPool : MonoBehaviour
{
    private float radius = 1.55f;
    private float burnTimer;
    private PlayerHealth hero;
    private SpriteRenderer coreRenderer, ringRenderer;
    private static Sprite softDisc;

    private static Sprite SoftDisc
    {
        get
        {
            if (softDisc != null) return softDisc;
            const int sz = 64;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[sz * sz];
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half, dy = (y - half) / half;
                    float ang = Mathf.Atan2(dy, dx);
                    float wobble = 0.055f * Mathf.Sin(ang * 5f) + 0.035f * Mathf.Cos(ang * 9f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy) + wobble;
                    if (r > 0.98f) { px[y * sz + x] = new Color32(0, 0, 0, 0); continue; }
                    if (r > 0.85f) { px[y * sz + x] = new Color32(38, 16, 12, 225); continue; } // dark charred rim
                    float noise = Mathf.Sin(x * 0.45f) * Mathf.Cos(y * 0.45f);
                    if (r < 0.46f + noise * 0.08f)
                        px[y * sz + x] = new Color32(255, 195, 68, 225); // bright molten center
                    else if (r < 0.72f + noise * 0.06f)
                        px[y * sz + x] = new Color32(235, 92, 24, 215);  // mid magma
                    else
                        px[y * sz + x] = new Color32(140, 32, 14, 210);  // cooling crust
                }
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            softDisc = Sprite.Create(tex, new Rect(0, 0, sz, sz), Vector2.one * 0.5f, sz);
            return softDisc;
        }
    }

    public static void Spawn(Transform parent, Vector2 position, float radius)
    {
        var go = new GameObject("Ember Lava Pool");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(position.x, position.y, 0f);
        var pool = go.AddComponent<EmberLavaPool>();
        pool.radius = radius;

        var coreGo = new GameObject("Magma Core");
        coreGo.transform.SetParent(go.transform, false);
        coreGo.transform.localScale = Vector3.one * (radius * 2.0f);
        pool.coreRenderer = coreGo.AddComponent<SpriteRenderer>();
        pool.coreRenderer.sprite = SoftDisc;
        pool.coreRenderer.color = Color.white;
        pool.coreRenderer.sortingOrder = -3;

        var ringGo = new GameObject("Magma Rim");
        ringGo.transform.SetParent(go.transform, false);
        ringGo.transform.localScale = Vector3.one * (radius * 1.92f);
        pool.ringRenderer = ringGo.AddComponent<SpriteRenderer>();
        pool.ringRenderer.sprite = SurvivorSprites.Ring();
        pool.ringRenderer.color = new Color(1f, 0.45f, 0.12f, 0.38f);
        pool.ringRenderer.sortingOrder = -2;
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.IsGameplayBlocked) return;
        float pulse = 0.52f + 0.14f * Mathf.Sin(Time.time * 4.5f + transform.position.x);
        if (coreRenderer != null) coreRenderer.color = new Color(1f, 0.34f, 0.08f, pulse);
        if (ringRenderer != null) ringRenderer.color = new Color(1f, 0.72f, 0.24f, 0.58f + 0.2f * Mathf.Sin(Time.time * 6f));

        if (hero == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) hero = p.GetComponent<PlayerHealth>();
        }
        if (hero == null || hero.CurrentHealth <= 0) return;

        float dist = Vector2.Distance(hero.transform.position, transform.position);
        if (dist <= radius * 0.88f)
        {
            burnTimer += Time.deltaTime;
            if (burnTimer >= 0.42f)
            {
                burnTimer = 0f;
                hero.TakeDamage(1);
                ClassShotEffect.ShowHitSpark(hero.transform.position, new Color(1f, 0.45f, 0.12f, 0.95f), 0.55f);
            }
        }
        else
        {
            burnTimer = Mathf.Max(0f, burnTimer - Time.deltaTime * 2f);
        }
    }
}
