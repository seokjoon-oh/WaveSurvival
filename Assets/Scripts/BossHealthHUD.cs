using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Shared health-bar canvas: bosses always visible, normal enemies only after damage. Bars are pooled.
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
    private readonly List<Entry> entries = new List<Entry>(64);
    private readonly Stack<CombatHealthBar> barPool = new Stack<CombatHealthBar>(64);
    private Camera viewCamera;
    private GameObject canvasRoot;
    private GameObject bossPanel;
    private RectTransform bossFill, bossTrack, bossTitleRect;
    private GameObject portraitFrame;
    private Image portraitImg;
    private TMP_Text bossTitle;
    private WaveSpawner wave;
    private string lastBossText;

    private CombatHealthBar RentBar()
    {
        if (barPool.Count > 0)
        {
            var bar = barPool.Pop();
            if (bar != null && bar.Root != null)
            {
                bar.SetRatio(1f, 0f);
                return bar;
            }
        }
        return new CombatHealthBar(canvasRoot.transform, 82, 7, new Color(.95f, .24f, .3f));
    }

    private void ReturnBar(CombatHealthBar bar)
    {
        if (bar == null || bar.Root == null) return;
        bar.Root.gameObject.SetActive(false);
        if (barPool.Count < 96) barPool.Push(bar);
        else bar.Destroy();
    }

    public static void Register(EnemyChase boss)
    {
        if (boss == null) return;
        if (instance == null) instance = new GameObject("Boss Health Tracker").AddComponent<BossHealthHUD>();
        for (int i = 0; i < instance.entries.Count; i++) if (instance.entries[i].boss == boss) return;
        var bodyTransform = boss.transform.Find("Visual/Body");
        var body = bodyTransform != null ? bodyTransform.GetComponent<SpriteRenderer>() : boss.GetComponent<SpriteRenderer>();
        instance.entries.Add(new Entry { boss = boss, body = body, bar = instance.RentBar() });
    }

    public static void Unregister(EnemyChase boss)
    {
        if (instance == null) return;
        for (int i = instance.entries.Count - 1; i >= 0; i--)
            if (instance.entries[i].boss == boss)
            {
                instance.ReturnBar(instance.entries[i].bar);
                instance.entries.RemoveAt(i);
            }
    }

    private void Awake()
    {
        canvasRoot = CombatHealthBar.CanvasRoot("Boss Small Health Canvas", 30);
        viewCamera = Camera.main;
        wave = Object.FindAnyObjectByType<WaveSpawner>();
        var panel = Rect("Boss Encounter", canvasRoot.transform, new Vector2(.27f, .745f), new Vector2(.73f, .825f));
        bossPanel = panel.gameObject;
        var bp = panel.gameObject.AddComponent<Image>(); bp.raycastTarget = false; SurvivorUITheme.ApplyPanel(bp, new Color(0.12f, 0.07f, 0.09f, 0.96f));

        var pFrame = Rect("Boss Portrait Frame", panel, new Vector2(.012f, .08f), new Vector2(.118f, .92f));
        portraitFrame = pFrame.gameObject;
        Paint(pFrame, new Color(0.06f, 0.04f, 0.06f, 0.95f));
        var pOut = pFrame.gameObject.AddComponent<Outline>(); pOut.effectColor = new Color(0.75f, 0.56f, 0.28f, 0.9f); pOut.effectDistance = new Vector2(1, -1);
        var pRect = Rect("Boss Portrait", pFrame, new Vector2(.06f, .06f), new Vector2(.94f, .94f));
        portraitImg = pRect.gameObject.AddComponent<Image>(); portraitImg.preserveAspect = true; portraitImg.raycastTarget = false;

        bossTitleRect = Rect("Boss Name", panel, new Vector2(.135f, .44f), new Vector2(.975f, .96f));
        bossTitle = bossTitleRect.gameObject.AddComponent<TextMeshProUGUI>();
        bossTitle.font = SurvivorUIFont.Resolve(TMP_Settings.defaultFontAsset);
        bossTitle.fontSize = 19; bossTitle.enableAutoSizing = true; bossTitle.fontSizeMin = 12; bossTitle.fontSizeMax = 19;
        bossTitle.alignment = TextAlignmentOptions.Center; bossTitle.color = new Color(1, .83f, .63f); bossTitle.raycastTarget = false;
        bossTrack = Rect("Boss Health Track", panel, new Vector2(.135f, .12f), new Vector2(.965f, .38f));
        Paint(bossTrack, new Color(.18f, .08f, .09f));
        bossFill = Rect("Boss Health", bossTrack, Vector2.zero, Vector2.one); Paint(bossFill, new Color(.82f, .15f, .19f));
        bossPanel.SetActive(false);
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false);
        r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero; return r;
    }

    private static void Paint(RectTransform r, Color color)
    { var i = r.gameObject.AddComponent<Image>(); i.color = color; i.raycastTarget = false; }

    public static string NameFor(char role, int region, bool endless = false)
    {
        if (endless || region >= 3)
            return role == 'B' ? "공허의 군주 아자르" : "공허의 심판자";
        if (region == 2)
            return role == 'M' ? "빙하의 방패기사" : "온기를 약탈하는 자 브로키스";
        return role == 'M'
            ? (region == 0 ? "포자 투구의 파수꾼" : "심홍의 집행자")
            : (region == 0 ? "이끼에 동화된 영웅 그란딘" : "잿불의 군주 발라크");
    }

    private void LateUpdate()
    {
        if (viewCamera == null) viewCamera = Camera.main;
        var gm = GameManager.Instance;
        bool visible = gm != null && !gm.IsGameOver && !gm.IsPaused && !gm.IsChoosingClass && !gm.IsChoosingUpgrade;
        EnemyChase featured = null;
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            var entry = entries[i];
            if (entry.boss == null || !entry.boss.IsAlive || !entry.boss.isActiveAndEnabled)
            { ReturnBar(entry.bar); entries.RemoveAt(i); continue; }
            if (entry.boss.IsBoss && (featured == null || entry.boss.EncounterRole == 'B')) featured = entry.boss;
            Vector3 feet = entry.boss.transform.position;
            feet.y = entry.body != null && entry.body.enabled ? entry.body.bounds.min.y - .18f : feet.y - entry.boss.CrowdRadius - .2f;
            entry.bar.SetRatio(entry.boss.HealthRatio, gm != null && gm.IsGameplayBlocked ? 0f : Time.deltaTime);
            entry.bar.Place(viewCamera, feet, visible && (entry.boss.IsBoss || entry.boss.HealthRatio < .999f));
        }

        bool isMidbossWave = wave != null && wave.IsCombatActive && wave.LocalWave == WaveSpawner.CampaignMidbossWave;
        bool isFinalBossWave = wave != null && wave.IsCombatActive && wave.LocalWave == WaveSpawner.CampaignWaveCount;
        bool upcoming = isMidbossWave || isFinalBossWave;
        bossPanel.SetActive(visible && (featured != null || upcoming));
        bossTrack.gameObject.SetActive(featured != null);
        if (portraitFrame != null) portraitFrame.SetActive(featured != null);
        if (bossTitleRect != null)
            bossTitleRect.anchorMin = featured != null ? new Vector2(.135f, .44f) : new Vector2(.03f, .20f);
        if (featured != null)
        {
            bool isVoidBoss = featured.EncounterRegion >= 3;
            if (portraitImg != null)
                portraitImg.sprite = ExpeditionArt.BossPortrait(featured.EncounterRegion, featured.EncounterRole, isVoidBoss);
            bool isR2Boss = featured.EncounterRole == 'B' && featured.EncounterRegion >= 1;
            string phaseTag = isR2Boss
                ? (featured.HealthRatio <= 0.30f ? " · 폭주 (3페이즈)" : featured.HealthRatio <= 0.60f ? " · 격노 (2페이즈)" : "")
                : (featured.HealthRatio <= 0.50f ? " · 격노" : "");
            string nextText = NameFor(featured.EncounterRole, featured.EncounterRegion, isVoidBoss) + "  " +
                CombatNumbers.Format(featured.CurrentHealth) + " / " + CombatNumbers.Format(featured.MaxHealth) + phaseTag;
            if (lastBossText != nextText) { bossTitle.text = nextText; lastBossText = nextText; }
            bossFill.anchorMax = new Vector2(featured.HealthRatio, 1);
        }
        else if (upcoming)
        {
            string label = isMidbossWave
                ? (wave.FinalBossIncoming ? "중간보스가 다가옵니다" : "중간보스 전초전 · 남은 적을 처치하세요")
                : (wave.FinalBossIncoming ? "보스가 다가옵니다" : "보스 전초전 · 남은 적을 처치하세요");
            if (lastBossText != label) { bossTitle.text = label; lastBossText = label; }
        }
    }

    private void OnDisable() { if (canvasRoot != null) canvasRoot.SetActive(false); }
    private void OnEnable() { if (canvasRoot != null) canvasRoot.SetActive(true); }
    private void OnDestroy()
    {
        if (instance == this) instance = null;
        barPool.Clear();
        if (canvasRoot != null) Destroy(canvasRoot);
    }
}
