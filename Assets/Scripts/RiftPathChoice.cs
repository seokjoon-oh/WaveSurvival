using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Phase 148c: Stage-wide Rift Oath selector triggered once at the start of each stage (Wave 1).
// Active across all 8 waves (including Midboss & Final Boss); high-risk oaths grant permanent rewards upon defeating the Final Boss.
public sealed class RiftPathChoice : MonoBehaviour
{
    public enum PathKind
    {
        None = 0,
        // Left (Safe / Utility — temporary / immediate benefits, zero permanent DPS creep)
        Rest = 1,       // Stage 2 & 3 only: Normal stage · Immediately heal +1 HP (refill shield if owned)
        Shrine = 2,     // Enemy speed +8% · Guaranteed Field Shrine on Wave 1 & Wave 5
        Training = 3,   // Enemy count +12% · Stage-wide XP +20%
        Temper = 8,     // Enemy HP +15% · Immediately +1 Extra Weapon Upgrade
        // Right (High-Risk / High-Reward — 4 completely distinct gameplay modifiers, permanent reward on Wave 8 Boss kill)
        Elite = 4,      // +1 Elite & +2 Heavies on every non-boss wave · Boss Clear: +1 Extra Weapon Upgrade
        Haste = 5,      // Enemy/Boss speed +22% & attack telegraph -15% · Boss Clear: Max HP +1 permanently
        Solitude = 6,   // No field heal heart drops all stage · Boss Clear: Permanent Move Speed +0.25 & Stage XP +25%
        Titan = 7       // Enemy/Boss HP +45% · Boss Clear: Permanent Atk Speed +6%, Size +1, Skill Charge +1
    }

    private struct PathDef
    {
        public PathKind Kind;
        public string Title;
        public string Tag;
        public string RiskText;
        public string RewardText;
        public Color Accent;
        public PathDef(PathKind kind, string title, string tag, string risk, string reward, Color accent)
        {
            Kind = kind; Title = title; Tag = tag; RiskText = risk; RewardText = reward; Accent = accent;
        }
    }

    private static readonly PathDef[] LeftPool =
    {
        new PathDef(PathKind.Rest, "안식의 서약", "안정 · 정비", "적 강화 없음 (일반 스테이지)", "즉시 체력 +1 회복 (보호막 보유 시 충전)", new Color(0.42f, 0.92f, 0.68f)),
        new PathDef(PathKind.Shrine, "집중의 서약", "소폭 위험 · 궁극기", "스테이지 전체 적 이동속도 +8%", "스테이지 전체(1~8W) 직업 스킬 충전 속도 +25%", new Color(0.45f, 0.86f, 1.0f)),
        new PathDef(PathKind.Training, "수련의 서약", "소폭 위험 · 성장", "스테이지 전체 적 물량 +12% 증가", "스테이지 전체(1~8W) 경험치 +20%", new Color(0.64f, 0.94f, 0.56f)),
        new PathDef(PathKind.Temper, "연마의 서약", "소폭 위험 · 강화", "스테이지 전체 적 체력 +15%", "즉시 강화 +1회 획득", new Color(0.95f, 0.84f, 0.42f)),
    };

    private static readonly PathDef[] RightPool =
    {
        new PathDef(PathKind.Elite, "정예의 서약", "고위험 · 정예 물량전", "매 웨이브 엘리트 +3 · 중장갑 +3 · 물량 +20% (보스전 엘리트 +2)", "보스(8W) 처치 시: 강화 +2회 확정 · 체력 +1 회복", new Color(1.0f, 0.42f, 0.36f)),
        new PathDef(PathKind.Haste, "광속의 서약", "고위험 · 반응속도전", "적·보스 이동속도 +22% · 공격 예고 시간 -15%", "보스(8W) 처치 시: 최대 체력 +2 영구 증가 · 체력 +2 회복", new Color(1.0f, 0.60f, 0.22f)),
        new PathDef(PathKind.Solitude, "고독의 서약", "고위험 · 회복 봉인", "스테이지 내내 필드 회복 하트 드랍 차단", "보스(8W) 처치 시: 영구 이속 +0.35 · 강화 +1회 · 경험치 +25%", new Color(0.95f, 0.36f, 0.62f)),
        new PathDef(PathKind.Titan, "거인의 서약", "고위험 · 화력 검증", "스테이지 전체 적·보스 체력 +45%", "보스(8W) 처치 시: 영구 공속 +8% · 공격력 +1단계 · 크기 +1 · 강화 +1회", new Color(0.82f, 0.46f, 1.0f)),
    };

