using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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
    private enum Upgrade { Attack, AttackSpeed, Caliber, Spread, Health, Heal, Move, Pickup, Size, ExperienceBonus, SkillCharge, Katana, Greatsword, Thrust, BuildOne, BuildTwo, BuildThree, Continue }
    private readonly int[] levels = new int[17];
    private readonly List<Upgrade> choices = new List<Upgrade>(3);
    private readonly List<Upgrade> eligible = new List<Upgrade>(17);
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
            case Upgrade.Health: return Mathf.Max(1, healthMaxLevel);
            case Upgrade.Move: return Mathf.Max(1, moveMaxLevel);
            case Upgrade.Pickup: return Mathf.Max(1, pickupMaxLevel);
            case Upgrade.Size: return Mathf.Max(1, sizeMaxLevel);
            case Upgrade.ExperienceBonus: return Mathf.Max(1, experienceBonusMaxLevel);
            case Upgrade.SkillCharge: return 3;
            case Upgrade.Katana: case Upgrade.Greatsword: return 1;
            case Upgrade.Thrust: return 3;
            case Upgrade.BuildOne: case Upgrade.BuildTwo: case Upgrade.BuildThree: return 1;
            default: return 0;
        }
    }

    private void RollChoices()
    {
        choices.Clear();
        eligible.Clear();
        for (int i = 0; i < 17; i++)
        {
            Upgrade item = (Upgrade)i;
            bool knight = attack.CurrentClass == SurvivorClassKind.Knight;
            if (item == Upgrade.BuildOne || item == Upgrade.BuildTwo || item == Upgrade.BuildThree)
            {
                if (attack.BuildChoice == 0 && experience.Level >= 3) eligible.Add(item);
                continue;
            }
            // Legacy sword entries are replaced by the exclusive three-way specialization.
            if (item == Upgrade.Katana || item == Upgrade.Greatsword) continue;
            if (item == Upgrade.SkillCharge && attack.Skills == null) continue;
            if ((item == Upgrade.Katana || item == Upgrade.Greatsword) && (!knight || attack.SwordStyle != 0)) continue;
            if (item == Upgrade.Thrust && (!knight || attack.BuildChoice != 3)) continue;
            if (item == Upgrade.Heal)
            {
                if (health.CurrentHealth < health.MaxHealth) eligible.Add(item);
            }
            else if (levels[i] < MaxLevel(item) &&
                (item != Upgrade.AttackSpeed || attack.BaseAttackInterval > 0.1001f))
                eligible.Add(item);
        }
        // Guarantee a random specialization slot at level 3+ until one is chosen.
        var builds = eligible.FindAll(item => (int)item >= (int)Upgrade.BuildOne && (int)item <= (int)Upgrade.BuildThree);
        if (builds.Count > 0)
        {
            var offered = builds[Random.Range(0, builds.Count)]; choices.Add(offered); eligible.Remove(offered);
        }
        // Guarantee one usable weapon upgrade when one remains.
        var weapons = eligible.FindAll(item => (int)item <= (int)Upgrade.Spread || item == Upgrade.Katana || item == Upgrade.Greatsword || item == Upgrade.Thrust);
        if (choices.Count == 0 && weapons.Count > 0)
        {
            Upgrade chosen = weapons[Random.Range(0, weapons.Count)];
            choices.Add(chosen);
            eligible.Remove(chosen);
        }
        while (choices.Count < 3 && eligible.Count > 0)
        {
            int index = Random.Range(0, eligible.Count);
            choices.Add(eligible[index]);
            eligible.RemoveAt(index);
        }
        if (choices.Count == 0) choices.Add(Upgrade.Continue);

        heading.text = "레벨 업!  강화 하나를 선택하세요\n" +
            "<size=22>남은 선택: " + experience.PendingUpgrades + "회 · 클릭 또는 숫자 1 / 2 / 3</size>";
        for (int i = 0; i < buttons.Length; i++)
        {
            bool visible = i < choices.Count;
            buttons[i].gameObject.SetActive(visible);
            buttons[i].interactable = visible;
            if (visible) cardLabels[i].text = CardText(choices[i], i + 1);
        }
        RefreshOwnedLabel();
    }

    private string NameOf(Upgrade item)
    {
        switch (item)
        {
            case Upgrade.Attack: return "공격력";
            case Upgrade.AttackSpeed: return "공격 속도";
            case Upgrade.Caliber: return attack.CaliberUpgradeName;
            case Upgrade.Spread: return attack.SpreadUpgradeName;
            case Upgrade.Health: return "최대 체력";
            case Upgrade.Heal: return "체력 회복";
            case Upgrade.Move: return "이동 속도";
            case Upgrade.Pickup: return "경험치 획득 범위";
            case Upgrade.Size: return attack.CurrentClass == SurvivorClassKind.Knight ? "검 크기" : "투사체 크기";
            case Upgrade.ExperienceBonus: return "성장 가속";
            case Upgrade.SkillCharge: return "스킬 충전";
            case Upgrade.Katana: return "카타나";
            case Upgrade.Greatsword: return "대검";
            case Upgrade.Thrust: return "직선 찌르기";
            case Upgrade.BuildOne: case Upgrade.BuildTwo: case Upgrade.BuildThree:
                return WeaponBuild.Get(attack.CurrentClass, (int)item - (int)Upgrade.BuildOne + 1).name;
            default: return "계속하기";
        }
    }

    private string CardText(Upgrade item, int number)
    {
        string stage = item == Upgrade.Heal ? "반복 선택 가능" :
            item == Upgrade.Continue ? "모든 강화 완료" :
            levels[(int)item] + "/" + MaxLevel(item) + " → " +
            (levels[(int)item] + 1) + "/" + MaxLevel(item);
        string effect;
        switch (item)
        {
            case Upgrade.Attack:
                effect = attack.ProjectileName + " 기본 타격 피해 +1\n" + attack.EffectiveAttackDamage + " → " + attack.DamageAfterUpgrade(1); break;
            case Upgrade.AttackSpeed:
                effect = "공격 간격 15% 감소\n" + attack.BaseAttackInterval.ToString("0.00") + "초 → " +
                    Mathf.Max(0.1f, attack.BaseAttackInterval * 0.85f).ToString("0.00") + "초"; break;
            case Upgrade.Caliber:
                effect = attack.CaliberUpgradeDescription; break;
            case Upgrade.Spread:
                effect = attack.CurrentClass == SurvivorClassKind.Knight ? "연속 베기 +1회\n" + (1 + attack.Spread) + "회 → " + (2 + attack.Spread) + "회" : "동시 발사 " + attack.ProjectileName + " +1\n" + attack.ProjectileCount + "발 → " + (attack.ProjectileCount + 1) + "발"; break;
            case Upgrade.Health:
                effect = "최대 체력과 현재 체력 +1\n최대 체력 " + health.MaxHealth + " → " + (health.MaxHealth + 1); break;
            case Upgrade.Heal:
                effect = "현재 체력을 최대 2 회복\n" + health.CurrentHealth + " → " +
                    Mathf.Min(health.MaxHealth, health.CurrentHealth + 2); break;
            case Upgrade.Move:
                effect = "이동 속도 +0.35\n" + movement.MoveSpeed.ToString("0.00") + " → " +
                    (movement.MoveSpeed + 0.35f).ToString("0.00"); break;
            case Upgrade.Pickup:
                effect = "경험치 획득 반경 +0.5\n" + experience.PickupRadius.ToString("0.0") + " → " +
                    (experience.PickupRadius + 0.5f).ToString("0.0"); break;
            case Upgrade.Size:
                effect = "공격 크기 +15%p\n" + (attack.AttackSize * 100f).ToString("0") + "% → " +
                    ((attack.AttackSize + 0.15f) * 100f).ToString("0") + "%\n그림과 실제 공격 범위 함께 증가"; break;
            case Upgrade.ExperienceBonus:
                effect = "경험치 획득량 +10%p\n+" + experience.ExperienceBonusPercent + "% → +" +
                    (experience.ExperienceBonusPercent + 10) + "%\n보석 획득 시 소수점까지 누적"; break;
            case Upgrade.SkillCharge:
                effect = "게이지 획득량 +15%p\n" + (attack.Skills.ChargeMultiplier * 100f).ToString("0") + "% → " + (attack.Skills.ChargeMultiplierAfterUpgrade * 100f).ToString("0") + "%\n직업별 충전 방식에 적용"; break;
            case Upgrade.Katana:
                effect = "공격 간격 15% 감소\n기본 베기 각도 20도 감소\n대검과 동시 선택 불가"; break;
            case Upgrade.Greatsword:
                effect = "검 사거리 +25% · 피해 +1\n공격 간격 20% 증가\n카타나와 동시 선택 불가"; break;
            case Upgrade.Thrust:
                effect = "3번째 공격을 직선 찌르기로 변경\n사거리 ×" + (1.8f + attack.ThrustLevel * 0.2f).ToString("0.0") + " · 피해 ×" + (1.75f + attack.ThrustLevel * 0.25f).ToString("0.00") + "\n좁고 긴 직선상의 모든 적 공격"; break;
            case Upgrade.BuildOne: case Upgrade.BuildTwo: case Upgrade.BuildThree:
                effect = WeaponBuild.Get(attack.CurrentClass, (int)item - (int)Upgrade.BuildOne + 1).description + "\n한 판에 무기 계열 하나만 선택"; break;
            default:
                effect = "지금 선택할 강화가 없습니다.\n전투를 계속합니다."; break;
        }
        return "<b>" + number + ". " + NameOf(item) + "</b>\n\n" + stage + "\n\n" + effect;
    }

    private void Choose(int index)
    {
        var gm = GameManager.Instance;
        if (selecting || !initialized || !modal.activeSelf || gm == null || gm.IsGameOver ||
            gm.IsPaused || gm.IsChoosingClass || !gm.IsChoosingUpgrade || index < 0 || index >= choices.Count ||
            experience.PendingUpgrades <= 0) return;
        selecting = true;
        foreach (var button in buttons) button.interactable = false;
        Upgrade item = choices[index];
        switch (item)
        {
            case Upgrade.Attack: attack.IncreaseAttackDamage(1); break;
            case Upgrade.AttackSpeed: attack.ImproveAttackSpeed(0.15f); break;
            case Upgrade.Caliber: attack.AddCaliber(); break;
            case Upgrade.Spread: attack.AddSpread(); break;
            case Upgrade.Health: health.IncreaseMaxHealth(1); break;
            case Upgrade.Heal: health.Heal(2); break;
            case Upgrade.Move: movement.IncreaseMoveSpeed(0.35f); break;
            case Upgrade.Pickup: experience.IncreasePickupRadius(0.5f); break;
            case Upgrade.Size: attack.IncreaseAttackSize(); break;
            case Upgrade.ExperienceBonus: experience.IncreaseExperienceBonus(10); break;
            case Upgrade.SkillCharge: attack.Skills.ImproveChargeRate(); break;
            case Upgrade.Katana: attack.ChooseSwordStyle(1); break;
            case Upgrade.Greatsword: attack.ChooseSwordStyle(2); break;
            case Upgrade.Thrust: attack.ImproveThrust(); break;
            case Upgrade.BuildOne: case Upgrade.BuildTwo: case Upgrade.BuildThree:
                attack.ChooseBuild((int)item - (int)Upgrade.BuildOne + 1);
                if (attack.CurrentClass == SurvivorClassKind.Knight && attack.BuildChoice == 3) levels[(int)Upgrade.Thrust] = 1;
                break;
        }
        if (item != Upgrade.Heal && item != Upgrade.Continue) levels[(int)item]++;
        experience.ConsumeUpgrade();
        RefreshExperienceUI();
        if (experience.PendingUpgrades > 0) RollChoices();
        else
        {
            modal.SetActive(false);
            gm.SetUpgradeSelection(false);
            gm.BeginUpgradeResume();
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
        var parts = new List<string>();
        for (int i = 0; i < 17; i++)
        {
            Upgrade item = (Upgrade)i;
            if (item == Upgrade.Heal || levels[i] <= 0) continue;
            parts.Add(NameOf(item) + " " + levels[i] + "/" + MaxLevel(item) +
                (levels[i] >= MaxLevel(item) ? " MAX" : ""));
        }
        if (parts.Count == 0) { ownedLabel.text = "아직 선택한 강화가 없습니다."; return; }
        var lines = new List<string>();
        for (int i = 0; i < parts.Count; i += 3)
            lines.Add(string.Join("  ·  ", parts.GetRange(i, Mathf.Min(3, parts.Count - i))));
        ownedLabel.text = "보유 강화\n" + string.Join("\n", lines);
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
            var background = MakeImage(card, new Color(0.10f, 0.23f, 0.28f), true);
            var button = card.gameObject.AddComponent<Button>();
            buttons[i] = button; button.targetGraphic = background;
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
