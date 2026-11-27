using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ExpeditionHUD : MonoBehaviour
{
    private PlayerHealth health;
    private PlayerAutoAttack attack;
    private GameObject root, content;
    private RectTransform hearts;
    private Image flash;
    private TMP_Text regionBanner;
    private int lastRegion=-1;
    private float bannerTime;
    private float flashTime;
    private readonly List<HeartGlyph> cells=new List<HeartGlyph>();
    private readonly TMP_Text[] weaponLabels=new TMP_Text[4];
    private readonly Image[] weaponColors=new Image[4];
    private static readonly Color[] colors={new Color(.95f,.75f,.4f),new Color(.55f,.85f,.42f),new Color(.72f,.58f,.96f),new Color(.5f,.8f,.95f)};
    private void Start()
    {
        health=GetComponent<PlayerHealth>();attack=GetComponent<PlayerAutoAttack>();
        root=new GameObject("Expedition HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
        var c=root.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=55;
        var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=.5f;
        content=Rect("Vitals and Loadout",root.transform,Vector2.zero,Vector2.one).gameObject;
        hearts=Rect("Hearts",content.transform,new Vector2(.29f,.915f),new Vector2(.71f,.983f));
        for(int i=0;i<4;i++)
        {
            float x=.23f+i*.135f;
            var box=Rect("Weapon "+i,content.transform,new Vector2(x,.082f),new Vector2(x+.13f,.145f));
            var bg=box.gameObject.AddComponent<Image>();bg.color=new Color(.045f,.055f,.075f,.94f);bg.raycastTarget=false;
            weaponColors[i]=Rect("Accent",box,Vector2.zero,new Vector2(.025f,1)).gameObject.AddComponent<Image>();weaponColors[i].raycastTarget=false;
            weaponLabels[i]=Rect("Label",box,new Vector2(.05f,.06f),new Vector2(.97f,.94f)).gameObject.AddComponent<TextMeshProUGUI>();
            var label=weaponLabels[i];label.font=SurvivorUIFont.Resolve(TMP_Settings.defaultFontAsset);label.fontSize=18;label.enableAutoSizing=true;label.fontSizeMin=13;label.fontSizeMax=18;label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false;
        }
        regionBanner=Rect("Region Banner",content.transform,new Vector2(.20f,.72f),new Vector2(.80f,.84f)).gameObject.AddComponent<TextMeshProUGUI>();
        regionBanner.font=SurvivorUIFont.Resolve(TMP_Settings.defaultFontAsset);regionBanner.fontSize=30;
        regionBanner.alignment=TextAlignmentOptions.Center;regionBanner.raycastTarget=false;
        regionBanner.enableAutoSizing=true;regionBanner.fontSizeMin=18;regionBanner.fontSizeMax=30;
        var shade=regionBanner.gameObject.AddComponent<Shadow>();shade.effectColor=Color.black;shade.effectDistance=new Vector2(2,-2);
        // A narrow edge flash avoids covering the aiming area.
        var edge=Rect("Damage Edge",root.transform,new Vector2(0,0),new Vector2(1,.012f));
        flash=edge.gameObject.AddComponent<Image>();flash.color=Color.clear;flash.raycastTarget=false;
        MobileSafeArea.Attach(c);
    }
    public void Hit(){flashTime=.28f;}
    private void LateUpdate()
    {
        if(root==null||health==null)return;var gm=GameManager.Instance;
        bool show=gm!=null&&!gm.IsGameplayBlocked&&attack!=null&&attack.IsConfigured;
        content.SetActive(show);
        if(gm!=null&&gm.HealthLabel!=null)gm.HealthLabel.enabled=false;
        var arena=ArenaFloorVisual.Active;
        if(arena!=null && lastRegion!=arena.Region)
        {
            lastRegion=arena.Region;bannerTime=4f;
            regionBanner.text=(lastRegion+1)+"지역 · "+arena.RegionName+(lastRegion==1?"\n<size=20>장비·성장 유지 · 체력 최대 2 회복</size>":"\n<size=20>기본 무기를 지키고 조합을 완성하세요</size>");
        }
        if(show)bannerTime=Mathf.Max(0,bannerTime-Time.deltaTime);
        regionBanner.color=new Color(1f,.87f,.6f,Mathf.Clamp01(bannerTime));
        if(cells.Count!=health.MaxHealth)RebuildHearts();
        float pulse=health.CurrentHealth<=2?.85f+.15f*Mathf.Sin(Time.unscaledTime*6):1f;
        for(int i=0;i<cells.Count;i++)
        {
            cells[i].color=i<health.CurrentHealth?new Color(1f,.28f,.32f,pulse):new Color(.22f,.25f,.30f,1f);
            cells[i].rectTransform.localScale=Vector3.one*(i<health.CurrentHealth?1f: .88f);
        }
        for(int i=0;i<4;i++)
        {
            var w=attack!=null?attack.WeaponAt(i):null;
            weaponLabels[i].text=w==null?"빈 슬롯":w.Name+"\n"+(w.Evolved?"진화": "숙련 "+w.Rank+"/5");
            weaponColors[i].color=w==null?new Color(.2f,.24f,.28f):colors[(int)w.Kind];
        }
        if(show)flashTime=Mathf.Max(0,flashTime-Time.deltaTime);
        flash.color=new Color(1,.2f,.22f,show?flashTime/.28f*.8f:0);
    }
    private void RebuildHearts()
    {
        foreach(var h in cells)Destroy(h.gameObject);cells.Clear();int count=Mathf.Max(1,health.MaxHealth);
        int columns=Mathf.Min(count,12),rows=Mathf.CeilToInt(count/12f);float size=Mathf.Min(38f,48f/rows);
        for(int i=0;i<count;i++)
        {
            var r=Rect("Heart "+i,hearts,Vector2.one*.5f,Vector2.one*.5f);r.sizeDelta=new Vector2(size,size);
            r.anchoredPosition=new Vector2((i%12-(columns-1)*.5f)*(size+4),(rows-1)*size*.5f-(i/12)*size);
            var h=r.gameObject.AddComponent<HeartGlyph>();h.raycastTarget=false;cells.Add(h);
        }
    }
    private static RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max)
    {var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;return r;}
    private void OnDisable(){if(root!=null)root.SetActive(false);}
    private void OnEnable(){if(root!=null)root.SetActive(true);}
    private void OnDestroy(){if(root!=null)Destroy(root);}
}
