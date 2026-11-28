using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class ExpeditionHUD : MonoBehaviour
{
    private PlayerHealth health;
    private PlayerAutoAttack attack;
    private PlayerExperience experience;
    private GameObject root, content;
    private RectTransform hpFill, damageTrail, skillFill, xpFill;
    private Image hpImage, skillImage, flash;
    private TMP_Text title, hpLabel, skillLabel, xpLabel, regionBanner;
    private readonly TMP_Text[] weaponLabels = new TMP_Text[4];
    private readonly Image[] weaponIcons = new Image[4];
    private readonly Image[] weaponColors = new Image[4];
    private readonly int[] iconKeys = { -1, -1, -1, -1 };
    private readonly string[] lastWeaponTexts = new string[4];
    private string lastHpText, lastTitleText, lastSkillText, lastXpText;
    private int lastRegion = -1;
    private float bannerTime, flashTime, trailRatio = 1f;
    private static readonly Color Gold = new Color(.62f, .51f, .30f);

    private void Start()
    {
        health = GetComponent<PlayerHealth>(); attack = GetComponent<PlayerAutoAttack>(); experience = GetComponent<PlayerExperience>();
        root = new GameObject("Expedition HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 45;
        var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
        content = Rect("Vitals and Loadout", root.transform, Vector2.zero, Vector2.one).gameObject;
        var panel = Rect("Character Vitals", content.transform, new Vector2(.018f, .835f), new Vector2(.235f, .98f));
        SurvivorUITheme.ApplyPanel(Paint(panel, SurvivorUITheme.StonePanel), SurvivorUITheme.StonePanel);
        title = Label("Character", panel, new Vector2(.045f, .80f), new Vector2(.96f, .98f), 20, TextAlignmentOptions.MidlineLeft);
        hpFill = Bar(panel, "Health", .57f, .77f, new Color(.69f, .12f, .15f), out hpImage, out hpLabel);
        damageTrail = Rect("Recent Damage", hpFill.parent, Vector2.zero, Vector2.one); Paint(damageTrail, new Color(.94f, .68f, .35f));
        damageTrail.SetSiblingIndex(0);
        skillFill = Bar(panel, "Skill", .32f, .50f, new Color(.19f, .48f, .72f), out skillImage, out skillLabel);
        Image unused;
        xpFill = Bar(panel, "Experience", .07f, .25f, new Color(.65f, .53f, .26f), out unused, out xpLabel);
        for (int i = 0; i < 4; i++)
        {
            float left = .23f + i * .14f;
            var box = Rect("Weapon " + (i + 1), content.transform, new Vector2(left, .025f), new Vector2(left + .132f, .115f));
            var boxImage = Paint(box, SurvivorUITheme.StonePanel); SurvivorUITheme.ApplyPanel(boxImage, SurvivorUITheme.StonePanel); boxImage.raycastTarget = true;
            var select = box.gameObject.AddComponent<Button>(); select.targetGraphic = boxImage;
            var nav = select.navigation; nav.mode = UnityEngine.UI.Navigation.Mode.None; select.navigation = nav;
            int slot = i; select.onClick.AddListener(() => { if (attack.WeaponAt(slot) != null) attack.SelectRepresentative(slot); });
            weaponColors[i] = Paint(Rect("Rule", box, new Vector2(0, .96f), Vector2.one), Gold);
            var iconRect = Rect("Icon", box, new Vector2(.04f, .27f), new Vector2(.30f, .92f));
            weaponIcons[i] = Paint(iconRect, Color.white); weaponIcons[i].preserveAspect = true;
            weaponLabels[i] = Label("Name", box, new Vector2(.33f, .12f), new Vector2(.97f, .91f), 16, TextAlignmentOptions.MidlineLeft);
        }
        var autoRect = Rect("Automatic Weapon", content.transform, new Vector2(.68f, .12f), new Vector2(.782f, .16f));
        var autoImage = Paint(autoRect, SurvivorUITheme.ButtonIron); SurvivorUITheme.ApplyButton(autoImage, SurvivorUITheme.ButtonIron); autoImage.raycastTarget = true;
        var autoButton = autoRect.gameObject.AddComponent<Button>(); autoButton.targetGraphic = autoImage;
        var autoNav = autoButton.navigation; autoNav.mode = Navigation.Mode.None; autoButton.navigation = autoNav;
        autoButton.onClick.AddListener(() => attack.SelectRepresentative(-1));
        Label("Auto Label", autoRect, Vector2.zero, Vector2.one, 13, TextAlignmentOptions.Center).text = "무기 자동 선택";
        regionBanner = Label("Region Banner", content.transform, new Vector2(.22f, .72f), new Vector2(.78f, .84f), 28, TextAlignmentOptions.Center);
        var shadow = regionBanner.gameObject.AddComponent<Shadow>(); shadow.effectColor = Color.black; shadow.effectDistance = new Vector2(2, -2);
        flash = Paint(Rect("Damage Edge", root.transform, Vector2.zero, Vector2.one), Color.clear);
        MobileSafeArea.Attach(canvas);
    }

    public void Hit() { flashTime = .45f; }

    private void LateUpdate()
    {
        if (root == null || health == null || attack == null) return;
        var gm = GameManager.Instance;
        bool show = gm != null && !gm.IsGameplayBlocked && attack.IsConfigured;
        if (content.activeSelf != show) content.SetActive(show);
        if (gm != null && gm.HealthLabel != null && gm.HealthLabel.enabled) gm.HealthLabel.enabled = false;
        if (!show) return;

        float ratio = (float)health.CurrentHealth / Mathf.Max(1, health.MaxHealth);
        if (ratio >= trailRatio) trailRatio = ratio;
        else if (flashTime <= .15f) trailRatio = Mathf.MoveTowards(trailRatio, ratio, Time.deltaTime * .65f);
        Fill(hpFill, ratio); Fill(damageTrail, trailRatio);
        hpImage.color = ratio <= .3f ? new Color(.85f, .16f, .15f) : new Color(.69f, .12f, .15f);

        string hpText = "HP " + health.CurrentHealth + " / " + health.MaxHealth + (health.ShieldCapacity > 0 ? "  보호막 " + health.CurrentShield + "/" + health.ShieldCapacity : "");
        if (lastHpText != hpText) { hpLabel.text = hpText; lastHpText = hpText; }

        string titleText = SurvivorClassDefinition.ClassName(attack.CurrentClass) + (experience != null ? "   Lv. " + experience.Level : "");
        if (lastTitleText != titleText) { title.text = titleText; lastTitleText = titleText; }

        var skill = attack.Skills;
        Fill(skillFill, skill != null ? (skill.IsUsingSkill ? skill.ActiveFraction : skill.Gauge / 100f) : 0);
        string skillText = skill != null ? skill.SkillName + "   " + skill.Status : "스킬";
        if (lastSkillText != skillText) { skillLabel.text = skillText; lastSkillText = skillText; }
        skillImage.color = skill != null && skill.Gauge >= 100 ? new Color(.39f, .73f, .91f) : new Color(.19f, .48f, .72f);

        if (experience != null)
        {
            Fill(xpFill, (float)experience.CurrentExperienceExact / Mathf.Max(1, experience.RequiredExperience));
            string xpText = "EXP   " + experience.CurrentExperienceExact.ToString("0.#") + " / " + experience.RequiredExperience;
            if (lastXpText != xpText) { xpLabel.text = xpText; lastXpText = xpText; }
        }

        int repSlot = attack.RepresentativeSlot;
        bool isAuto = attack.IsRepresentativeAutomatic;
        for (int i = 0; i < 4; i++)
        {
            var w = attack.WeaponAt(i); int key = w == null ? -1 : (int)w.Kind * 10 + w.Choice;
            if (w != null) weaponIcons[i].color = w.Definition.Tint;
            if (key != iconKeys[i]) { iconKeys[i] = key; weaponIcons[i].sprite = w == null ? null : w.Definition.Sprite; }
            weaponIcons[i].enabled = w != null;
            string wText = w == null ? "" : w.Name + "\n<size=12>" + (w.Evolved ? "진화 · " : "") + "Lv." + w.Rank + (i == repSlot ? (isAuto ? " · 자동" : " · 고정") : "") + "</size>";
            if (lastWeaponTexts[i] != wText) { weaponLabels[i].text = wText; lastWeaponTexts[i] = wText; }
            weaponColors[i].color = w != null && i == repSlot ? Gold : new Color(.23f, .29f, .31f);
        }

        var arena = ArenaFloorVisual.Active;
        if (arena != null && lastRegion != arena.Region)
        { lastRegion = arena.Region; bannerTime = 3.5f; regionBanner.text = lastRegion >= 2 ? "무한 균열 · " + arena.RegionName : (lastRegion + 1) + "지역 · " + arena.RegionName; }
        bannerTime = Mathf.Max(0, bannerTime - Time.deltaTime);
        flashTime = Mathf.Max(0, flashTime - Time.deltaTime);
        regionBanner.color = new Color(1, .88f, .65f, Mathf.Clamp01(bannerTime));
        flash.color = new Color(1, .2f, .22f, flashTime / .45f * .12f);
    }

    private static void Fill(RectTransform fill, float ratio) { fill.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1); }
    private static RectTransform Bar(Transform parent, string name, float bottom, float top, Color color, out Image image, out TMP_Text label)
    {
        var border = Rect(name, parent, new Vector2(.045f, bottom), new Vector2(.955f, top)); Paint(border, Gold);
        var track = Rect("Track", border, Vector2.zero, Vector2.one); track.offsetMin = new Vector2(2, 2); track.offsetMax = new Vector2(-2, -2); Paint(track, new Color(.07f, .065f, .06f));
        var fill = Rect("Fill", track, Vector2.zero, Vector2.one); image = Paint(fill, color);
        label = Label("Value", border, new Vector2(.025f, 0), new Vector2(.975f, 1), 16, TextAlignmentOptions.MidlineLeft);
        var shadow = label.gameObject.AddComponent<Shadow>(); shadow.effectColor = Color.black; shadow.effectDistance = new Vector2(1, -1);
        return fill;
    }
    private static TMP_Text Label(string name, Transform parent, Vector2 min, Vector2 max, int size, TextAlignmentOptions align)
    {
        var t = Rect(name, parent, min, max).gameObject.AddComponent<TextMeshProUGUI>();
        t.font = SurvivorUIFont.Resolve(TMP_Settings.defaultFontAsset); t.fontSize = size; t.enableAutoSizing = true; t.fontSizeMin = 11; t.fontSizeMax = size;
        t.alignment = align; t.raycastTarget = false; SurvivorUITheme.ApplyTextShadow(t); return t;
    }
    private static Image Paint(RectTransform rect, Color color) { var i = rect.gameObject.AddComponent<Image>(); i.color = color; i.raycastTarget = false; return i; }
    private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    { var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); var r = (RectTransform)go.transform; r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero; return r; }
    private void OnDisable() { if (root != null) root.SetActive(false); }
    private void OnEnable() { if (root != null) root.SetActive(true); }
    private void OnDestroy() { if (root != null) Destroy(root); }
}
