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
    private readonly List<int> eventBag=new List<int>();
    private Vector2 objective;
    private float held;
    private bool carrying;
    private readonly List<GameObject> fragments=new List<GameObject>();
    public const int TrialCount=4;
    private int NextKind()
    {
        if(eventBag.Count==0)for(int i=0;i<TrialCount;i++)eventBag.Add(i);
        int index=Random.Range(0,eventBag.Count),kind=eventBag[index];eventBag.RemoveAt(index);return kind;
    }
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
        label=text.AddComponent<TextMeshProUGUI>();label.font=SurvivorUIFont.Resolve(null);label.fontSize=17;
        label.enableAutoSizing=true;label.fontSizeMin=12;label.fontSizeMax=17;label.color=new Color(.75f,1f,.82f);
        label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false;
        var r=label.rectTransform;r.anchorMin=new Vector2(.28f,.835f);r.anchorMax=new Vector2(.72f,.895f);r.offsetMin=r.offsetMax=Vector2.zero;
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
        if(!wave.IsCombatActive)
        {
            if(IsActive)
            {
                // Do not punish strong players for clearing all mobs before the mini-trial timer finishes!
                bool clearedFairly = (trialKind == 0 && completed >= goal)
                    || (trialKind == 1 && hero.DamageSequence == startDamage)
                    || (trialKind == 2 && held >= goal * 0.5f)
                    || (trialKind == 3 && (completed >= 1 || carrying));
                Finish(clearedFairly);
            }
            return;
        }
        elapsed+=Time.deltaTime;
        if(!attempted&&wave.CampaignEnabled&&EventWave(wave.LocalWave)&&elapsed>=4f)Begin();
        if(!IsActive){if(label!=null)label.text=notice;return;}
        remaining-=Time.deltaTime;
        if(trialKind==0)
        {
            if(completed>=goal){Finish(true);return;}
            if(remaining<=0){Finish(false);return;}
            label.text="미니 이벤트 · 돌진병 사냥  "+completed+" / "+goal+"\n"+Mathf.CeilToInt(remaining)+"초 안에 녹색 표식 처치 · 성공: 추가 강화 1회";
        }
        else if(trialKind==1)
        {
            if(hero.DamageSequence!=startDamage){Finish(false);return;}
            TickHazards();
            if(hero.DamageSequence!=startDamage){Finish(false);return;}
            if(remaining<=0){Finish(true);return;}
            label.text="미니 이벤트 · 균열 회피\n"+Mathf.CeilToInt(remaining)+"초 동안 피격 없이 생존 · 성공: 추가 강화 1회";
        }
        else if(trialKind==2)
        {
            if(Vector2.Distance(hero.transform.position,objective)<=2.2f)held+=Time.deltaTime;
            if(held>=goal){Finish(true);return;}
            if(remaining<=0){Finish(false);return;}
            label.text="미니 이벤트 · 봉인 수호\n원 안에서 "+held.ToString("0.0")+" / "+goal+"초 버티기 · 남은 "+Mathf.CeilToInt(remaining)+"초";
        }
        else
        {
            if(!carrying)
                for(int i=0;i<fragments.Count;i++)
                    if(fragments[i]!=null && Vector2.Distance(hero.transform.position,fragments[i].transform.position)<1.55f)
                    {Destroy(fragments[i]);fragments[i]=null;carrying=true;ExpeditionHUD.ShowAlert("파편 획득! 봉인석으로 운반하세요",1.6f,new Color(0.88f,0.62f,1f,1f));break;}
            if(carrying && Vector2.Distance(hero.transform.position,objective)<1.85f)
            {
                carrying=false;completed++;
                if(completed<goal)ExpeditionHUD.ShowAlert($"파편 운반 완료 ({completed}/{goal})",1.5f,new Color(0.50f,1f,0.80f,1f));
            }
            if(completed>=goal){Finish(true);return;}
            if(remaining<=0){Finish(false);return;}
            label.text="미니 이벤트 · 파편 운반  "+completed+" / "+goal+"\n"+(carrying?"파편 보유 · 청록색 봉인석으로 복귀":"보라색 파편을 하나씩 주워 봉인석으로 운반")+" · "+Mathf.CeilToInt(remaining)+"초";
        }
    }
    private void Begin()
    {
        attempted=true;trialKind=NextKind();completed=0;goal=wave.RegionIndex==0?2:3;
        held=0;carrying=false;startDamage=hero.DamageSequence;remaining=trialKind==0?26f:14f;pulseAt=.8f;tellLeft=0;
        if(trialKind==0)
        {
            for(int i=0;i<goal;i++)
            {
                var enemy=wave.SpawnTrialEnemy();if(enemy==null)continue;targets.Add(enemy);
                var mark=new GameObject("Trial Target Ring");mark.transform.SetParent(enemy.transform,false);
                var renderer=mark.AddComponent<SpriteRenderer>();renderer.sprite=SurvivorSprites.Ring();renderer.color=new Color(.35f,1f,.65f);renderer.sortingOrder=18;
                Vector3 scale=enemy.transform.lossyScale;mark.transform.localScale=new Vector3(1.2f/Mathf.Max(.001f,Mathf.Abs(scale.x)),1.2f/Mathf.Max(.001f,Mathf.Abs(scale.y)),1);markers.Add(mark);
            }
            goal=targets.Count;if(goal==0){return;}
        }
        if(trialKind>=2)
        {
            if(!TryPoint(hero.transform.position,3f,5f,trialKind==2?2.3f:1.3f,out objective))
            {Clear();return;}
            var altar=Mark(objective,1.8f,new Color(.55f,1f,.9f),true);
            Mark(objective,trialKind==2?4.4f:2.5f,new Color(.35f,.95f,.85f,.65f));
            if(trialKind==2){goal=wave.RegionIndex==0?8:10;remaining=35f;}
            else
            {
                goal=3;remaining=34f;
                for(int i=0;i<goal;i++)
                {
                    Vector2 spot;
                    if(!TryPoint(objective,3.5f,5.5f,.55f,out spot,true))
                    {Clear();notice="파편 배치 공간 없음";noticeTime=4;return;}
                    fragments.Add(Mark(spot,.8f,new Color(.8f,.5f,1f)));
                }
            }
            // A few melee pursuers keep objectives active even after the original wave is cleared.
            for(int i=0;i<2;i++)wave.SpawnTrialEnemy(wave.RegionIndex==0?'D':'V');
        }
        IsActive=true;
    }
    private GameObject Mark(Vector2 point,float size,Color color,bool altar=false)
    {
        var go=new GameObject(altar?"Trial Seal":"Trial Objective");go.transform.position=point;
        var renderer=go.AddComponent<SpriteRenderer>();renderer.sprite=altar?ExpeditionArt.Cell("EmberHuntersAtlas",2,2,1,1,1):SurvivorSprites.Ring();
        renderer.color=color;renderer.sortingOrder=altar?11:9;go.transform.localScale=Vector3.one*size;markers.Add(go);return go;
    }
    private bool TryPoint(Vector2 center,float min,float max,float radius,out Vector2 point,bool separate=false)
    {
        float angle=Random.value*Mathf.PI*2;
        for(int i=0;i<48;i++)
        {
            float a=angle+i*Mathf.PI*2/24;Vector2 candidate=center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*Mathf.Lerp(min,max,(i%3)/2f);
            if(!TerrainCollision.IsFree(candidate,radius)||!TerrainCollision.ClearSegment(center,candidate,.55f))continue;
            bool overlaps=false;if(separate)foreach(var f in fragments)if(f!=null&&Vector2.Distance(candidate,f.transform.position)<2.3f){overlaps=true;break;}
            if(overlaps)continue;point=candidate;return true;
        }
        point=center;return false;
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
        if(success&&hero.CurrentHealth>0){AchievementSystem.Unlock("trial_clear");ExpeditionHUD.ShowAlert("미니 이벤트 성공! 추가 강화 +1",2.4f,new Color(0.45f,1f,0.72f,1f));xp.GrantReward("미니 이벤트 성공",1);}
    }
    private void Clear()
    {
        IsActive=false;targets.Clear();fragments.Clear();carrying=false;held=0;foreach(var m in markers)if(m!=null)Destroy(m);markers.Clear();
        foreach(var t in tells)if(t!=null)Destroy(t.gameObject);tells.Clear();centers.Clear();
    }
    private void OnDestroy(){if(ui!=null)Destroy(ui);}
}
