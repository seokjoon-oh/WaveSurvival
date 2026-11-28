using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Shared health-bar canvas: bosses always visible, normal enemies only after damage.
[DefaultExecutionOrder(200)]
public class BossHealthHUD : MonoBehaviour
{
    private sealed class Entry
    {
        public EnemyChase boss;
        public SpriteRenderer body;
        public CombatHealthBar bar;
    }
    private static BossHealthHUD instance;
    private readonly List<Entry> entries = new List<Entry>();
    private Camera viewCamera;
    private GameObject canvasRoot;
    private GameObject bossPanel;
    private RectTransform bossFill, bossTrack;
    private TMP_Text bossTitle;
    private WaveSpawner wave;
    public static void Register(EnemyChase boss)
    {
        if (boss == null) return;
        if (instance == null) instance = new GameObject("Boss Health Tracker").AddComponent<BossHealthHUD>();
        foreach (var entry in instance.entries) if (entry.boss == boss) return;
        var bodyTransform = boss.transform.Find("Visual/Body");
        var body = bodyTransform != null ? bodyTransform.GetComponent<SpriteRenderer>() : boss.GetComponent<SpriteRenderer>();
        instance.entries.Add(new Entry { boss = boss, body = body,
            bar = new CombatHealthBar(instance.canvasRoot.transform, 82, 7, new Color(.95f,.24f,.3f)) });
    }
    public static void Unregister(EnemyChase boss)
    {
        if (instance == null) return;
        for (int i = instance.entries.Count - 1; i >= 0; i--)
            if (instance.entries[i].boss == boss) { instance.entries[i].bar.Destroy(); instance.entries.RemoveAt(i); }
    }
    private void Awake()
    {
        canvasRoot = CombatHealthBar.CanvasRoot("Boss Small Health Canvas", 30);
        viewCamera = Camera.main;
        wave = Object.FindAnyObjectByType<WaveSpawner>();
        var panel = Rect("Boss Encounter", canvasRoot.transform, new Vector2(.28f,.82f), new Vector2(.72f,.895f));
        bossPanel = panel.gameObject;
        Paint(panel,new Color(.035f,.025f,.04f,.94f));
        bossTitle=Rect("Boss Name",panel,new Vector2(.025f,.43f),new Vector2(.975f,.98f)).gameObject.AddComponent<TextMeshProUGUI>();
        bossTitle.font=SurvivorUIFont.Resolve(TMP_Settings.defaultFontAsset);
        bossTitle.fontSize=19;bossTitle.enableAutoSizing=true;bossTitle.fontSizeMin=12;bossTitle.fontSizeMax=19;
        bossTitle.alignment=TextAlignmentOptions.Center;bossTitle.color=new Color(1,.83f,.63f);bossTitle.raycastTarget=false;
        bossTrack=Rect("Boss Health Track",panel,new Vector2(.035f,.12f),new Vector2(.965f,.38f));
        Paint(bossTrack,new Color(.18f,.08f,.09f));
        bossFill=Rect("Boss Health",bossTrack,Vector2.zero,Vector2.one);Paint(bossFill,new Color(.82f,.15f,.19f));
        bossPanel.SetActive(false);
    }
    private static RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max)
    {
        var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
        r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;return r;
    }
    private static void Paint(RectTransform r,Color color)
    {var i=r.gameObject.AddComponent<Image>();i.color=color;i.raycastTarget=false;}
    public static string NameFor(char role,int region)
        => role=='M' ? (region==0?"성채의 파수꾼":"잿불의 집행자") :
            (region==0?"이끼에 동화된 영웅 그란딘":"잿불의 군주 발라크");
    private void LateUpdate()
    {
        if (viewCamera == null) viewCamera = Camera.main;
        var gm = GameManager.Instance;
        bool visible = gm != null && !gm.IsGameOver && !gm.IsPaused && !gm.IsChoosingClass && !gm.IsChoosingUpgrade;
        EnemyChase featured=null;
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            var entry = entries[i];
            if (entry.boss == null || !entry.boss.IsAlive || !entry.boss.isActiveAndEnabled)
            { entry.bar.Destroy(); entries.RemoveAt(i); continue; }
            if(entry.boss.IsBoss && (featured==null || entry.boss.EncounterRole=='B'))featured=entry.boss;
            Vector3 feet = entry.boss.transform.position;
            feet.y = entry.body != null && entry.body.enabled ? entry.body.bounds.min.y - .18f : feet.y - entry.boss.CrowdRadius - .2f;
            entry.bar.SetRatio(entry.boss.HealthRatio, gm != null && gm.IsGameplayBlocked ? 0f : Time.deltaTime);
            entry.bar.Place(viewCamera, feet, visible && (entry.boss.IsBoss || entry.boss.HealthRatio < .999f));
        }
        bool upcoming=wave!=null && wave.IsCombatActive && wave.LocalWave==WaveSpawner.CampaignWaveCount;
        bossPanel.SetActive(visible && (featured!=null || upcoming));
        bossTrack.gameObject.SetActive(featured!=null);
        if(featured!=null)
        {
            bossTitle.text=NameFor(featured.EncounterRole,featured.EncounterRegion)+"  "+CombatNumbers.Format(featured.CurrentHealth)+" / "+CombatNumbers.Format(featured.MaxHealth)+
                (featured.HealthRatio<=.5f?" · 격노":"");
            bossFill.anchorMax=new Vector2(featured.HealthRatio,1);
        }
        else if(upcoming)bossTitle.text=wave.FinalBossIncoming?"보스가 다가옵니다":"보스 전초전 · 남은 적을 처치하세요";
    }
    private void OnDisable() { if (canvasRoot != null) canvasRoot.SetActive(false); }
    private void OnEnable() { if (canvasRoot != null) canvasRoot.SetActive(true); }
    private void OnDestroy()
    {
        if (instance == this) instance = null;
        if (canvasRoot != null) Destroy(canvasRoot);
    }
}

