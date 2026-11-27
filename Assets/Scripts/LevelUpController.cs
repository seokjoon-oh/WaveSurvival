using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(-50)]
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerExperience), typeof(PlayerAutoAttack), typeof(PlayerHealth))]
public class LevelUpController : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_FontAsset uiFont;
    [SerializeField] private bool disableLegacyShop = true;
    [SerializeField] private GameObject legacyShopPanel;
    [SerializeField] private GameObject legacyGoldText;

    [Header("Upgrade limits (test values)")]
    [SerializeField, Min(1)] private int attackMaxLevel = 5;
    [SerializeField, Min(1)] private int attackSpeedMaxLevel = 5;
    [SerializeField, Min(1)] private int caliberMaxLevel = 3;
    [SerializeField, Min(1)] private int spreadMaxLevel = 3;
    [SerializeField, Min(1)] private int healthMaxLevel = 5;
    [SerializeField, Min(1)] private int moveMaxLevel = 5;
    [SerializeField, Min(1)] private int pickupMaxLevel = 4;

    [SerializeField, Min(1)] private int sizeMaxLevel = 5;
    [SerializeField, Min(1)] private int experienceBonusMaxLevel = 5;
    private enum Upgrade { Attack, AttackSpeed, Caliber, Spread, Size, Thrust, Rank, Acquire, Health, Heal, Move, Pickup, ExperienceBonus, SkillCharge, Continue, Evolve }
    private struct Choice
    {
        public Upgrade Kind;
        public int Slot, Build;
        public SurvivorClassKind WeaponKind;
        public Choice(Upgrade kind, int slot = -1, int build = 0, SurvivorClassKind weaponKind = SurvivorClassKind.Gunner) { Kind = kind; Slot = slot; Build = build; WeaponKind = weaponKind; }
    }
    private readonly int[] levels = new int[18]; // Player upgrades only; weapon levels belong to each slot.
    private readonly List<Choice> choices = new List<Choice>(3);
    private readonly List<Choice> eligible = new List<Choice>();
    private PlayerExperience experience;
    private PlayerAutoAttack attack;
    private PlayerHealth health;
    private PlayerMovement movement;
    private GameObject canvasRoot;
    private GameObject modal;
    private GameObject hud;
    private TMP_Text levelLabel;
    private TMP_Text heading;
    private TMP_Text ownedLabel;
    private RectTransform experienceFill;
    private readonly Button[] buttons = new Button[3];
    private readonly TMP_Text[] cardLabels = new TMP_Text[3];
    private bool initialized;
    private bool selecting;

    private void Awake()
    {
        experience = GetComponent<PlayerExperience>();
        attack = GetComponent<PlayerAutoAttack>();
        health = GetComponent<PlayerHealth>();
        movement = GetComponent<PlayerMovement>();
    }

    private void OnEnable()
    {
        if (experience != null) experience.Changed += OnExperienceChanged;
        if (canvasRoot != null) canvasRoot.SetActive(true);
    }

    private void Start()
    {
        if (movement == null || GameManager.Instance == null)
        {
            Debug.LogError("LevelUpController: Player와 GameManager를 확인하세요.", this);
            enabled = false;
            return;
        }
        if (uiFont == null && GameManager.Instance.HealthLabel != null)
            uiFont = GameManager.Instance.HealthLabel.font;
        uiFont = SurvivorUIFont.Resolve(uiFont);

        if (disableLegacyShop)
        {
            var shop = Object.FindAnyObjectByType<UpgradeShop>();
            if (shop != null) shop.enabled = false;
            if (legacyShopPanel == null) legacyShopPanel = GameObject.Find("ShopPanel");
            if (legacyGoldText == null) legacyGoldText = GameObject.Find("GoldText");
            if (legacyShopPanel != null) legacyShopPanel.SetActive(false);
            if (legacyGoldText != null) legacyGoldText.SetActive(false);
            var builder = GetComponent<TurretBuilder>();
            if (builder != null) builder.enabled = false;
        }

        BuildUI();
        initialized = true;
        OnExperienceChanged();
    }

    private void Update()
    {
        if (!initialized || GameManager.Instance == null) return;
        if (GameManager.Instance.IsGameOver)
        {
            modal.SetActive(false);
            return;
        }
        TryOpenSelection();
        if (!modal.activeSelf || GameManager.Instance.IsPaused || GameManager.Instance.IsChoosingClass) return;
        if (SurvivorInput.GetKeyDown(KeyCode.Alpha1)) Choose(0);
        else if (SurvivorInput.GetKeyDown(KeyCode.Alpha2)) Choose(1);
        else if (SurvivorInput.GetKeyDown(KeyCode.Alpha3)) Choose(2);
    }

    private void LateUpdate()
    {
        if (!initialized || hud == null) return;
        var gm = GameManager.Instance;
        hud.SetActive(gm != null && !gm.IsGameplayBlocked);
    }

    private void OnExperienceChanged()
    {
        if (!initialized) return;
        RefreshExperienceUI();
        TryOpenSelection();
    }

    private void TryOpenSelection()
    {
        var gm = GameManager.Instance;
        if (!initialized || gm == null || gm.IsGameOver || gm.IsPaused || gm.IsChoosingClass ||
            gm.IsResumingCombat || experience.IsCollectingWaveExperience || health.CurrentHealth <= 0 || experience.PendingUpgrades <= 0 || modal.activeSelf)
            return;
        gm.SetUpgradeSelection(true);
        RollChoices();
        modal.SetActive(true);
    }

    private int MaxLevel(Upgrade item)
    {
        switch (item)
        {
            case Upgrade.Attack: return Mathf.Max(1, attackMaxLevel);
            case Upgrade.AttackSpeed: return Mathf.Max(1, attackSpeedMaxLevel);
            case Upgrade.Caliber: return Mathf.Max(1, caliberMaxLevel);
            case Upgrade.Spread: return Mathf.Max(1, spreadMaxLevel);
            case Upgrade.Size: return Mathf.Max(1, sizeMaxLevel);
            case Upgrade.Thrust: return 3;
            case Upgrade.Rank: return 5;
            case Upgrade.Health: return Mathf.Max(1, healthMaxLevel);
            case Upgrade.Move: return Mathf.Max(1, moveMaxLevel);
            case Upgrade.Pickup: return Mathf.Max(1, pickupMaxLevel);
            case Upgrade.ExperienceBonus: return Mathf.Max(1, experienceBonusMaxLevel);
            case Upgrade.SkillCharge: return 3;
            default: return 0;
        }
    }
    private int CurrentLevel(Choice choice)
    {
        var w = attack.WeaponAt(choice.Slot);
        if (w == null) return levels[(int)choice.Kind];
        switch (choice.Kind)
        {
            case Upgrade.Attack: return w.DamageLevel;
            case Upgrade.AttackSpeed: return w.SpeedLevel;
            case Upgrade.Caliber: return w.Caliber;
            case Upgrade.Spread: return w.Spread;
            case Upgrade.Size: return w.SizeLevel;
            case Upgrade.Thrust: return w.ThrustLevel;
            case Upgrade.Rank: return w.Rank;
            default: return 0;
        }
    }
    private void AddWeaponChoice(Upgrade kind, int slot)
    {
        var item = new Choice(kind, slot);
        if (CurrentLevel(item) < MaxLevel(kind)) eligible.Add(item);
    }
    private void RollChoices()
    {
        choices.Clear(); eligible.Clear();
        for (int slot = 0; slot < attack.WeaponCount; slot++)
        {
            var w = attack.WeaponAt(slot);
            AddWeaponChoice(Upgrade.Attack, slot);
            if (w.Interval > .1001f) AddWeaponChoice(Upgrade.AttackSpeed, slot);
            AddWeaponChoice(Upgrade.Caliber, slot); AddWeaponChoice(Upgrade.Spread, slot); AddWeaponChoice(Upgrade.Size, slot);
            AddWeaponChoice(Upgrade.Rank, slot);
            if (attack.EvolutionFor(slot) != null) eligible.Add(new Choice(Upgrade.Evolve, slot));
            if (w.Kind == SurvivorClassKind.Knight && w.Choice == 3) AddWeaponChoice(Upgrade.Thrust, slot);
        }
        if (experience.Level >= 3)
            for (int kind = 0; kind < 4; kind++)
            for (int build = 1; build <= 3; build++)
                if (attack.CanAcquire((SurvivorClassKind)kind, build))
                    eligible.Add(new Choice(Upgrade.Acquire, -1, build, (SurvivorClassKind)kind));
        for (int index = (int)Upgrade.Health; index < (int)Upgrade.Continue; index++)
        {
            var kind = (Upgrade)index;
            if (kind == Upgrade.Heal)
            { if (health.CurrentHealth < health.MaxHealth) eligible.Add(new Choice(kind)); }
            else if (levels[index] < MaxLevel(kind) && (kind != Upgrade.SkillCharge || attack.Skills != null))
                eligible.Add(new Choice(kind));
        }
        // Keep access to a second weapon reliable; it is still the player's choice to take it.
        var evolutions = eligible.FindAll(c => c.Kind == Upgrade.Evolve);
        if (evolutions.Count > 0) { var e = evolutions[Random.Range(0,evolutions.Count)]; choices.Add(e); eligible.Remove(e); }
        var acquisitions = eligible.FindAll(c => c.Kind == Upgrade.Acquire);
        if (acquisitions.Count > 0)
        {
            var offer = acquisitions[Random.Range(0, acquisitions.Count)]; choices.Add(offer); eligible.Remove(offer);
        }
        if (choices.Count == 0)
        {
            var weaponChoices = eligible.FindAll(c => c.Slot >= 0);
            if (weaponChoices.Count > 0)
            {
                var offer = weaponChoices[Random.Range(0, weaponChoices.Count)]; choices.Add(offer); eligible.Remove(offer);
            }
        }
        while (choices.Count < 3 && eligible.Count > 0)
        {
            int index = Random.Range(0, eligible.Count); choices.Add(eligible[index]); eligible.RemoveAt(index);
        }
        if (choices.Count == 0) choices.Add(new Choice(Upgrade.Continue));
        heading.text = "레벨 업!  강화 하나를 선택하세요\n" +
            "<size=22>남은 선택: " + experience.PendingUpgrades + "회 · 클릭 또는 숫자 1 / 2 / 3</size>";
        for (int i = 0; i < buttons.Length; i++)
        {
            bool visible = i < choices.Count;
            buttons[i].gameObject.SetActive(visible); buttons[i].interactable = visible;
            if (visible)
            {
                cardLabels[i].text = CardText(choices[i], i + 1);
                buttons[i].targetGraphic.color = choices[i].Kind==Upgrade.Evolve ? new Color(.13f,.28f,.28f) :
                    choices[i].Kind==Upgrade.Acquire ? new Color(.28f,.22f,.12f) : new Color(.10f,.13f,.16f);
            }
        }
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        RefreshOwnedLabel();
    }
    private string NameOf(Upgrade item)
    {
        switch (item)
        {
            case Upgrade.Attack: return "공격력";
            case Upgrade.AttackSpeed: return "공격 속도";
            case Upgrade.Caliber: return "무기 특성";
            case Upgrade.Spread: return "다중 공격";
            case Upgrade.Size: return "공격 크기";
            case Upgrade.Thrust: return "직선 찌르기";
            case Upgrade.Rank: return "무기 숙련";
            case Upgrade.Health: return "최대 체력";
            case Upgrade.Heal: return "체력 회복";
            case Upgrade.Move: return "이동 속도";
            case Upgrade.Pickup: return "경험치 획득 범위";
            case Upgrade.ExperienceBonus: return "성장 가속";
            case Upgrade.SkillCharge: return "스킬 충전";
            default: return "계속하기";
        }
    }
    private string CardText(Choice item, int number)
    {
        var w = attack.WeaponAt(item.Slot);
        if (item.Kind == Upgrade.Evolve)
            return "<b>" + number + ". " + attack.EvolutionFor(item.Slot) + "</b>\n[연계 합성·진화]\n" + w.Name +
                " 숙련 MAX + 다른 직업 무기 Lv.3\n\n피해 +3 · 간격 18% 감소\n크기 +30%p · 추가 발사 +1\n검은 피격 지점에 룬 충격파\n두 재료 무기·기존 강화 모두 유지";
        if (item.Kind == Upgrade.Acquire)
        {
            var build = WeaponBuild.Get(item.WeaponKind, item.Build);
            return "<b>" + number + ". " + build.name + "</b>\n[" + SurvivorClassDefinition.ClassName(item.WeaponKind) +
                "] " + (attack.WeaponCount + 1) + "번째 무기\n\n" + build.description +
                "\n\n기존 무기·강화 유지 / 독립 자동 공격";
        }
        int level = CurrentLevel(item);
        string stage = item.Kind == Upgrade.Heal ? "반복 선택 가능" : item.Kind == Upgrade.Continue ? "모든 강화 완료" :
            level + "/" + MaxLevel(item.Kind) + " → " + (level + 1) + "/" + MaxLevel(item.Kind);
        string effect;
        switch (item.Kind)
        {
            case Upgrade.Attack: effect = "기본 타격 피해 +1\n" + w.Damage + " → " + (w.Damage + 1); break;
            case Upgrade.AttackSpeed: effect = "공격 간격 15% 감소\n" + w.Interval.ToString("0.00") + "초 → " + Mathf.Max(.1f, w.Interval * .85f).ToString("0.00") + "초"; break;
            case Upgrade.Caliber:
                effect = w.Kind == SurvivorClassKind.Archer ? "관통 명중 수 +1\n" + w.Piercing + " → " + (w.Piercing + 1) :
                    w.Kind == SurvivorClassKind.Mage ? "폭발 반경\n" + w.Blast.ToString("0.00") + " → " + (w.Blast + .35f * w.Size).ToString("0.00") :
                    "기본 타격 피해 " + w.Damage + " → " + (w.Damage + 1) + (w.Kind == SurvivorClassKind.Knight ? "\n베기 각도 +10도" : "\n탄환 크기와 판정 범위 증가"); break;
            case Upgrade.Spread: effect = w.Kind == SurvivorClassKind.Knight ? "한 공격의 베기 횟수\n" + (1 + w.Spread) + " → " + (2 + w.Spread) : "동시 발사 수\n" + w.Projectiles + " → " + (w.Projectiles + 1); break;
            case Upgrade.Size: effect = "공격 크기 +15%p\n" + (w.Size * 100).ToString("0") + "% → " + ((w.Size + .15f) * 100).ToString("0") + "%\n그림과 실제 판정 함께 증가"; break;
            case Upgrade.Thrust: effect = "3타 찌르기 강화\n사거리 배율 " + (1.6f + .2f * w.ThrustLevel).ToString("0.0") + " → " + (1.8f + .2f * w.ThrustLevel).ToString("0.0") + "\n피해 배율 " + (1.5f + .25f * w.ThrustLevel).ToString("0.00") + " → " + (1.75f + .25f * w.ThrustLevel).ToString("0.00"); break;
            case Upgrade.Rank: effect = "피해 " + w.Damage + " → " + (w.Damage + 1) + "\n공격 간격 " + w.Interval.ToString("0.00") + "초 → " + Mathf.Max(.1f, w.Interval * .96f).ToString("0.00") + "초"; break;
            case Upgrade.Health: effect = "최대 체력과 현재 체력 +1\n최대 " + health.MaxHealth + " → " + (health.MaxHealth + 1); break;
            case Upgrade.Heal: effect = "현재 체력 최대 2 회복\n" + health.CurrentHealth + " → " + Mathf.Min(health.MaxHealth, health.CurrentHealth + 2); break;
            case Upgrade.Move: effect = "이동 속도 +0.35\n" + movement.MoveSpeed.ToString("0.00") + " → " + (movement.MoveSpeed + .35f).ToString("0.00"); break;
            case Upgrade.Pickup: effect = "경험치 획득 반경 +0.5\n" + experience.PickupRadius.ToString("0.0") + " → " + (experience.PickupRadius + .5f).ToString("0.0"); break;
            case Upgrade.ExperienceBonus: effect = "경험치 획득량 +10%p\n+" + experience.ExperienceBonusPercent + "% → +" + (experience.ExperienceBonusPercent + 10) + "%\n소수점까지 누적"; break;
            case Upgrade.SkillCharge: effect = "게이지 획득량 +15%p\n" + (attack.Skills.ChargeMultiplier * 100).ToString("0") + "% → " + (attack.Skills.ChargeMultiplierAfterUpgrade * 100).ToString("0") + "%"; break;
            default: effect = "지금 선택할 강화가 없습니다.\n전투를 계속합니다."; break;
        }
        string scope = w != null ? "[" + (item.Slot + 1) + ": " + w.Name + "]" : item.Kind == Upgrade.SkillCharge ? "[직업 스킬]" : "[공통]";
        return "<b>" + number + ". " + NameOf(item.Kind) + "</b>\n" + scope + "\n" + stage + "\n\n" + effect;
    }
    private void Choose(int index)
    {
        var gm = GameManager.Instance;
        if (selecting || !initialized || !modal.activeSelf || gm == null || gm.IsGameOver ||
            gm.IsPaused || gm.IsChoosingClass || !gm.IsChoosingUpgrade || index < 0 || index >= choices.Count || experience.PendingUpgrades <= 0) return;
        selecting = true;
        foreach (var button in buttons) button.interactable = false;
        Choice item = choices[index]; var w = attack.WeaponAt(item.Slot);
        if (item.Kind == Upgrade.Acquire && !attack.AcquireWeapon(item.WeaponKind, item.Build))
        { RollChoices(); selecting = false; return; }
        if (item.Kind == Upgrade.Evolve && !attack.EvolveWeapon(item.Slot)) { RollChoices(); selecting = false; return; }
        switch (item.Kind)
        {
            case Upgrade.Attack: w.AddDamage(1); break;
            case Upgrade.AttackSpeed: w.ImproveSpeed(.15f); break;
            case Upgrade.Caliber: w.AddCaliber(); break;
            case Upgrade.Spread: w.AddSpread(); break;
            case Upgrade.Size: w.AddSize(); break;
            case Upgrade.Thrust: w.AddThrust(); break;
            case Upgrade.Rank: w.UpgradeRank(); break;
            case Upgrade.Health: health.IncreaseMaxHealth(1); break;
            case Upgrade.Heal: health.Heal(2); break;
            case Upgrade.Move: movement.IncreaseMoveSpeed(.35f); break;
            case Upgrade.Pickup: experience.IncreasePickupRadius(.5f); break;
            case Upgrade.ExperienceBonus: experience.IncreaseExperienceBonus(10); break;
            case Upgrade.SkillCharge: attack.Skills.ImproveChargeRate(); break;
        }
        if (item.Slot < 0 && item.Kind != Upgrade.Acquire && item.Kind != Upgrade.Heal && item.Kind != Upgrade.Continue) levels[(int)item.Kind]++;
        attack.RefreshWeaponVisuals();
        experience.ConsumeUpgrade(); RefreshExperienceUI();
        if (experience.PendingUpgrades > 0) RollChoices();
        else
        {
            modal.SetActive(false); gm.SetUpgradeSelection(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }
        selecting = false;
    }

    private void RefreshExperienceUI()
    {
        levelLabel.text = "Lv. " + experience.Level + "     EXP " +
            experience.CurrentExperienceExact.ToString("0.##") + " / " + experience.RequiredExperience +
            "   (획득 +" + experience.ExperienceBonusPercent + "%)";
        experienceFill.anchorMax = new Vector2(
            Mathf.Clamp01((float)experience.CurrentExperienceExact / experience.RequiredExperience), 1f);
    }

    private void RefreshOwnedLabel()
    {
        var lines = new List<string>();
        for (int slot = 0; slot < attack.WeaponCount; slot++)
        {
            var w = attack.WeaponAt(slot);
            lines.Add("[" + (slot + 1) + "] " + w.Summary + " · 공격 " + w.DamageLevel + " · 속도 " + w.SpeedLevel + " · 특성 " + w.Caliber);
        }
        if (attack.WeaponCount < PlayerAutoAttack.MaxWeapons) lines.Add("빈 슬롯 " + (PlayerAutoAttack.MaxWeapons - attack.WeaponCount) + "개 · Lv.3부터 직업 혼합 가능");
        var common = new List<string>();
        for (int i = (int)Upgrade.Health; i < (int)Upgrade.Continue; i++)
            if ((Upgrade)i != Upgrade.Heal && levels[i] > 0) common.Add(NameOf((Upgrade)i) + " " + levels[i] + "/" + MaxLevel((Upgrade)i));
        if (common.Count > 0) lines.Add(string.Join(" · ", common));
        ownedLabel.text = string.Join("\n", lines);
    }

    private RectTransform MakeRect(string label, Transform parent, Vector2 min, Vector2 max)
    {
        var go = new GameObject(label, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        return rect;
    }

    private Image MakeImage(RectTransform rect, Color color, bool raycast = false)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color; image.raycastTarget = raycast;
        return image;
    }

    private TMP_Text MakeText(RectTransform rect, int size, TextAlignmentOptions alignment)
    {
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = uiFont; label.fontSize = size; label.color = Color.white;
        label.alignment = alignment; label.raycastTarget = false;
        label.enableAutoSizing = true; label.fontSizeMin = 12; label.fontSizeMax = size;
        return label;
    }

    private void BuildUI()
    {
        canvasRoot = new GameObject("Progression Canvas", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = canvasRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        var hudRect = MakeRect("Progression HUD", canvasRoot.transform, Vector2.zero, Vector2.one);
        hud = hudRect.gameObject;
        var labelRect = MakeRect("Level and Experience", hudRect,
            new Vector2(0.25f, 0.035f), new Vector2(0.75f, 0.075f));
        levelLabel = MakeText(labelRect, 22, TextAlignmentOptions.Center);
        var bar = MakeRect("Experience Bar", hudRect,
            new Vector2(0.25f, 0.015f), new Vector2(0.75f, 0.03f));
        MakeImage(bar, new Color(0.04f, 0.08f, 0.12f, 0.95f));
        experienceFill = MakeRect("Fill", bar, Vector2.zero, Vector2.one);
        MakeImage(experienceFill, new Color(0.25f, 0.85f, 0.95f));

        var overlay = MakeRect("Level Up Panel", canvasRoot.transform, Vector2.zero, Vector2.one);
        modal = overlay.gameObject;
        MakeImage(overlay, new Color(0.025f, 0.04f, 0.065f, 1f), true);
        heading = MakeText(MakeRect("Heading", overlay, new Vector2(0.08f, 0.77f),
            new Vector2(0.92f, 0.91f)), 34, TextAlignmentOptions.Center);
        for (int i = 0; i < 3; i++)
        {
            float left = 0.07f + i * 0.30f;
            var card = MakeRect("Upgrade Card " + (i + 1), overlay,
                new Vector2(left, 0.30f), new Vector2(left + 0.26f, 0.72f));
            var background = MakeImage(card, new Color(.10f,.13f,.16f), true);
            var button = card.gameObject.AddComponent<Button>();
            buttons[i] = button; button.targetGraphic = background;
            var navigation = button.navigation; navigation.mode = Navigation.Mode.None; button.navigation = navigation;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.7f, 1f, 1f);
            colors.pressedColor = new Color(0.5f, 0.8f, 0.9f);
            button.colors = colors;
            int captured = i;
            button.onClick.AddListener(() => Choose(captured));
            cardLabels[i] = MakeText(MakeRect("Text", card, new Vector2(0.07f, 0.07f),
                new Vector2(0.93f, 0.93f)), 25, TextAlignmentOptions.MidlineLeft);
        }
        ownedLabel = MakeText(MakeRect("Owned Upgrades", overlay, new Vector2(0.06f, 0.035f),
            new Vector2(0.94f, 0.265f)), 20, TextAlignmentOptions.Center);
        modal.SetActive(false);
    }

    private void OnDisable()
    {
        if (experience != null) experience.Changed -= OnExperienceChanged;
        if (canvasRoot != null) canvasRoot.SetActive(false);
        if (modal != null && modal.activeSelf)
        {
            modal.SetActive(false);
            if (GameManager.Instance != null) GameManager.Instance.SetUpgradeSelection(false);
        }
    }

    private void OnDestroy()
    {
        if (canvasRoot != null) Destroy(canvasRoot);
    }
}
