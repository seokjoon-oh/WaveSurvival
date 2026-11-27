using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Optional combat challenge; ordinary wave enemies stay active throughout.
public sealed class CombatTrialDirector : MonoBehaviour
{
    public bool IsActive { get; private set; }
    private WaveSpawner wave;
    private PlayerHealth hero;
    private PlayerExperience xp;
    private int encounterKey=-1,trialKind,goal,completed,startDamage;
    private bool attempted;
    private float elapsed,remaining,pulseAt,tellLeft,noticeTime;
    private readonly HashSet<EnemyChase> targets=new HashSet<EnemyChase>();
    private readonly List<CombatTelegraph> tells=new List<CombatTelegraph>();
    private readonly List<Vector2> centers=new List<Vector2>();
    private readonly List<GameObject> markers=new List<GameObject>();
    private GameObject ui;
    private TMP_Text label;
    private string notice;
    public static bool EventWave(int waveNumber) => waveNumber==2||waveNumber==6;
    private void OnEnable(){EnemyChase.Killed+=OnKilled;}
    private void OnDisable(){EnemyChase.Killed-=OnKilled;Clear();if(ui!=null)ui.SetActive(false);}
    private void Start()
    {
        wave=GetComponent<WaveSpawner>();var p=GameObject.FindGameObjectWithTag("Player");
        if(p!=null){hero=p.GetComponent<PlayerHealth>();xp=p.GetComponent<PlayerExperience>();}
        ui=new GameObject("Combat Trial HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
        var c=ui.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=46;
        var scaler=ui.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=.5f;
        var text=new GameObject("Trial Status",typeof(RectTransform));text.transform.SetParent(ui.transform,false);
        label=text.AddComponent<TextMeshProUGUI>();label.font=SurvivorUIFont.Resolve(null);label.fontSize=21;
        label.enableAutoSizing=true;label.fontSizeMin=15;label.fontSizeMax=21;label.color=new Color(.75f,1f,.82f);
        label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false;
        var r=label.rectTransform;r.anchorMin=new Vector2(.25f,.80f);r.anchorMax=new Vector2(.78f,.885f);r.offsetMin=r.offsetMax=Vector2.zero;
        var shadow=text.AddComponent<Shadow>();shadow.effectColor=Color.black;shadow.effectDistance=new Vector2(2,-2);
        MobileSafeArea.Attach(c);
    }
    private void Update()
    {
        if(wave==null||hero==null||xp==null)return;
        var gm=GameManager.Instance;
        bool blocked=gm!=null&&gm.IsGameplayBlocked;
        if(ui!=null)ui.SetActive(!blocked&&(IsActive||noticeTime>0));
        if(gm!=null&&gm.IsGameOver){Clear();return;}
        if(blocked)return;
        noticeTime=Mathf.Max(0,noticeTime-Time.deltaTime);
        int key=wave.RegionIndex*100+wave.LocalWave;
        if(key!=encounterKey){Clear();encounterKey=key;attempted=false;elapsed=0;noticeTime=0;}
        if(!wave.IsCombatActive){if(IsActive)Finish(false);return;}
        elapsed+=Time.deltaTime;
        if(!attempted&&wave.CampaignEnabled&&EventWave(wave.LocalWave)&&elapsed>=8f)Begin();
        if(!IsActive){if(label!=null)label.text=notice;return;}
        remaining-=Time.deltaTime;
        if(trialKind==0)
        {
            if(completed>=goal){Finish(true);return;}
            if(remaining<=0){Finish(false);return;}
            label.text="미니 이벤트 · 돌진병 사냥  "+completed+" / "+goal+"\n"+Mathf.CeilToInt(remaining)+"초 안에 녹색 표식 처치 · 성공: 추가 강화 1회";
        }
        else
        {
            if(hero.DamageSequence!=startDamage){Finish(false);return;}
            TickHazards();
            if(hero.DamageSequence!=startDamage){Finish(false);return;}
            if(remaining<=0){Finish(true);return;}
            label.text="미니 이벤트 · 균열 회피\n"+Mathf.CeilToInt(remaining)+"초 동안 피격 없이 생존 · 성공: 추가 강화 1회";
        }
    }
    private void Begin()
    {
        attempted=true;trialKind=Random.Range(0,2);completed=0;goal=wave.RegionIndex==0?2:3;
        startDamage=hero.DamageSequence;remaining=trialKind==0?26f:14f;pulseAt=.8f;tellLeft=0;
        if(trialKind==0)
        {
            for(int i=0;i<goal;i++)
            {
                var enemy=wave.SpawnTrialEnemy();if(enemy==null)continue;targets.Add(enemy);
                var mark=new GameObject("Trial Target Ring");mark.transform.SetParent(enemy.transform,false);
                var renderer=mark.AddComponent<SpriteRenderer>();renderer.sprite=SurvivorSprites.Ring();renderer.color=new Color(.35f,1f,.65f);renderer.sortingOrder=18;
                Vector3 scale=enemy.transform.lossyScale;mark.transform.localScale=new Vector3(1.2f/Mathf.Max(.001f,Mathf.Abs(scale.x)),1.2f/Mathf.Max(.001f,Mathf.Abs(scale.y)),1);markers.Add(mark);
            }
            goal=targets.Count;if(goal==0){notice="미니 이벤트 생성 공간 없음";noticeTime=4;return;}
        }
        IsActive=true;
    }
    private void TickHazards()
    {
        if(tells.Count>0)
        {
            tellLeft-=Time.deltaTime;foreach(var t in tells)if(t!=null)t.SetProgress(1-tellLeft/1f);
            if(tellLeft>0)return;
            foreach(var p in centers)if(Vector2.Distance(hero.transform.position,p)<=.95f){hero.TakeDamage(1);break;}
            foreach(var t in tells)if(t!=null)t.Impact();tells.Clear();centers.Clear();pulseAt=1.2f;return;
        }
        pulseAt-=Time.deltaTime;if(pulseAt>0)return;
        Vector2 point=hero.transform.position;centers.Add(point);
        if(wave.RegionIndex==1)
        {
            Vector2 offset=Random.insideUnitCircle.normalized*2.6f;
            if(TerrainCollision.IsFree(point+offset,.95f))centers.Add(point+offset);
            if(TerrainCollision.IsFree(point-offset,.95f))centers.Add(point-offset);
        }
        foreach(var p in centers)tells.Add(CombatTelegraph.WarningSector(p,Vector2.right,.95f,360,new Color(.65f,.4f,1f)));
        tellLeft=1f;
    }
    private void OnKilled(EnemyChase enemy){if(IsActive&&trialKind==0&&targets.Remove(enemy))completed++;}
    private void Finish(bool success)
    {
        if(!IsActive)return;Clear();notice=success?"이벤트 성공 · 추가 강화 선택 1회":"이벤트 종료 · 추가 보상 없음";noticeTime=4;
        if(success&&hero.CurrentHealth>0)xp.GrantReward("미니 이벤트 성공",1);
    }
    private void Clear()
    {
        IsActive=false;targets.Clear();foreach(var m in markers)if(m!=null)Destroy(m);markers.Clear();
        foreach(var t in tells)if(t!=null)Destroy(t.gameObject);tells.Clear();centers.Clear();
    }
    private void OnDestroy(){if(ui!=null)Destroy(ui);}
}