    private static RiftPathChoice instance;
    public static PathKind ActivePath { get; private set; } = PathKind.None;
    public static bool IsOpen => instance != null && instance.panel != null && instance.panel.activeSelf;

    public static float HealthScale => ActivePath == PathKind.Titan ? 1.45f : ActivePath == PathKind.Temper ? 1.15f : 1f;
    public static float SpeedScale => ActivePath == PathKind.Haste ? 1.22f : ActivePath == PathKind.Shrine ? 1.08f : 1f;
    public static float SkillChargeScale => ActivePath == PathKind.Shrine ? 1.25f : 1f;
    public static float WarningScale => ActivePath == PathKind.Haste ? 0.85f : 1f;
    public static float ExperienceScale => ActivePath == PathKind.Solitude ? 1.25f : ActivePath == PathKind.Training ? 1.20f : 1f;
    public static bool BlocksFieldHealing => ActivePath == PathKind.Solitude;
    public static bool GuaranteesShrineForWave(int waveNumber) => false;

    public static bool ShouldOffer(int waveNumber) => waveNumber == 1;

    public static void ClearActive()
    {
        ActivePath = PathKind.None;
    }

    public static string ModifyWavePattern(string pattern, int waveNumber)
    {
        if (string.IsNullOrEmpty(pattern) || ActivePath == PathKind.None) return pattern;
        bool isBossWave = waveNumber == WaveSpawner.CampaignMidbossWave || waveNumber == WaveSpawner.CampaignWaveCount;
        if (ActivePath == PathKind.Training && !isBossWave)
        {
            int add = Mathf.Max(3, Mathf.RoundToInt(pattern.Length * 0.12f));
            return pattern + pattern.Substring(0, Mathf.Min(add, pattern.Length));
        }
        if (ActivePath == PathKind.Elite)
        {
            if (isBossWave) return pattern + "EE";
            int add = Mathf.Max(5, Mathf.RoundToInt(pattern.Length * 0.20f));
            return pattern + pattern.Substring(0, Mathf.Min(add, pattern.Length)) + "EEEHHH";
        }
        return pattern;
    }

    public static void GrantStageClearReward(Transform player)
    {
        PathKind done = ActivePath;
        ActivePath = PathKind.None;
        if (done == PathKind.None || player == null) return;

        var hp = player.GetComponent<PlayerHealth>();
        var move = player.GetComponent<PlayerMovement>();
        var atk = player.GetComponent<PlayerAutoAttack>();
        var xp = player.GetComponent<PlayerExperience>();

        switch (done)
        {
            case PathKind.Elite:
                if (xp != null) { xp.GrantReward("정예의 서약 달성 (1/2)", 1); xp.GrantReward("정예의 서약 달성 (2/2)", 1); }
                if (hp != null) hp.Heal(1);
                ExpeditionHUD.ShowAlert("정예의 서약 달성! 강화 +2회 · 체력 +1", 3.0f, new Color(1f, 0.85f, 0.32f, 1f));
                break;
            case PathKind.Haste:
                if (hp != null) { hp.IncreaseMaxHealth(2); hp.Heal(2); }
                ExpeditionHUD.ShowAlert("광속의 서약 달성! 최대 체력 +2 영구 증가", 3.0f, new Color(0.48f, 1f, 0.68f, 1f));
                break;
            case PathKind.Solitude:
                if (move != null) move.IncreaseMoveSpeed(0.35f);
                if (xp != null) xp.GrantReward("고독의 서약 달성", 1);
                ExpeditionHUD.ShowAlert("고독의 서약 달성! 영구 이속 +0.35 · 강화 +1회", 3.0f, new Color(0.55f, 0.94f, 1f, 1f));
                break;
            case PathKind.Titan:
                if (atk != null)
                {
                    atk.ImproveAttackSpeed(0.08f);
                    atk.IncreaseAttackDamage(1);
                    atk.IncreaseAttackSize();
                }
                if (xp != null) xp.GrantReward("거인의 서약 달성", 1);
                ExpeditionHUD.ShowAlert("거인의 서약 달성! 영구 화력 강화(공속·공격력·크기) + 강화 +1회", 3.0f, new Color(0.88f, 0.62f, 1f, 1f));
                break;
        }
    }

