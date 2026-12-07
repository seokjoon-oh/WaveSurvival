using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class ExpeditionHUD : MonoBehaviour
{
    private const int MaxPipIcons = 10;
    private PlayerHealth health;
    private PlayerAutoAttack attack;
    private PlayerExperience experience;
    private GameObject root, content, autoWeaponObj;
    private RectTransform skillFill, xpFill;
    private Image skillImage, flash;
    private static ExpeditionHUD activeHud;
    private TMP_Text title, skillLabel, xpLabel, regionBanner, alertText;
    private Image alertBg;
    private float alertTime;
    private Color alertColor = new Color(1f, 0.90f, 0.35f, 1f);
    private RectTransform frenzyBox, freezeBox, frenzyFill, freezeFill;
    private TMP_Text frenzyLabel, freezeLabel;
    private int lastFrenzyTenths = -1, lastFreezeTenths = -1;
    private readonly Image[] crystalPips = new Image[MaxPipIcons];
    private Image compactCrystalIcon, shieldIcon, shieldDivider;
    private TMP_Text compactHpLabel;
    private readonly TMP_Text[] weaponLabels = new TMP_Text[4];
    private readonly Image[] weaponIcons = new Image[4];
    private readonly Image[] weaponColors = new Image[4];
    private readonly int[] iconKeys = { -1, -1, -1, -1 };
    private readonly string[] lastWeaponTexts = new string[4];
    private string lastTitleText, lastSkillText, lastXpText, lastCompactHp;
    private int lastRegion = -1, lastHp = -1, lastMaxHp = -1, lastShield = -1, lastMaxShield = -1;
    private float bannerTime, flashTime;
    private static readonly Color Gold = new Color(.62f, .51f, .30f);

    private static Sprite crystalFullSprite, crystalEmptySprite, shieldFullSprite, shieldEmptySprite;

    private static Sprite BuildPixelSprite(string[] grid, System.Collections.Generic.Dictionary<char, Color32> palette)
    {
        int h = grid.Length, w = grid[0].Length;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[w * h];
        for (int r = 0; r < h; r++)
        {
            string row = grid[h - 1 - r];
            for (int c = 0; c < w; c++)
                pixels[r * w + c] = palette.TryGetValue(row[c], out var col) ? col : new Color32(0, 0, 0, 0);
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, w, h), Vector2.one * 0.5f, h);
    }

    private static void EnsureVitalSprites()
    {
        if (crystalFullSprite != null) return;
        string[] crystalGrid = {
            "....O....",
            "...OHO...",
            "..OHLRO..",
            ".OHLLRRO.",
            "OHLLRRRDO",
            "OFRRRRRDO",
            "OFRRRRDO.",
            ".OFRRDO..",
            "..OFRDO..",
            "...ODO...",
            "....O....",
        };
        crystalFullSprite = BuildPixelSprite(crystalGrid, new System.Collections.Generic.Dictionary<char, Color32> {
            {'O', new Color32(24,10,16,255)}, {'H', new Color32(255,215,220,255)}, {'L', new Color32(255,110,125,255)},
            {'R', new Color32(220,38,62,255)}, {'F', new Color32(190,26,50,255)}, {'D', new Color32(125,14,32,255)}
        });
        crystalEmptySprite = BuildPixelSprite(crystalGrid, new System.Collections.Generic.Dictionary<char, Color32> {
            {'O', new Color32(26,22,34,255)}, {'H', new Color32(78,70,92,255)}, {'L', new Color32(58,52,70,255)},
            {'R', new Color32(44,38,54,255)}, {'F', new Color32(38,33,48,255)}, {'D', new Color32(28,24,36,255)}
        });

        string[] shieldGrid = {
            ".OOOOOOO.",
            "OHLLLLLDO",
            "OHLCCCADO",
            "OLCCWCADO",
            "OLCWWCADO",
            "OLCCCCADO",
            ".OLCCADO.",
            ".OLLCADO.",
            "..OLADO..",
            "...OAO...",
            "....O....",
        };
        shieldFullSprite = BuildPixelSprite(shieldGrid, new System.Collections.Generic.Dictionary<char, Color32> {
            {'O', new Color32(18,26,38,255)}, {'H', new Color32(230,250,255,255)}, {'L', new Color32(135,220,248,255)},
            {'C', new Color32(72,175,225,255)}, {'W', new Color32(225,248,255,255)}, {'A', new Color32(42,115,168,255)}, {'D', new Color32(30,72,112,255)}
        });
        shieldEmptySprite = BuildPixelSprite(shieldGrid, new System.Collections.Generic.Dictionary<char, Color32> {
            {'O', new Color32(24,26,36,255)}, {'H', new Color32(75,82,96,255)}, {'L', new Color32(56,62,74,255)},
            {'C', new Color32(42,46,58,255)}, {'W', new Color32(58,64,78,255)}, {'A', new Color32(34,38,48,255)}, {'D', new Color32(26,28,38,255)}
        });
    }

    private void Start()
    {
        EnsureVitalSprites();
        health = GetComponent<PlayerHealth>(); attack = GetComponent<PlayerAutoAttack>(); experience = GetComponent<PlayerExperience>();
        root = new GameObject("Expedition HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 45;
        var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
        content = Rect("Vitals and Loadout", root.transform, Vector2.zero, Vector2.one).gameObject;
        var panel = Rect("Character Vitals", content.transform, new Vector2(.018f, .835f), new Vector2(.255f, .98f));
        SurvivorUITheme.ApplyPanel(Paint(panel, SurvivorUITheme.StonePanel), SurvivorUITheme.StonePanel);
        title = Label("Character", panel, new Vector2(.045f, .80f), new Vector2(.96f, .98f), 19, TextAlignmentOptions.MidlineLeft);

        // Blood Crystal HP pips (up to 10 icons; switches to compact crystal + number above 10) + Knight Steel Shield emblem.
        var hpRow = Rect("Blood Crystals", panel, new Vector2(.045f, .55f), new Vector2(.955f, .79f));
        for (int i = 0; i < MaxPipIcons; i++)
        {
            float x0 = i * 0.080f;
            var r = Rect("Crystal " + i, hpRow, new Vector2(x0, .06f), new Vector2(x0 + 0.074f, .94f));
            var img = Paint(r, Color.white);
            img.sprite = crystalFullSprite;
            img.preserveAspect = true;
            crystalPips[i] = img;
        }
        var compIconRect = Rect("Compact Crystal", hpRow, new Vector2(0f, .06f), new Vector2(.10f, .94f));
        compactCrystalIcon = Paint(compIconRect, Color.white);
        compactCrystalIcon.sprite = crystalFullSprite;
        compactCrystalIcon.preserveAspect = true;
        compactCrystalIcon.gameObject.SetActive(false);

        compactHpLabel = Label("Compact HP", hpRow, new Vector2(.12f, 0f), new Vector2(.76f, 1f), 18, TextAlignmentOptions.MidlineLeft);
        compactHpLabel.gameObject.SetActive(false);

        shieldDivider = Paint(Rect("Shield Divider", hpRow, new Vector2(.82f, .16f), new Vector2(.83f, .84f)), new Color(.45f, .40f, .52f, .75f));
        shieldDivider.gameObject.SetActive(false);

        var shRect = Rect("Shield Emblem", hpRow, new Vector2(.85f, .04f), new Vector2(.97f, .96f));
        shieldIcon = Paint(shRect, Color.white);
        shieldIcon.sprite = shieldFullSprite;
        shieldIcon.preserveAspect = true;
        shieldIcon.gameObject.SetActive(false);

        skillFill = Bar(panel, "Skill", .30f, .49f, new Color(.19f, .48f, .72f), out skillImage, out skillLabel);
        Image unused;
        xpFill = Bar(panel, "Experience", .07f, .24f, new Color(.65f, .53f, .26f), out unused, out xpLabel);
        for (int i = 0; i < 4; i++)
        {
            float left = .23f + i * .14f;
            var box = Rect("Weapon " + (i + 1), content.transform, new Vector2(left, .025f), new Vector2(left + .132f, .115f));
            var boxImage = Paint(box, SurvivorUITheme.StonePanel); SurvivorUITheme.ApplyPanel(boxImage, SurvivorUITheme.StonePanel); boxImage.raycastTarget = false;
            weaponColors[i] = Paint(Rect("Rule", box, new Vector2(0, .96f), Vector2.one), Gold);
            var iconRect = Rect("Icon", box, new Vector2(.04f, .27f), new Vector2(.30f, .92f));
            weaponIcons[i] = Paint(iconRect, Color.white); weaponIcons[i].preserveAspect = true;
            weaponLabels[i] = Label("Name", box, new Vector2(.33f, .12f), new Vector2(.97f, .91f), 16, TextAlignmentOptions.MidlineLeft);
        }
        autoWeaponObj = null;
        frenzyBox = BuildPowerupBar(content.transform, "Frenzy Buff", new Color(1f, .54f, .16f), out frenzyFill, out frenzyLabel);
        freezeBox = BuildPowerupBar(content.transform, "Freeze Buff", new Color(.36f, .86f, 1f), out freezeFill, out freezeLabel);
        activeHud = this;
        regionBanner = Label("Region Banner", content.transform, new Vector2(.22f, .72f), new Vector2(.78f, .84f), 28, TextAlignmentOptions.Center);
        var shadow = regionBanner.gameObject.AddComponent<Shadow>(); shadow.effectColor = Color.black; shadow.effectDistance = new Vector2(2, -2);

        var alertPanel = new GameObject("Alert Banner", typeof(RectTransform), typeof(Image));
        alertPanel.transform.SetParent(content.transform, false);
        var ar = alertPanel.GetComponent<RectTransform>();
        ar.anchorMin = new Vector2(.18f, .63f); ar.anchorMax = new Vector2(.82f, .71f);
        ar.offsetMin = ar.offsetMax = Vector2.zero;
        alertBg = alertPanel.GetComponent<Image>();
        alertBg.color = new Color(0.05f, 0.06f, 0.10f, 0f);
        alertBg.raycastTarget = false;
        alertText = Label("Alert Text", alertPanel.transform, new Vector2(.02f, .05f), new Vector2(.98f, .95f), 23, TextAlignmentOptions.Center);
        alertText.fontStyle = FontStyles.Bold;
        var aShadow = alertText.gameObject.AddComponent<Shadow>(); aShadow.effectColor = Color.black; aShadow.effectDistance = new Vector2(2, -2);
        flash = Paint(Rect("Damage Edge", root.transform, Vector2.zero, Vector2.one), Color.clear);
        MobileSafeArea.Attach(canvas);
    }

    public void Hit() { flashTime = .45f; }

    private void RefreshVitals()
    {
        int cur = health.CurrentHealth;
        int max = Mathf.Max(1, health.MaxHealth);
        int sh = health.CurrentShield;
        int maxSh = health.ShieldCapacity;

        if (cur != lastHp || max != lastMaxHp || sh != lastShield || maxSh != lastMaxShield)
        {
            lastHp = cur; lastMaxHp = max; lastShield = sh; lastMaxShield = maxSh;
            bool compact = max > MaxPipIcons;
            for (int i = 0; i < MaxPipIcons; i++)
            {
                bool showPip = !compact && i < max;
                crystalPips[i].gameObject.SetActive(showPip);
                if (showPip) crystalPips[i].sprite = i < cur ? crystalFullSprite : crystalEmptySprite;
            }
            compactCrystalIcon.gameObject.SetActive(compact);
            compactHpLabel.gameObject.SetActive(compact);
            if (compact)
            {
                string cText = $"<b>{cur} / {max}</b>";
                if (lastCompactHp != cText) { compactHpLabel.text = cText; lastCompactHp = cText; }
            }
            bool hasShield = maxSh > 0;
            shieldDivider.gameObject.SetActive(hasShield);
            shieldIcon.gameObject.SetActive(hasShield);
            if (hasShield) shieldIcon.sprite = sh > 0 ? shieldFullSprite : shieldEmptySprite;
        }

        // Low-health crimson warning pulse on the last crystal.
        if (cur == 1 && max <= MaxPipIcons && crystalPips[0].gameObject.activeSelf)
        {
            float pulse = 0.72f + 0.28f * Mathf.Sin(Time.time * 9f);
            crystalPips[0].color = new Color(1f, pulse, pulse, 1f);
        }
        else if (crystalPips[0].color != Color.white)
        {
            crystalPips[0].color = Color.white;
        }
    }

    private void LateUpdate()
    {
        if (root == null || health == null || attack == null) return;
        var gm = GameManager.Instance;
        bool show = gm != null && !gm.IsGameplayBlocked && attack.IsConfigured;
        if (content.activeSelf != show) content.SetActive(show);
        if (gm != null && gm.HealthLabel != null && gm.HealthLabel.enabled) gm.HealthLabel.enabled = false;
        if (!show) return;

        RefreshVitals();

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

        bool isMonk = attack.CurrentClass == SurvivorClassKind.Monk && MonkMartialArts.Active != null;
        if (autoWeaponObj != null && autoWeaponObj.activeSelf == isMonk) autoWeaponObj.SetActive(!isMonk);
        if (isMonk)
        {
            var m = MonkMartialArts.Active;
            for (int i = 0; i < 4; i++)
            {
                var art = (MonkArtKind)i;
                int lv = m.LevelOf(art);
                int mKey = 800 + i;
                if (mKey != iconKeys[i]) { iconKeys[i] = mKey; weaponIcons[i].sprite = MonkVisualFX.ArtIcon(art); }
                weaponIcons[i].enabled = true;
                weaponIcons[i].color = lv <= 0 ? new Color(0.45f, 0.45f, 0.48f, 0.55f) : m.IsAwakened ? new Color(1f, 0.92f, 0.42f, 1f) : Color.white;
                string sub = lv <= 0 ? "미해금" : (lv >= MonkMartialArts.MaxArtLevel ? "Lv.12 MAX ★" : "Lv." + lv + "/12") + (i == 3 ? " · " + m.KillProgress + "/" + m.CurrentKillsRequired : "");
                string mText = m.NameOf(art) + "\n<size=12>" + sub + "</size>";
                if (lastWeaponTexts[i] != mText) { weaponLabels[i].text = mText; lastWeaponTexts[i] = mText; }
                weaponColors[i].color = m.IsAwakened ? new Color(1f, .84f, .26f) : lv >= MonkMartialArts.MaxArtLevel ? Gold : lv > 0 ? new Color(.92f, .54f, .18f) : new Color(.23f, .29f, .31f);
            }
        }
        else
        {
        int repSlot = attack.RepresentativeSlot;
        bool isAuto = attack.IsRepresentativeAutomatic;
        var pas = PassiveWeaponSystem.Active;
        for (int i = 0; i < 4; i++)
        {
            var w = attack.WeaponAt(i);
            if (i == 3 && w == null && pas != null && pas.HasPassive)
            {
                int pKey = 900 + (int)pas.CurrentKind;
                weaponIcons[i].color = PassiveWeaponSystem.ColorOf(pas.CurrentKind);
                if (pKey != iconKeys[i]) { iconKeys[i] = pKey; weaponIcons[i].sprite = PassiveWeaponSystem.IconSprite; }
                weaponIcons[i].enabled = true;
                string pText = PassiveWeaponSystem.NameOf(pas.CurrentKind) + "\n<size=12>패시브 · " + (pas.IsMaxLevel ? "MAX" : "Lv." + pas.Level) + "</size>";
                if (lastWeaponTexts[i] != pText) { weaponLabels[i].text = pText; lastWeaponTexts[i] = pText; }
                weaponColors[i].color = new Color(.48f, .36f, .72f);
                continue;
            }
            int evoHash = w != null && w.Evolved && !string.IsNullOrEmpty(w.EvolutionName) ? (w.EvolutionName.GetHashCode() & 0xFFFF) * 1000 : 0;
            int key = w == null ? -1 : ((int)w.Kind * 10 + w.Choice + evoHash);
            if (w != null) weaponIcons[i].color = w.Evolved ? Color.white : (w.Definition != null ? w.Definition.Tint : Color.white);
            if (key != iconKeys[i]) { iconKeys[i] = key; weaponIcons[i].sprite = w == null ? null : w.DisplaySprite; }
            weaponIcons[i].enabled = w != null;
            string wText = w == null ? "" : w.Name + "\n<size=12>" + (w.IsGenesis ? "창세 · " : w.Transcendent ? "초월 · " : w.BasicMastery ? "극의 · " : w.Evolved ? "진화 · " : "") + "Lv." + w.Rank + (i == repSlot ? (isAuto ? " · 외형자동" : " · 외형고정") : "") + "</size>";
            if (lastWeaponTexts[i] != wText) { weaponLabels[i].text = wText; lastWeaponTexts[i] = wText; }
            weaponColors[i].color = w != null && i == repSlot ? Gold : new Color(.23f, .29f, .31f);
        }
        }

        RefreshPowerupTimers();

        var arena = ArenaFloorVisual.Active;
        if (arena != null && lastRegion != arena.Region)
        { lastRegion = arena.Region; bannerTime = lastRegion == 2 ? 5.2f : 3.5f; regionBanner.text = lastRegion >= 3 ? "무한 균열 · " + arena.RegionName : lastRegion == 2 ? "3지역 · " + arena.RegionName + "\n<size=17><color=#AEEBFF>서리 4스택 시 빙결 · 고드름 기둥 파괴 시 서리 -1</color></size>" : (lastRegion + 1) + "지역 · " + arena.RegionName; }
        bannerTime = Mathf.Max(0, bannerTime - Time.deltaTime);
        flashTime = Mathf.Max(0, flashTime - Time.deltaTime);
        regionBanner.color = new Color(1, .88f, .65f, Mathf.Clamp01(bannerTime));
        alertTime = Mathf.Max(0, alertTime - Time.deltaTime);
        if (alertText != null && alertBg != null)
        {
            float a = Mathf.Clamp01(alertTime * 2.2f);
            alertBg.color = new Color(0.04f, 0.05f, 0.09f, 0.72f * a);
            alertText.color = new Color(alertColor.r, alertColor.g, alertColor.b, a);
        }
        flash.color = new Color(1, .2f, .22f, flashTime / .45f * .12f);
    }

    public static void ShowAlert(string message, float duration = 2.6f, Color? color = null)
    {
        if (activeHud == null || activeHud.alertText == null) return;
        activeHud.alertText.text = message;
        activeHud.alertTime = Mathf.Max(0.8f, duration);
        activeHud.alertColor = color ?? new Color(1f, 0.90f, 0.32f, 1f);
    }

    private void RefreshPowerupTimers()
    {
        float frenzy = FieldPowerupState.FrenzyRemaining;
        float freeze = FieldPowerupState.FreezeRemaining;
        bool hasFrenzy = frenzy > 0.01f;
        bool hasFreeze = freeze > 0.01f;

        if (frenzyBox != null)
        {
            if (frenzyBox.gameObject.activeSelf != hasFrenzy) frenzyBox.gameObject.SetActive(hasFrenzy);
            if (hasFrenzy)
            {
                frenzyBox.anchorMin = new Vector2(.37f, .126f);
                frenzyBox.anchorMax = new Vector2(.63f, .168f);
                Fill(frenzyFill, frenzy / 5.0f);
                int tenths = Mathf.CeilToInt(frenzy * 10f);
                if (tenths != lastFrenzyTenths)
                {
                    lastFrenzyTenths = tenths;
                    frenzyLabel.text = "광폭화   " + (tenths * 0.1f).ToString("0.0") + "초";
                }
            }
            else lastFrenzyTenths = -1;
        }

        if (freezeBox != null)
        {
            if (freezeBox.gameObject.activeSelf != hasFreeze) freezeBox.gameObject.SetActive(hasFreeze);
            if (hasFreeze)
            {
                float bottom = hasFrenzy ? .174f : .126f;
                freezeBox.anchorMin = new Vector2(.37f, bottom);
                freezeBox.anchorMax = new Vector2(.63f, bottom + .042f);
                Fill(freezeFill, freeze / 4.0f);
                int tenths = Mathf.CeilToInt(freeze * 10f);
                if (tenths != lastFreezeTenths)
                {
                    lastFreezeTenths = tenths;
                    freezeLabel.text = "시간 정지   " + (tenths * 0.1f).ToString("0.0") + "초";
                }
            }
            else lastFreezeTenths = -1;
        }
    }

    private static RectTransform BuildPowerupBar(Transform parent, string name, Color fillColor, out RectTransform fill, out TMP_Text label)
    {
        var box = Rect(name, parent, new Vector2(.37f, .126f), new Vector2(.63f, .168f));
        SurvivorUITheme.ApplyPanel(Paint(box, new Color(.08f, .07f, .07f, .92f)), new Color(.08f, .07f, .07f, .92f));
        var track = Rect("Track", box, new Vector2(.03f, .14f), new Vector2(.97f, .86f));
        Paint(track, new Color(.05f, .045f, .05f, .95f));
        fill = Rect("Fill", track, Vector2.zero, Vector2.one);
        Paint(fill, new Color(fillColor.r, fillColor.g, fillColor.b, .82f));
        label = Label("Label", box, new Vector2(.04f, .04f), new Vector2(.96f, .96f), 15, TextAlignmentOptions.Center);
        box.gameObject.SetActive(false);
        return box;
    }

    private static void Fill(RectTransform fill, float ratio) { fill.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1); }
    private static RectTransform Bar(Transform parent, string name, float bottom, float top, Color color, out Image image, out TMP_Text label)
    {
        var border = Rect(name, parent, new Vector2(.045f, bottom), new Vector2(.955f, top)); Paint(border, Gold);
        var track = Rect("Track", border, Vector2.zero, Vector2.one); track.offsetMin = new Vector2(2, 2); track.offsetMax = new Vector2(-2, -2); Paint(track, new Color(.07f, .065f, .06f));
        var fill = Rect("Fill", track, Vector2.zero, Vector2.one); image = Paint(fill, color);
        label = Label("Label", border, new Vector2(.03f, 0), new Vector2(.97f, 1), 15, TextAlignmentOptions.MidlineLeft);
        return fill;
    }
    private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var o = new GameObject(name, typeof(RectTransform)); o.transform.SetParent(parent, false);
        var r = (RectTransform)o.transform; r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero; return r;
    }
    private static Image Paint(RectTransform r, Color color) { var i = r.gameObject.AddComponent<Image>(); i.color = color; i.raycastTarget = false; return i; }
    private static TMP_Text Label(string name, Transform parent, Vector2 min, Vector2 max, int size, TextAlignmentOptions align)
    {
        var t = Rect(name, parent, min, max).gameObject.AddComponent<TextMeshProUGUI>();
        t.font = SurvivorUIFont.Resolve(null); t.fontSize = size; t.color = new Color(.94f, .92f, .86f);
        SurvivorUITheme.ApplyTextShadow(t);
        t.alignment = align; t.raycastTarget = false; t.enableAutoSizing = true; t.fontSizeMin = 11; t.fontSizeMax = size; return t;
    }
    private void OnDestroy() { if (root != null) Destroy(root); }
}