    public static IEnumerator OfferForStage(Transform player, int region)
    {
        if (instance == null)
        {
            var go = new GameObject("RiftPathChoiceCanvas");
            instance = go.AddComponent<RiftPathChoice>();
            instance.BuildUI();
        }
        yield return instance.ShowAndWait(player, region);
    }

    private GameObject panel;
    private TMP_Text headerText;
    private TMP_Text[] cardTitles = new TMP_Text[2];
    private TMP_Text[] cardTags = new TMP_Text[2];
    private TMP_Text[] cardBodies = new TMP_Text[2];
    private Image[] cardBorders = new Image[2];
    private PathDef[] currentChoices = new PathDef[2];
    private int pickedIndex = -1;

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        ActivePath = PathKind.None;
    }

    private void BuildUI()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 65;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        MobileSafeArea.Attach(canvas);

        panel = new GameObject("RiftPathPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(transform, false);
        var pr = panel.GetComponent<RectTransform>();
        pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one; pr.offsetMin = pr.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0.03f, 0.04f, 0.07f, 0.78f);

        headerText = MakeText("Header", panel.transform, new Vector2(0.12f, 0.75f), new Vector2(0.88f, 0.88f), 28, TextAlignmentOptions.Center, new Color(1f, 0.90f, 0.58f));
        headerText.fontStyle = FontStyles.Bold;

        for (int i = 0; i < 2; i++)
        {
            int idx = i;
            float x0 = i == 0 ? 0.14f : 0.52f;
            float x1 = i == 0 ? 0.48f : 0.86f;

            var card = new GameObject("PathCard_" + i, typeof(RectTransform), typeof(Image), typeof(Button));
            card.transform.SetParent(panel.transform, false);
            var cr = card.GetComponent<RectTransform>();
            cr.anchorMin = new Vector2(x0, 0.23f); cr.anchorMax = new Vector2(x1, 0.71f);
            cr.offsetMin = cr.offsetMax = Vector2.zero;
            var border = card.GetComponent<Image>();
            border.color = new Color(0.5f, 0.6f, 0.7f, 0.95f);
            cardBorders[i] = border;

            var inner = new GameObject("Inner", typeof(RectTransform), typeof(Image));
            inner.transform.SetParent(card.transform, false);
            var ir = inner.GetComponent<RectTransform>();
            ir.anchorMin = Vector2.zero; ir.anchorMax = Vector2.one;
            ir.offsetMin = new Vector2(3f, 3f); ir.offsetMax = new Vector2(-3f, -3f);
            inner.GetComponent<Image>().color = new Color(0.08f, 0.10f, 0.14f, 0.97f);
            inner.GetComponent<Image>().raycastTarget = false;

            cardTags[i] = MakeText("Tag", inner.transform, new Vector2(0.06f, 0.80f), new Vector2(0.94f, 0.92f), 15, TextAlignmentOptions.Center, Color.white);
            cardTitles[i] = MakeText("Title", inner.transform, new Vector2(0.06f, 0.62f), new Vector2(0.94f, 0.80f), 26, TextAlignmentOptions.Center, Color.white);
            cardTitles[i].fontStyle = FontStyles.Bold;
            cardBodies[i] = MakeText("Body", inner.transform, new Vector2(0.07f, 0.14f), new Vector2(0.93f, 0.60f), 17, TextAlignmentOptions.Center, new Color(0.90f, 0.92f, 0.95f));
            MakeText("Hint", inner.transform, new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.14f), 14, TextAlignmentOptions.Center, new Color(0.68f, 0.72f, 0.78f))
                .text = i == 0 ? "[1] 클릭하여 선택" : "[2] 클릭하여 선택";

            card.GetComponent<Button>().onClick.AddListener(() => { pickedIndex = idx; });
        }

        // Phase 164b: Optional Decline / Skip oath button (no constraint, no bonus)
        var skipBtnGo = new GameObject("SkipOathButton", typeof(RectTransform), typeof(Image), typeof(Button));
        skipBtnGo.transform.SetParent(panel.transform, false);
        var sbr = skipBtnGo.GetComponent<RectTransform>();
        sbr.anchorMin = new Vector2(0.28f, 0.08f); sbr.anchorMax = new Vector2(0.72f, 0.17f);
        sbr.offsetMin = sbr.offsetMax = Vector2.zero;
        var sbImg = skipBtnGo.GetComponent<Image>();
        SurvivorUITheme.ApplyButton(sbImg, SurvivorUITheme.ButtonIron);
        skipBtnGo.GetComponent<Button>().targetGraphic = sbImg;
        skipBtnGo.GetComponent<Button>().onClick.AddListener(() => { pickedIndex = 2; });
        var sbTxt = MakeText("SkipLabel", skipBtnGo.transform, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), 17, TextAlignmentOptions.Center, new Color(0.84f, 0.86f, 0.90f));
        sbTxt.text = "[3] 서약 거절 · 기본 진행 (제약 · 보상 없음)";

        panel.SetActive(false);
    }

    private static TMP_Text MakeText(string name, Transform parent, Vector2 min, Vector2 max, float size, TextAlignmentOptions align, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var r = go.GetComponent<RectTransform>();
        r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero;
        var t = go.AddComponent<TextMeshProUGUI>();
        t.font = SurvivorUIFont.Resolve(null);
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    private IEnumerator ShowAndWait(Transform player, int region)
    {
        // Exclude Rest (heal +1) on Stage 1 (region == 0) since player starts at full HP!
        int leftStart = region == 0 ? 1 : 0;
        currentChoices[0] = LeftPool[Random.Range(leftStart, LeftPool.Length)];
        currentChoices[1] = RightPool[Random.Range(0, RightPool.Length)];
        pickedIndex = -1;

        string stageName = ArenaFloorVisual.Active != null ? ArenaFloorVisual.Active.RegionName : (region + 1) + "지역";
        headerText.text = $"{region + 1}지역 · {stageName} 균열 서약\n<size=16><color=#C8D0DC>이번 스테이지 전체(1~8웨이브 · 보스 포함)에 적용될 서약을 선택하세요</color></size>";
        for (int i = 0; i < 2; i++)
        {
            var d = currentChoices[i];
            cardBorders[i].color = d.Accent;
            cardTags[i].text = d.Tag;
            cardTags[i].color = d.Accent;
            cardTitles[i].text = d.Title;
            cardBodies[i].text = $"<color=#FF8896><b>스테이지 제약</b></color>\n{d.RiskText}\n\n<color=#8CFFB2><b>보상</b></color>\n{d.RewardText}";
        }

        panel.SetActive(true);
        while (pickedIndex < 0)
        {
            if (GameManager.Instance != null && GameManager.Instance.IsGameOver) { panel.SetActive(false); yield break; }
            if (SurvivorInput.GetKeyDown(KeyCode.Alpha1)) pickedIndex = 0;
            else if (SurvivorInput.GetKeyDown(KeyCode.Alpha2)) pickedIndex = 1;
            else if (SurvivorInput.GetKeyDown(KeyCode.Alpha3) || SurvivorInput.GetKeyDown(KeyCode.Escape)) pickedIndex = 2;
            yield return null;
        }
        panel.SetActive(false);

        if (pickedIndex == 2)
        {
            ActivePath = PathKind.None;
            ExpeditionHUD.ShowAlert("서약 거절 · 기본 스테이지로 진행합니다", 2.0f, new Color(0.80f, 0.84f, 0.90f, 1f));
            yield break;
        }

        var chosen = currentChoices[pickedIndex];
        ActivePath = chosen.Kind;

        if (ActivePath == PathKind.Rest && player != null)
        {
            var hp = player.GetComponent<PlayerHealth>();
            if (hp != null) { hp.Heal(1); hp.RefillShield(); }
            ExpeditionHUD.ShowAlert("안식의 서약 · 체력 +1 회복!", 2.2f, chosen.Accent);
        }
        else if (ActivePath == PathKind.Temper && player != null)
        {
            var xp = player.GetComponent<PlayerExperience>();
            if (xp != null) xp.GrantReward("연마의 서약", 1);
            ExpeditionHUD.ShowAlert("연마의 서약 발동! 강화 +1회", 2.4f, chosen.Accent);
        }
        else
        {
            ExpeditionHUD.ShowAlert($"{chosen.Title} 발동! ({chosen.RiskText})", 2.6f, chosen.Accent);
        }
    }
}
