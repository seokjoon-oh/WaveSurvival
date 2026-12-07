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

    private enum Upgrade { Attack, AttackSpeed, Caliber, Spread, Size, Thrust, Rank, Acquire, Health, Heal, Move, Gamble, ExperienceBonus, SkillCharge, Continue, Evolve, AcquirePassive, UpgradePassive, ProjectileSpeed, Transcend, BasicMastery, MonkArt }
    private struct Choice
    {
        public Upgrade Kind;
        public int Slot, Build;
        public SurvivorClassKind WeaponKind;
        public Choice(Upgrade kind, int slot = -1, int build = 0, SurvivorClassKind weaponKind = SurvivorClassKind.Gunner) { Kind = kind; Slot = slot; Build = build; WeaponKind = weaponKind; }
    }
    private readonly int[] levels = new int[24]; // Counts for character-common choices only.
    private readonly List<Choice> choices = new List<Choice>(3);
    private readonly List<Choice> eligible = new List<Choice>();
    private readonly List<Choice> savedChoices = new List<Choice>(3);
    private readonly List<Choice> cachedReplacementChoices = new List<Choice>(3);
    private readonly List<Choice> lastSkippedAcquisitions = new List<Choice>(3);
    private PlayerExperience experience;
    private PlayerAutoAttack attack;
    private PlayerHealth health;
    private PlayerMovement movement;
    private GameObject canvasRoot;
    private GameObject modal;
    private TMP_Text heading;
    private WeaponStatsGrid ownedWeapons;
    private readonly Button[] buttons = new Button[3];
    private readonly TMP_Text[] cardLabels = new TMP_Text[3];
    private TMP_Text statsLabel;
    private UpgradeCategory category;
    private bool commonScreen => category == UpgradeCategory.Common;
    public UpgradeCategory CurrentCategory => category;
    private Button skipButton, rerollButton, replaceButton;
    private TMP_Text rerollLabel, replaceLabel;
    private int lastSkipFrame = -1, lastChooseFrame = -1;
    private readonly UpgradeRerollBudget rerolls = new UpgradeRerollBudget();

    // Option A weapon replacement UI state (once per run, 50% upgrade inheritance, starter & evolved locked).
    private bool replacementMode;
    private Choice pendingReplacement;
    private int pendingReplaceSlot = -1;
    private GameObject replaceConfirmPanel;
    private GameObject codexOverlayPanel;
    private RectTransform codexContentRoot;
    private TMP_Text replaceCompareText;
    private readonly Button[] replaceSlotButtons = new Button[PlayerAutoAttack.MaxWeapons];
    private readonly TMP_Text[] replaceSlotLabels = new TMP_Text[PlayerAutoAttack.MaxWeapons];
    private Button replaceConfirmButton;

    public int RerollsRemaining => rerolls.Remaining;
    public void AddBonusRerolls(int extra) { rerolls.AddBonus(extra); }

    public void ResetForRun()
    {
        rerolls.Reset(); selectionsOffered = 0; sameScreenCount = 0; lastSkipFrame = lastChooseFrame = -1;
        category = UpgradeCategory.Common; replacementMode = false; pendingReplaceSlot = -1;
        System.Array.Clear(levels, 0, levels.Length);
    }

    private static bool SameChoice(Choice a, Choice b)
        => a.Kind == b.Kind && a.Slot == b.Slot && a.Build == b.Build && a.WeaponKind == b.WeaponKind;

    private static string Arrow(string before, string after) => before + " → <color=#7FFFA0><b>" + after + "</b></color>";

    private void RerollChoices()
    {
        var gm = GameManager.Instance;
        if (selecting || !initialized || !modal.activeSelf || gm == null || gm.IsGameOver || gm.IsPaused ||
            gm.IsChoosingClass || !gm.IsChoosingUpgrade || experience.PendingUpgrades <= 0) return;
        if (replacementMode) return;
        if (!rerolls.TrySpend(Time.frameCount)) return;
        RollChoices(true);
    }

    private void SkipAcquisition()
    {
        var gm = GameManager.Instance;
        if (selecting || !initialized || !modal.activeSelf || category != UpgradeCategory.WeaponAcquisition ||
            gm == null || gm.IsGameOver || gm.IsPaused || gm.IsChoosingClass || !gm.IsChoosingUpgrade ||
            experience.PendingUpgrades <= 0 || lastSkipFrame == Time.frameCount) return;
        lastSkipFrame = Time.frameCount;
        lastSkippedAcquisitions.Clear();
        for (int i = 0; i < choices.Count; i++)
            if (choices[i].Kind == Upgrade.Acquire || choices[i].Kind == Upgrade.AcquirePassive)
                lastSkippedAcquisitions.Add(choices[i]);
        category = UpgradeScreenSchedule.Next(attack.WeaponCount, false, previousCategory, sameScreenCount, Random.value);
        previousCategory = category; sameScreenCount = 1;
        // Same reward, no reroll cost; this screen can no longer return to acquisition.
        RollChoices(true);
    }

    private void ToggleReplacementMode()
    {
        var gm = GameManager.Instance;
        if (selecting || !initialized || !modal.activeSelf || gm == null || gm.IsGameOver || gm.IsPaused ||
            gm.IsChoosingClass || !gm.IsChoosingUpgrade || experience.PendingUpgrades <= 0) return;
        if (replacementMode)
        {
            replacementMode = false;
            if (replaceConfirmPanel != null) replaceConfirmPanel.SetActive(false);
        if (codexOverlayPanel != null) codexOverlayPanel.SetActive(false);
            choices.Clear(); choices.AddRange(savedChoices);
            DisplayCurrentChoices();
            return;
        }
        if (RewardPower != 1 || !attack.CanOfferReplacement) return;
        savedChoices.Clear(); savedChoices.AddRange(choices);
        replacementMode = true;
        if (cachedReplacementChoices.Count > 0)
        {
            choices.Clear(); choices.AddRange(cachedReplacementChoices);
        }
        else
        {
            BuildReplacementChoices();
            cachedReplacementChoices.AddRange(choices);
        }
        DisplayCurrentChoices();
    }

    private void BuildReplacementChoices()
    {
        choices.Clear(); eligible.Clear();
        foreach (var def in WeaponDatabase.All)
            if (!attack.IsOwned(def.Kind, def.Choice))
                eligible.Add(new Choice(Upgrade.Acquire, -1, def.Choice, def.Kind));
        for (int card = 0; card < 3 && eligible.Count > 0; card++)
        {
            int idx = Random.Range(0, eligible.Count);
            choices.Add(eligible[idx]);
            eligible.RemoveAt(idx);
        }
    }

    private void OpenReplaceConfirm(Choice candidate)
    {
        pendingReplacement = candidate;
        pendingReplaceSlot = -1;
        for (int i = 0; i < attack.WeaponCount; i++)
            if (attack.CanReplaceSlot(i)) { pendingReplaceSlot = i; break; }
        if (pendingReplaceSlot < 0) return;
        RefreshReplaceConfirmUI();
        replaceConfirmPanel.SetActive(true);
    }

    private void RefreshReplaceConfirmUI()
    {
        var def = WeaponDatabase.Get(pendingReplacement.WeaponKind, pendingReplacement.Build);
        for (int i = 0; i < PlayerAutoAttack.MaxWeapons; i++)
        {
            var w = attack.WeaponAt(i);
            bool canReplace = attack.CanReplaceSlot(i);
            replaceSlotButtons[i].interactable = canReplace;
            bool selected = i == pendingReplaceSlot;
            replaceSlotButtons[i].targetGraphic.color = selected ? new Color(.35f, .28f, .12f)
                : canReplace ? new Color(.14f, .19f, .24f) : new Color(.08f, .09f, .11f);
            string tag = w != null && w.Evolved ? "\n<color=#F0A29B>[진화 무기 · 교체 불가]</color>"
                : selected ? "\n<color=#7FFFA0>[교체 대상 선택됨]</color>" : "\n<color=#B9C7C5>[교체 가능]</color>";
            replaceSlotLabels[i].text = w != null ? $"슬롯 {i + 1}: {w.Name} Lv.{w.Rank}{tag}" : $"슬롯 {i + 1}: 비어 있음";
        }
        var target = attack.WeaponAt(pendingReplaceSlot);
        if (target != null && def != null)
        {
            var d = pendingReplacement.WeaponKind == SurvivorClassKind.Knight ? SurvivorClassDefinition.KnightDefaults()
                : pendingReplacement.WeaponKind == SurvivorClassKind.Archer ? SurvivorClassDefinition.ArcherDefaults()
                : pendingReplacement.WeaponKind == SurvivorClassKind.Mage ? SurvivorClassDefinition.MageDefaults()
                : SurvivorClassDefinition.GunnerDefaults();
            var preview = new EquippedWeapon(pendingReplacement.WeaponKind, d.damage, attack.StartingInterval(pendingReplacement.WeaponKind, d), d.attackRange, d.projectileSpeed, attack.CommonUpgrades);
            preview.Specialize(pendingReplacement.Build);
            preview.InheritHalfFrom(target);
            replaceCompareText.text =
                $"<b>장착 무기 교체 확인</b>  <size=17>(런당 1회 · 개별 강화 50% 계승 · 공통 강화 100% 유지)</size>\n\n" +
                $"<color=#F0A29B>기존 슬롯 {pendingReplaceSlot + 1}: {target.Name} Lv.{target.Rank}</color>  (피해 {CombatNumbers.Format(target.Damage)} · 간격 {attack.IntervalFor(target):0.000}초)\n" +
                $"<color=#7FFFA0>신규 무기: {preview.Name} Lv.{preview.Rank}</color>  (피해 {CombatNumbers.Format(preview.Damage)} · 간격 {attack.IntervalFor(preview):0.000}초)\n" +
                $"<size=16>{def.Description.Replace("\n", " · ")}</size>";
        }
        if (replaceConfirmButton != null) replaceConfirmButton.interactable = attack.CanReplaceSlot(pendingReplaceSlot);
    }

    private void ConfirmReplacement()
    {
        if (selecting || !replacementMode || !attack.CanReplaceSlot(pendingReplaceSlot)) return;
        selecting = true;
        if (attack.ReplaceWeapon(pendingReplaceSlot, pendingReplacement.WeaponKind, pendingReplacement.Build))
        {
            replacementMode = false;
        cachedReplacementChoices.Clear();
            replaceConfirmPanel.SetActive(false);
            attack.RefreshWeaponVisuals();
            experience.ConsumeUpgrade(); RefreshExperienceUI();
            if (experience.PendingUpgrades > 0) RollChoices();
            else
            {
                modal.SetActive(false); GameManager.Instance.SetUpgradeSelection(false);
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            }
        }
        selecting = false;
    }

    private int selectionsOffered, sameScreenCount;
    private UpgradeCategory previousCategory;
    private bool initialized;
    private bool selecting;
    private int RewardPower => experience.CurrentReward.Strength;

    private void Awake()
    {
        experience = GetComponent<PlayerExperience>();
        attack = GetComponent<PlayerAutoAttack>();
        health = GetComponent<PlayerHealth>();
        movement = GetComponent<PlayerMovement>();
        if (GetComponent<RiftGamble>() == null) gameObject.AddComponent<RiftGamble>();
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
        if (codexOverlayPanel != null && codexOverlayPanel.activeSelf)
        {
            if (SurvivorInput.GetKeyDown(KeyCode.Escape)) codexOverlayPanel.SetActive(false);
            return;
        }
        if (replaceConfirmPanel != null && replaceConfirmPanel.activeSelf) return;
        if (SurvivorInput.GetKeyDown(KeyCode.Alpha1)) Choose(0);
        else if (SurvivorInput.GetKeyDown(KeyCode.Alpha2)) Choose(1);
        else if (SurvivorInput.GetKeyDown(KeyCode.Alpha3)) Choose(2);
    }

    private void OnExperienceChanged()
    {
        if (!initialized) return;
        RefreshExperienceUI();
    }

    private void TryOpenSelection()
    {
        var gm = GameManager.Instance;
        if (!initialized || gm == null || gm.IsGameOver || gm.IsPaused || gm.IsChoosingClass ||
            gm.IsRevealingGamble || gm.IsResumingCombat || experience.IsCollectingWaveExperience || health.CurrentHealth <= 0 || experience.PendingUpgrades <= 0 || modal.activeSelf)
            return;
        gm.SetUpgradeSelection(true);
        replacementMode = false;
        cachedReplacementChoices.Clear();
        if (replaceConfirmPanel != null) replaceConfirmPanel.SetActive(false);
        RollChoices();
        modal.SetActive(true);
    }

    private int CurrentLevel(Choice choice) => choice.Slot >= 0 && attack.WeaponAt(choice.Slot) != null ? attack.WeaponAt(choice.Slot).Rank : levels[(int)choice.Kind];
    public bool IsCommonUpgradeScreen => commonScreen;

    private static WeaponUpgradeRule.StatKind ToStatKind(Upgrade u)
    {
        switch (u)
        {
            case Upgrade.Attack: return WeaponUpgradeRule.StatKind.Attack;
            case Upgrade.AttackSpeed: return WeaponUpgradeRule.StatKind.AttackSpeed;
            case Upgrade.Caliber: return WeaponUpgradeRule.StatKind.Caliber;
            case Upgrade.Spread: return WeaponUpgradeRule.StatKind.Spread;
            case Upgrade.Size: return WeaponUpgradeRule.StatKind.Size;
            case Upgrade.Thrust: return WeaponUpgradeRule.StatKind.Thrust;
            default: return WeaponUpgradeRule.StatKind.ProjectileSpeed;
        }
    }

    private void BuildChoices(bool reroll)
    {
        var previousChoices = new List<Choice>(choices);
        choices.Clear(); eligible.Clear();
        if (attack.CurrentClass == SurvivorClassKind.Monk && MonkMartialArts.Active != null)
        {
            var monk = MonkMartialArts.Active;
            var artChoices = new List<Choice>(4);
            for (int a = 0; a < 4; a++)
                if (monk.CanUpgrade((MonkArtKind)a)) artChoices.Add(new Choice(Upgrade.MonkArt, -1, a, SurvivorClassKind.Monk));
            if (!reroll)
            {
                cachedReplacementChoices.Clear();
                bool rollArts = artChoices.Count > 0 && (previousCategory == UpgradeCategory.Common || Random.value < 0.68f);
                category = rollArts ? UpgradeCategory.WeaponUpgrade : UpgradeCategory.Common;
                sameScreenCount = selectionsOffered > 0 && category == previousCategory ? sameScreenCount + 1 : 1;
                previousCategory = category; selectionsOffered++;
            }
            if (category != UpgradeCategory.Common && artChoices.Count > 0)
            {
                eligible.AddRange(artChoices);
                if (eligible.Count < 3)
                {
                    eligible.Add(new Choice(Upgrade.Attack));
                    eligible.Add(new Choice(Upgrade.AttackSpeed));
                    eligible.Add(new Choice(Upgrade.Move));
                }
            }
            else
            {
                category = UpgradeCategory.Common;
                foreach (var kind in new[] { Upgrade.Attack, Upgrade.AttackSpeed, Upgrade.Size, Upgrade.Health, Upgrade.Move, Upgrade.ExperienceBonus })
                    eligible.Add(new Choice(kind));
                if (RewardPower == 1 && !GetComponent<RiftGamble>().Owned && Random.value < .15f)
                    choices.Add(new Choice(Upgrade.Gamble));
                if (health.CurrentHealth < health.MaxHealth) eligible.Add(new Choice(Upgrade.Heal));
                if (attack.Skills != null) eligible.Add(new Choice(Upgrade.SkillCharge));
            }
            if (reroll)
            {
                var fresh = eligible.FindAll(c => !previousChoices.Exists(p => SameChoice(c, p)));
                if (fresh.Count >= 3 - choices.Count) { eligible.Clear(); eligible.AddRange(fresh); }
            }
            while (choices.Count < 3 && eligible.Count > 0)
            {
                int idx = Random.Range(0, eligible.Count); choices.Add(eligible[idx]); eligible.RemoveAt(idx);
            }
            if (choices.Count == 0) choices.Add(new Choice(Upgrade.Continue));
            return;
        }
        if (!reroll)
        {
            cachedReplacementChoices.Clear();
            bool canAcquire = RewardPower == 1 && attack.OccupiedSlotCount < PlayerAutoAttack.MaxWeapons;
            category = UpgradeScreenSchedule.Next(attack.WeaponCount, canAcquire, previousCategory, sameScreenCount, Random.value);
            sameScreenCount = selectionsOffered > 0 && category == previousCategory ? sameScreenCount + 1 : 1;
            previousCategory = category; selectionsOffered++;
        }
        if (category == UpgradeCategory.WeaponAcquisition && (RewardPower != 1 || attack.OccupiedSlotCount >= PlayerAutoAttack.MaxWeapons))
            category = UpgradeCategory.WeaponUpgrade;
        if (category == UpgradeCategory.WeaponAcquisition && attack.IsPassiveSlotReady)
        {
            var passivePicks = PassiveWeaponSystem.RollThreeCandidates();
            for (int i = 0; i < passivePicks.Count; i++)
                choices.Add(new Choice(Upgrade.AcquirePassive, -1, (int)passivePicks[i]));
        }
        else if (category == UpgradeCategory.WeaponAcquisition)
        {
            foreach (var definition in WeaponDatabase.All)
                if (attack.CanAcquire(definition.Kind, definition.Choice))
                    eligible.Add(new Choice(Upgrade.Acquire, -1, definition.Choice, definition.Kind));
            // Prefer own-class & synergy partner weapons for consistent high-roll builds, while excluding just-skipped weapons on next offer.
            for (int card = 0; card < 3 && eligible.Count > 0; card++)
            {
                List<Choice> pool;
                if (card == 1 && attack.WeaponCount >= 2)
                {
                    pool = eligible.FindAll(c => attack.HasSynergyPartnerFor(c.WeaponKind, c.Build));
                    if (pool.Count == 0) pool = eligible.FindAll(c => c.WeaponKind == attack.CurrentClass);
                }
                else
                {
                    pool = card < 2 ? eligible.FindAll(c => c.WeaponKind == attack.CurrentClass) : new List<Choice>(eligible);
                }
                if (pool.Count == 0) pool = new List<Choice>(eligible);
                if (reroll)
                {
                    var fresh = pool.FindAll(c => !previousChoices.Exists(p => SameChoice(c, p)));
                    if (fresh.Count > 0) pool = fresh;
                }
                else if (lastSkippedAcquisitions.Count > 0)
                {
                    var fresh = pool.FindAll(c => !lastSkippedAcquisitions.Exists(p => SameChoice(c, p)));
                    if (fresh.Count == 0) fresh = eligible.FindAll(c => !lastSkippedAcquisitions.Exists(p => SameChoice(c, p)));
                    if (fresh.Count > 0) pool = fresh;
                }
                var selected = pool[Random.Range(0, pool.Count)]; choices.Add(selected);
                eligible.RemoveAll(c => SameChoice(c, selected));
            }
            if (choices.Count > 0) { lastSkippedAcquisitions.Clear(); return; }
            category = UpgradeCategory.WeaponUpgrade;
        }
        if (commonScreen)
        {
            foreach (var kind in new[] { Upgrade.Attack, Upgrade.AttackSpeed, Upgrade.Size,
                Upgrade.Health, Upgrade.Move, Upgrade.ExperienceBonus })
                eligible.Add(new Choice(kind));

            if (RewardPower == 1 && !GetComponent<RiftGamble>().Owned && Random.value < .15f)
                choices.Add(new Choice(Upgrade.Gamble));
            if (health.CurrentHealth < health.MaxHealth) eligible.Add(new Choice(Upgrade.Heal));
            if (attack.Skills != null) eligible.Add(new Choice(Upgrade.SkillCharge));
        }
        else
        {
            var localCandidates = new[] { Upgrade.Attack, Upgrade.AttackSpeed, Upgrade.Caliber, Upgrade.Spread, Upgrade.Size, Upgrade.ProjectileSpeed, Upgrade.Thrust };
            for (int slot = 0; slot < attack.WeaponCount; slot++)
            {
                var weapon = attack.WeaponAt(slot);
                for (int k = 0; k < localCandidates.Length; k++)
                {
                    var upgradeKind = localCandidates[k];
                    if (WeaponUpgradeRule.Allows(weapon, ToStatKind(upgradeKind)))
                        eligible.Add(new Choice(upgradeKind, slot));
                }
                if (RewardPower == 1 && attack.EvolutionFor(slot) != null) eligible.Add(new Choice(Upgrade.Evolve, slot));
            }
            if (PassiveWeaponSystem.Active != null && PassiveWeaponSystem.Active.HasPassive && !PassiveWeaponSystem.Active.IsMaxLevel)
                eligible.Add(new Choice(Upgrade.UpgradePassive, -1));
            if (RewardPower == 1 && attack.CanAwakenBasicMastery)
                choices.Add(new Choice(Upgrade.BasicMastery, -1));
            if (RewardPower == 1 && attack.AvailableTranscendenceName() != null && choices.Count < 3)
                choices.Add(new Choice(Upgrade.Transcend, -1));
            var evolutions = eligible.FindAll(c => c.Kind == Upgrade.Evolve);
            bool forceEvo = !attack.HasAllTranscendentComponents() || Random.value < 0.35f;
            if (evolutions.Count > 0 && choices.Count < 3)
            {
                if (forceEvo) choices.Add(evolutions[Random.Range(0, evolutions.Count)]);
                eligible.RemoveAll(c => c.Kind == Upgrade.Evolve);
            }
        }
        if (reroll)
        {
            var fresh = eligible.FindAll(c => !previousChoices.Exists(p => SameChoice(c, p)));
            if (fresh.Count >= 3 - choices.Count) { eligible.Clear(); eligible.AddRange(fresh); }
        }
        while (choices.Count < 3 && eligible.Count > 0)
        {
            int index = Random.Range(0, eligible.Count); choices.Add(eligible[index]); eligible.RemoveAt(index);
        }
        if (choices.Count == 0) choices.Add(new Choice(Upgrade.Continue));
    }

    private void RollChoices(bool reroll = false)
    {
        replacementMode = false;
        cachedReplacementChoices.Clear();
        if (replaceConfirmPanel != null) replaceConfirmPanel.SetActive(false);
        BuildChoices(reroll);
        DisplayCurrentChoices();
    }

    private void DisplayCurrentChoices()
    {
        heading.text = (attack.CurrentClass == SurvivorClassKind.Monk ? (commonScreen ? "무투가 · 신체 단련" : "무투가 · 무술 수련 (4종 Lv.12 → 극의 개방)") : replacementMode ? "장착 무기 교체 · 신규 무기 선택" : commonScreen ? "공통 능력치 강화" : category == UpgradeCategory.WeaponAcquisition ? (attack.IsPassiveSlotReady ? "4번 슬롯 전용 · 패시브 무기 획득" : "신규 무기 획득") : "개별 무기 강화") +
            "\n<size=18>" + experience.CurrentReward.Source + (RewardPower > 1 ? " · 강화량 " + RewardPower + "배" : "") + " · 남은 선택 " + experience.PendingUpgrades + "회 · 1 / 2 / 3</size>";
        for (int i = 0; i < buttons.Length; i++)
        {
            bool visible = i < choices.Count;
            buttons[i].gameObject.SetActive(visible); buttons[i].interactable = visible;
            if (visible)
            {
                cardLabels[i].text = CardText(choices[i], i + 1);
                buttons[i].targetGraphic.color = choices[i].Kind == Upgrade.Gamble ? SurvivorUITheme.CardGamble
                    : (choices[i].Kind == Upgrade.Evolve || choices[i].Kind == Upgrade.Transcend || choices[i].Kind == Upgrade.BasicMastery || choices[i].Kind == Upgrade.MonkArt) ? SurvivorUITheme.CardEvolve
                    : (choices[i].Kind == Upgrade.AcquirePassive && PassiveWeaponSystem.IsRare((PassiveWeaponKind)choices[i].Build)) ? SurvivorUITheme.CardEvolve
                    : (choices[i].Kind == Upgrade.Acquire || choices[i].Kind == Upgrade.AcquirePassive || choices[i].Kind == Upgrade.UpgradePassive) ? SurvivorUITheme.CardAcquire
                    : choices[i].Slot >= 0 ? SurvivorUITheme.CardWeapon : SurvivorUITheme.CardCommon;
            }
        }
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        RefreshOwnedLabel();
        skipButton.gameObject.SetActive(!replacementMode && category == UpgradeCategory.WeaponAcquisition);
        bool showReplace = replacementMode || (RewardPower == 1 && attack.CanOfferReplacement);
        replaceButton.gameObject.SetActive(showReplace);
        replaceLabel.text = replacementMode ? "교체 취소 · 원래 강화로" : $"무기 교체 ({attack.ReplacementsRemaining}회)";
        rerollLabel.text = "다시 뽑기  " + rerolls.Remaining + " / 2";
        rerollButton.interactable = !replacementMode && rerolls.Remaining > 0;
    }

    private string NameOf(Upgrade item)
    {
        switch (item)
        {
            case Upgrade.ProjectileSpeed: return "발사체 속도";
            case Upgrade.Attack: return "공격력";
            case Upgrade.AttackSpeed: return "공격 속도";
            case Upgrade.Caliber: return "무기 특성";
            case Upgrade.Spread: return "추가 공격 횟수";
            case Upgrade.Size: return "공격 크기";
            case Upgrade.Thrust: return "직선 찌르기";
            case Upgrade.Rank: return "무기 숙련";
            case Upgrade.Health: return "최대 체력";
            case Upgrade.Heal: return "체력 회복";
            case Upgrade.Move: return "이동 속도";
            case Upgrade.Gamble: return "균열의 도박";
            case Upgrade.ExperienceBonus: return "성장 가속";
            case Upgrade.SkillCharge: return "스킬 충전";
            default: return "계속하기";
        }
    }

    private string WeaponUpgradeName(EquippedWeapon w, Upgrade item)
        => WeaponUpgradeRule.UpgradeTitle(w, ToStatKind(item));

    private string CardText(Choice item, int number)
    {
        var w = attack.WeaponAt(item.Slot); int power = RewardPower;
        if (item.Kind == Upgrade.MonkArt && MonkMartialArts.Active != null)
        {
            var m = MonkMartialArts.Active;
            var art = (MonkArtKind)item.Build;
            int curLv = m.LevelOf(art);
            int nextLv = Mathf.Min(MonkMartialArts.MaxArtLevel, curLv + power);
            string tag = curLv == 0 ? "<color=#7FFFA0>[신규 무술 해금]</color>" : nextLv >= MonkMartialArts.MaxArtLevel ? "<color=#FFD27D>[★ 만렙 도달 · 극의 개방 조건 달성!]</color>" : "<color=#FFB347>[무투가 무술 수련]</color>";
            return "<b>" + number + ". " + m.NameOf(art) + "</b>\n" + tag + "\nLv." + curLv + " → <color=#7FFFA0><b>Lv." + nextLv + "</b></color> / " + MonkMartialArts.MaxArtLevel +
                "  (극의 " + m.MaxedArtCount + "/4)\n\n" + m.UpgradePreview(art, power);
        }
        if (item.Kind == Upgrade.BasicMastery)
        {
            return "<b>" + number + ". ★★★ 초심의 극의</b>\n<color=#FFD27D>[히든 각성 · 기본 무기 4종 Lv.10 돌파]</color>\n\n" +
                "<color=#7FFFA0>기본 무기 4종 동시 폭주: 피해 +7,500 · 연사 대폭 가속 · 투사체 +2 · 크기 +45%p</color>\n" +
                "이후 개별 무기 강화 시 4종 무기 전체에 2배 동시 적용\n<color=#FFB86C>※ 각성 후 진화·초월·교체 불가</color>";
        }
        if (item.Kind == Upgrade.Transcend)
        {
            string tName = attack.AvailableTranscendenceName() ?? "초월 무기";
            string tEff = EvolutionCodex.EffectSummary(tName);
            if (tName == PlayerAutoAttack.GenesisWeaponName)
            {
                return "<b>" + number + ". ★★★ " + tName + "</b>\n<color=#FFE89E>[히든 창세 각성 · 4직업 시작 무기 Lv.12]</color>\n\n" +
                    $"<color=#7FFFA0>고유 효과: {tEff}</color>\n피해 +11,000 · 최속 연사 · 보스 +75% · 빈 슬롯 3칸 재개방\n<color=#FFD27D>각성 후 빈 슬롯에 추가 무기·진화 자유 세팅 가능</color>";
            }
            return "<b>" + number + ". ★★★ " + tName + "</b>\n<color=#FFD27D>[4→1 직업 극의 · 초월 합체]</color>\n\n" +
                $"<color=#7FFFA0>고유 효과: {tEff}</color>\n피해 +2,200 · 공속·크기 극대화 · 빈 슬롯 3칸 생성\n초월 후에도 빈 슬롯에 자유롭게 무기·진화 조합 가능";
        }
        if (item.Kind == Upgrade.Evolve)
        {
            string evoName = attack.EvolutionFor(item.Slot);
            string partner = attack.EvolutionPartnerName(item.Slot);
            string pairLine = !string.IsNullOrEmpty(partner) && w != null ? $"합체: {w.Name} + {partner} → 1칸 통합\n" : "";
            string eff = EvolutionCodex.EffectSummary(evoName);
            return "<b>" + number + ". " + evoName + ElementalResonance.BadgeOfName(evoName) + "</b>\n<color=#7FFFA0>[1+1 합체 · 시너지 진화]</color>\n\n" + pairLine +
                $"<color=#FFD27D>고유 효과: {eff}</color>\n피해 +600 · 공격 간격 대폭 감소 · 크기 +35%p\n빈 슬롯 1칸 생성 · <color=#FFB86C>※ 진화 시 4종 초월 불가</color>";
        }
        if (item.Kind == Upgrade.AcquirePassive)
        {
            var pk = (PassiveWeaponKind)item.Build;
            string rarity = PassiveWeaponSystem.IsRare(pk) ? "<color=#FFD27D>[희귀 패시브 무기 · 최대 Lv.5]</color>" : "<color=#7FFFA0>[패시브 무기 · 최대 Lv.5]</color>";
            return "<b>" + number + ". " + PassiveWeaponSystem.NameOf(pk) + "</b>\n" + rarity + "\n\n" + PassiveWeaponSystem.SummaryOf(pk, 1) + "\n\n4번 슬롯 전용 보조 병기";
        }
        if (item.Kind == Upgrade.UpgradePassive && PassiveWeaponSystem.Active != null && PassiveWeaponSystem.Active.HasPassive)
        {
            var pk = PassiveWeaponSystem.Active.CurrentKind;
            int lv = PassiveWeaponSystem.Active.Level;
            return "<b>" + number + ". " + PassiveWeaponSystem.NameOf(pk) + " 강화</b>\n<color=#7FFFA0>[패시브 무기 강화 · Lv." + lv + " → " + (lv + 1) + (lv + 1 >= PassiveWeaponSystem.MaxLevel ? " MAX" : "") + "]</color>\n\n" + PassiveWeaponSystem.SummaryOf(pk, lv + 1);
        }
        if (item.Kind == Upgrade.Acquire)
        {
            var build = WeaponDatabase.Get(item.WeaponKind, item.Build);
            string tag = replacementMode ? "무기 교체 후보 · 강화 50% 계승" : SurvivorClassDefinition.ClassName(item.WeaponKind) + " 무기 · 신규 획득";
            string crossHint = item.WeaponKind == attack.CurrentClass ? "\n<color=#7FFFA0>★ 고유 무기: 피해 +15% · R 스킬 적용</color>" : "\n<color=#FFB86C>※ 타 직업 무기: +15%·R 스킬 제외</color>";
            return "<b>" + number + ". " + build.Name + ElementalResonance.BadgeOfName(build.Name) + "</b>\n<color=#FFD27D>[" + tag + "]</color>\n\n" + build.Description +
                (replacementMode ? "\n\n선택 후 교체할 슬롯 지정 (기본 무기 포함)" : "\n\n기존 무기 유지 · 공통 강화 계승") + crossHint;
        }

        bool local = item.Slot >= 0 && w != null;
        bool masteryBoost = local && attack.IsBasicMasteryAwakened;
        if (masteryBoost) power *= 2;
        var common = attack.CommonUpgrades;
        var rep = attack.WeaponAt(Mathf.Max(0, attack.RepresentativeSlot));
        string detail;
        switch (item.Kind)
        {
            case Upgrade.Attack:
                if (local)
                {
                    int step = WeaponUpgradeRule.IndividualAttackSteps(w) * power;
                    detail = "공격력\n" + Arrow(CombatNumbers.Format(w.Damage), CombatNumbers.Format(w.DamageAfterUpgrade(step)));
                }
                else
                {
                    int curBonus = CombatNumbers.FromLegacy(common.Damage);
                    int nextBonus = CombatNumbers.FromLegacy(common.Damage + power);
                    string repLine = rep != null ? "\n(" + rep.Name + " " + Arrow(CombatNumbers.Format(rep.Damage), CombatNumbers.Format(rep.DamageAfterUpgrade(power))) + ")" : "";
                    detail = "전체 공격력 보너스\n" + Arrow("+" + CombatNumbers.Format(curBonus), "+" + CombatNumbers.Format(nextBonus)) + repLine;
                }
                break;
            case Upgrade.AttackSpeed:
                if (local)
                {
                    detail = "공격 간격\n" + Arrow(w.Interval.ToString("0.000") + "초", w.IntervalAfterSpeed(.25f, power).ToString("0.000") + "초");
                }
                else
                {
                    float curPct = common.SpeedPower * 100f;
                    float addPct = power * (.15f / .85f) * 100f;
                    string repLine = rep != null ? "\n(" + rep.Name + " " + Arrow(rep.Interval.ToString("0.000") + "초", rep.IntervalAfterSpeed(.15f, power).ToString("0.000") + "초") + ")" : "";
                    detail = "전체 공속 보너스\n" + Arrow("+" + curPct.ToString("0.#") + "%", "+" + (curPct + addPct).ToString("0.#") + "%") + repLine;
                }
                break;
            case Upgrade.Spread:
                int count = w.AttackType == WeaponAttackType.ChainLightning ? w.ChainTargets : w.Kind == SurvivorClassKind.Knight ? 1 + w.Spread : w.Projectiles;
                string unit = w.AttackType == WeaponAttackType.ChainLightning ? "명" : w.Kind == SurvivorClassKind.Knight ? "회" : "발";
                detail = (w.AttackType == WeaponAttackType.ChainLightning ? "연쇄 공격 횟수" : w.Kind == SurvivorClassKind.Knight ? (w.Choice == 3 ? "연속 찌르기" : "연속 베기") : "발사 수") +
                    "\n" + Arrow(count + unit, (count + power) + unit);
                break;
            case Upgrade.Size:
                if (local && w.AttackType == WeaponAttackType.ChainLightning)
                    detail = "연쇄 거리\n" + Arrow(w.ChainRange.ToString("0.00"), (3f * w.SizeAfterLocal(power)).ToString("0.00"));
                else if (local && w.Kind == SurvivorClassKind.Knight)
                    detail = "공격 범위\n" + Arrow(w.MeleeReach.ToString("0.00"), w.MeleeReachAfterLocalSize(power).ToString("0.00"));
                else if (local)
                    detail = "공격 크기\n" + Arrow((w.Size * 100f).ToString("0") + "%", (w.SizeAfterLocal(power) * 100f).ToString("0") + "%");
                else
                    detail = "전체 공격 크기\n" + Arrow("+" + (common.Size * 10) + "%", "+" + ((common.Size + power) * 10) + "%");
                break;
            case Upgrade.ProjectileSpeed:
                if (local)
                    detail = "투사체 속도\n" + Arrow(attack.TravelSpeed(w).ToString("0.0"), attack.TravelSpeedAfterBonus(w, .25f * power).ToString("0.0"));
                else
                {
                    float curSpd = common.ProjectileSpeedBonus * 100f;
                    detail = "전체 투사체 속도\n" + Arrow("+" + curSpd.ToString("0") + "%", "+" + (curSpd + 15f * power).ToString("0") + "%");
                }
                break;
            case Upgrade.Caliber:
                if (w.AttackType == WeaponAttackType.PoisonArrow)
                    detail = "중독 틱 피해 " + Arrow(w.PoisonDamage.ToString(), w.PoisonDamageAfterCaliber(power).ToString()) +
                        "\n지속시간 " + Arrow(w.PoisonDuration.ToString("0.0") + "초", w.PoisonDurationAfterCaliber(power).ToString("0.0") + "초") +
                        "\n관통 " + Arrow(w.Piercing + "명", (w.Piercing + power) + "명");
                else if (w.AttackType == WeaponAttackType.Rocket || w.Kind == SurvivorClassKind.Mage)
                    detail = "폭발 반경\n" + Arrow(w.Blast.ToString("0.00"), w.BlastAfterCaliber(power).ToString("0.00"));
                else if (w.Kind == SurvivorClassKind.Archer)
                    detail = "관통 횟수\n" + Arrow(w.Piercing + "명", (w.Piercing + power) + "명");
                else if (w.Kind == SurvivorClassKind.Knight)
                    detail = "공격력 " + Arrow(CombatNumbers.Format(w.Damage), CombatNumbers.Format(w.DamageAfterUpgrade(power))) +
                        "\n베기 각도 " + Arrow(((w.SwordStyle == 1 ? 90 : 110) + w.Caliber * 10) + "°", ((w.SwordStyle == 1 ? 90 : 110) + (w.Caliber + power) * 10) + "°");
                else
                    detail = "공격력 " + Arrow(CombatNumbers.Format(w.Damage), CombatNumbers.Format(w.DamageAfterUpgrade(power))) +
                        "\n탄두 단계 " + Arrow(w.Caliber.ToString(), (w.Caliber + power).ToString());
                break;
            case Upgrade.Thrust:
                float curMul = 1.5f + .25f * w.ThrustLevel;
                float nextMul = 1.5f + .25f * (w.ThrustLevel + power);
                float curReach = w.MeleeReach * (1.6f + .2f * w.ThrustLevel);
                float nextReach = w.MeleeReach * (1.6f + .2f * (w.ThrustLevel + power));
                detail = "3타 찌르기 배율 " + Arrow("×" + curMul.ToString("0.00"), "×" + nextMul.ToString("0.00")) +
                    "\n찌르기 사거리 " + Arrow(curReach.ToString("0.0"), nextReach.ToString("0.0"));
                break;
            case Upgrade.Health:
                detail = "최대 체력 " + Arrow(health.MaxHealth.ToString(), (health.MaxHealth + power).ToString()) +
                    "\n현재 체력 " + Arrow(health.CurrentHealth.ToString(), (health.CurrentHealth + power).ToString());
                break;
            case Upgrade.Heal:
                int healed = Mathf.Min(health.MaxHealth, health.CurrentHealth + 2 * power);
                detail = "현재 체력\n" + Arrow(health.CurrentHealth.ToString(), healed.ToString()) + " / " + health.MaxHealth;
                break;
            case Upgrade.Move:
                detail = "이동 속도\n" + Arrow(movement.BaseMoveSpeed.ToString("0.00"), (movement.BaseMoveSpeed + .35f * power * RiftGamble.MoveScale).ToString("0.00"));
                break;
            case Upgrade.Gamble: detail = "다음 웨이브부터 자동 발동"; break;
            case Upgrade.ExperienceBonus:
                int curXp = 100 + experience.ExperienceBonusPercent;
                detail = "경험치 획득량\n" + Arrow(curXp + "%", (curXp + 6 * power) + "%");
                break;
            case Upgrade.SkillCharge:
                int curCharge = Mathf.RoundToInt(attack.Skills.ChargeMultiplier * 100f);
                int nextCharge = Mathf.RoundToInt((attack.Skills.ChargeMultiplier + .15f * power) * 100f);
                detail = "스킬 충전 효율\n" + Arrow(curCharge + "%", nextCharge + "%");
                break;
            default: detail = "전투 계속"; break;
        }
        if (item.Kind == Upgrade.Gamble)
            return "<b>" + number + ". 균열의 도박</b>\n<color=#C9A4FF>[희귀 · 한 번만 획득]</color>\n\n다음 웨이브부터 매번 추첨\n대성공 10% / 일반 80% / 대실패 10%\n\n<color=#F3A49C>선택 후 이번 게임 끝까지 유지</color>";
        string title = local ? w.Name + "\n<color=#FFD27D>" + WeaponUpgradeName(w, item.Kind) + "</color>" : NameOf(item.Kind);
        int level = CurrentLevel(item);
        string badge = masteryBoost ? "<color=#FFD27D>[초심의 극의 · 4종 ×2 동시 강화]</color>" : local ? "<color=#91C9FF>[개별 무기 강화]</color>" : "<color=#8EE8D8>[공통 능력치 강화]</color>";
        int rankAdd = RewardPower;
        return "<b>" + number + ". " + title + "</b>\n" + badge + "\nLv." + level + " → " + (level + rankAdd) +
            (rankAdd > 1 ? " · <color=#FFD27D>" + rankAdd + "배 보상</color>" : "") + "\n\n" + detail;
    }

    private void Choose(int index)
    {
        var gm = GameManager.Instance;
        if (selecting || lastChooseFrame == Time.frameCount || !initialized || !modal.activeSelf || gm == null || gm.IsGameOver ||
            gm.IsPaused || gm.IsChoosingClass || !gm.IsChoosingUpgrade || index < 0 || index >= choices.Count || experience.PendingUpgrades <= 0) return;

        if (replacementMode)
        {
            OpenReplaceConfirm(choices[index]);
            return;
        }

        selecting = true; lastChooseFrame = Time.frameCount;
        foreach (var button in buttons) button.interactable = false;
        StartCoroutine(FinishChooseWithFeedback(index));
    }

    private System.Collections.IEnumerator FinishChooseWithFeedback(int index)
    {
        var origColors = new Color[buttons.Length];
        for (int i = 0; i < buttons.Length; i++)
            if (buttons[i] != null && buttons[i].targetGraphic != null)
                origColors[i] = buttons[i].targetGraphic.color;

        const float duration = 0.18f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duration);
            float scale = p < 0.35f
                ? Mathf.Lerp(1f, 0.93f, p / 0.35f)
                : Mathf.Lerp(0.93f, 1.05f, (p - 0.35f) / 0.65f);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                var rt = buttons[i].transform;
                var g = buttons[i].targetGraphic;
                if (i == index)
                {
                    rt.localScale = Vector3.one * scale;
                    if (g != null) g.color = Color.Lerp(origColors[i], new Color(1f, 0.92f, 0.56f, 1f), 0.72f);
                }
                else
                {
                    rt.localScale = Vector3.one * 0.97f;
                    if (g != null) g.color = Color.Lerp(origColors[i], new Color(0.08f, 0.08f, 0.10f, 1f), 0.58f);
                }
            }
            yield return null;
        }
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null) continue;
            buttons[i].transform.localScale = Vector3.one;
            if (buttons[i].targetGraphic != null) buttons[i].targetGraphic.color = origColors[i];
        }

        var gm = GameManager.Instance;
        if (gm == null || gm.IsGameOver || index < 0 || index >= choices.Count || experience.PendingUpgrades <= 0)
        {
            selecting = false;
            yield break;
        }
        Choice item = choices[index]; var w = attack.WeaponAt(item.Slot);
        if (item.Kind == Upgrade.Acquire && !attack.AcquireWeapon(item.WeaponKind, item.Build))
        { RollChoices(true); selecting = false; yield break; }
        if (item.Kind == Upgrade.AcquirePassive && (PassiveWeaponSystem.Active == null || !PassiveWeaponSystem.Active.Acquire((PassiveWeaponKind)item.Build)))
        { RollChoices(true); selecting = false; yield break; }
        if (item.Kind == Upgrade.UpgradePassive && (PassiveWeaponSystem.Active == null || !PassiveWeaponSystem.Active.Upgrade()))
        { RollChoices(true); selecting = false; yield break; }

        if (item.Kind == Upgrade.MonkArt)
        {
            if (MonkMartialArts.Active == null || !MonkMartialArts.Active.UpgradeArt((MonkArtKind)item.Build, RewardPower))
            { RollChoices(true); selecting = false; yield break; }
        }
        if (item.Kind == Upgrade.BasicMastery && !attack.AwakenBasicMastery()) { RollChoices(true); selecting = false; yield break; }
        if (item.Kind == Upgrade.Transcend && !attack.TranscendWeapon()) { RollChoices(true); selecting = false; yield break; }
        if (item.Kind == Upgrade.Evolve && !attack.EvolveWeapon(item.Slot)) { RollChoices(true); selecting = false; yield break; }
        int repeat = (item.Kind == Upgrade.MonkArt || item.Kind == Upgrade.Acquire || item.Kind == Upgrade.AcquirePassive || item.Kind == Upgrade.UpgradePassive || item.Kind == Upgrade.Evolve || item.Kind == Upgrade.Transcend || item.Kind == Upgrade.BasicMastery || item.Kind == Upgrade.Gamble) ? 1 : RewardPower;
        for (int step = 0; step < repeat; step++)
        {
            if (item.Slot >= 0 && w != null && item.Kind != Upgrade.Evolve)
            {
                if (attack.IsBasicMasteryAwakened)
                {
                    for (int s = 0; s < attack.WeaponCount; s++)
                    {
                        var tw = attack.WeaponAt(s);
                        if (tw == null) continue;
                        for (int m = 0; m < 2; m++)
                        {
                            switch (item.Kind)
                            {
                                case Upgrade.ProjectileSpeed: tw.AddProjectileSpeed(.25f); break;
                                case Upgrade.Attack: tw.AddDamage(WeaponUpgradeRule.IndividualAttackSteps(tw)); break;
                                case Upgrade.AttackSpeed: tw.ImproveSpeed(.25f); break;
                                case Upgrade.Caliber: tw.AddCaliber(); break;
                                case Upgrade.Spread: tw.AddSpread(); break;
                                case Upgrade.Size: tw.AddSize(); break;
                                case Upgrade.Thrust: tw.AddThrust(); break;
                            }
                        }
                        tw.UpgradeRank();
                    }
                }
                else
                {
                    switch (item.Kind)
                    {
                        case Upgrade.ProjectileSpeed: w.AddProjectileSpeed(.25f); break;
                        case Upgrade.Attack: w.AddDamage(WeaponUpgradeRule.IndividualAttackSteps(w)); break;
                        case Upgrade.AttackSpeed: w.ImproveSpeed(.25f); break;
                        case Upgrade.Caliber: w.AddCaliber(); break;
                        case Upgrade.Spread: w.AddSpread(); break;
                        case Upgrade.Size: w.AddSize(); break;
                        case Upgrade.Thrust: w.AddThrust(); break;
                    }
                    w.UpgradeRank();
                }
            }
            else
            {
                switch (item.Kind)
                {
                    case Upgrade.ProjectileSpeed: attack.AddCommonProjectileSpeed(); break;
                    case Upgrade.Attack: attack.IncreaseAttackDamage(1); break;
                    case Upgrade.AttackSpeed: attack.ImproveAttackSpeed(.15f); break;
                    case Upgrade.Caliber: attack.AddCaliber(); break;
                    case Upgrade.Spread: attack.AddSpread(); break;
                    case Upgrade.Size: attack.IncreaseAttackSize(); break;
                    case Upgrade.Thrust: attack.ImproveThrust(); break;
                    case Upgrade.Rank: attack.ImproveMastery(); break;
                    case Upgrade.Health: health.IncreaseMaxHealth(1); break;
                    case Upgrade.Heal: health.Heal(2); break;
                    case Upgrade.Move: movement.IncreaseMoveSpeed(.35f); break;
                    case Upgrade.Gamble: GetComponent<RiftGamble>().Acquire(); break;
                    case Upgrade.ExperienceBonus: experience.IncreaseExperienceBonus(6); break;
                    case Upgrade.SkillCharge: attack.Skills.ImproveChargeRate(); break;
                }
            }
            if (item.Slot < 0 && item.Kind != Upgrade.Acquire && item.Kind != Upgrade.AcquirePassive && item.Kind != Upgrade.UpgradePassive && item.Kind != Upgrade.Transcend && item.Kind != Upgrade.BasicMastery && item.Kind != Upgrade.Heal && item.Kind != Upgrade.Continue) levels[(int)item.Kind]++;
        }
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

    private void RefreshExperienceUI() { }

    private void RefreshOwnedLabel()
    {
        ownedWeapons.Refresh(attack);
        statsLabel.text = CombatStatsSummary.Character(gameObject);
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

    private TMP_Text MakeText(RectTransform rect, int size, TextAlignmentOptions alignment, int minSize = 14)
    {
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = uiFont; label.fontSize = size; SurvivorUITheme.ApplyTextShadow(label);
        label.alignment = alignment; label.raycastTarget = false;
        label.enableAutoSizing = true; label.fontSizeMin = minSize; label.fontSizeMax = size;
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

        var overlay = MakeRect("Level Up Panel", canvasRoot.transform, Vector2.zero, Vector2.one);
        modal = overlay.gameObject;
        MakeImage(overlay, SurvivorUITheme.Backdrop, true);
        heading = MakeText(MakeRect("Heading", overlay, new Vector2(0.31f, 0.875f),
            new Vector2(0.98f, 0.96f)), 32, TextAlignmentOptions.Center, 16);
        for (int i = 0; i < 3; i++)
        {
            float left = 0.315f + i * 0.225f;
            var card = MakeRect("Upgrade Card " + (i + 1), overlay,
                new Vector2(left, 0.45f), new Vector2(left + 0.215f, 0.79f));
            var background = MakeImage(card, SurvivorUITheme.CardCommon, true); SurvivorUITheme.ApplyCard(background, SurvivorUITheme.CardCommon);
            var button = card.gameObject.AddComponent<Button>();
            buttons[i] = button; button.targetGraphic = background;
            var navigation = button.navigation; navigation.mode = Navigation.Mode.None; button.navigation = navigation;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.75f, 1f, 1f);
            colors.pressedColor = new Color(0.55f, 0.82f, 0.92f);
            button.colors = colors;
            int captured = i;
            button.onClick.AddListener(() => Choose(captured));
            cardLabels[i] = MakeText(MakeRect("Text", card, new Vector2(0.06f, 0.05f),
                new Vector2(0.94f, 0.95f)), 21, TextAlignmentOptions.MidlineLeft, 11);
        }

        var rerollRect = MakeRect("Reroll Choices", overlay, new Vector2(.74f, .80f), new Vector2(.98f, .865f));
        var rerollImage = MakeImage(rerollRect, SurvivorUITheme.ButtonIron, true); SurvivorUITheme.ApplyButton(rerollImage, SurvivorUITheme.ButtonIron);
        rerollButton = rerollRect.gameObject.AddComponent<Button>(); rerollButton.targetGraphic = rerollImage;
        var rerollNavigation = rerollButton.navigation; rerollNavigation.mode = Navigation.Mode.None; rerollButton.navigation = rerollNavigation;
        rerollButton.onClick.AddListener(RerollChoices);
        rerollLabel = MakeText(MakeRect("Label", rerollRect, new Vector2(.03f, .05f), new Vector2(.97f, .95f)), 18, TextAlignmentOptions.Center, 14);

        var skipRect = MakeRect("Skip Acquisition", overlay, new Vector2(.315f, .80f), new Vector2(.57f, .865f));
        var skipImage = MakeImage(skipRect, SurvivorUITheme.ButtonIron, true); SurvivorUITheme.ApplyButton(skipImage, SurvivorUITheme.ButtonIron);
        skipButton = skipRect.gameObject.AddComponent<Button>(); skipButton.targetGraphic = skipImage;
        var skipNav = skipButton.navigation; skipNav.mode = Navigation.Mode.None; skipButton.navigation = skipNav;
        skipButton.onClick.AddListener(SkipAcquisition);
        MakeText(MakeRect("Label", skipRect, new Vector2(.03f, .05f), new Vector2(.97f, .95f)), 17, TextAlignmentOptions.Center, 13).text = "무기 건너뛰기";

        var replaceRect = MakeRect("Replace Weapon", overlay, new Vector2(.315f, .80f), new Vector2(.57f, .865f));
        var replaceImage = MakeImage(replaceRect, SurvivorUITheme.ButtonGold, true); SurvivorUITheme.ApplyButton(replaceImage, SurvivorUITheme.ButtonGold);
        replaceButton = replaceRect.gameObject.AddComponent<Button>(); replaceButton.targetGraphic = replaceImage;
        var repNav = replaceButton.navigation; repNav.mode = Navigation.Mode.None; replaceButton.navigation = repNav;
        replaceButton.onClick.AddListener(ToggleReplacementMode);
        replaceLabel = MakeText(MakeRect("Label", replaceRect, new Vector2(.03f, .05f), new Vector2(.97f, .95f)), 17, TextAlignmentOptions.Center, 13);
        replaceButton.gameObject.SetActive(false);

        var codexRect = MakeRect("Codex Button", overlay, new Vector2(.58f, .80f), new Vector2(.73f, .865f));
        var codexImage = MakeImage(codexRect, SurvivorUITheme.ButtonIron, true); SurvivorUITheme.ApplyButton(codexImage, SurvivorUITheme.ButtonIron);
        var codexBtn = codexRect.gameObject.AddComponent<Button>(); codexBtn.targetGraphic = codexImage;
        var codexNav = codexBtn.navigation; codexNav.mode = Navigation.Mode.None; codexBtn.navigation = codexNav;
        codexBtn.onClick.AddListener(OpenCodexOverlay);
        MakeText(MakeRect("Label", codexRect, new Vector2(.03f, .05f), new Vector2(.97f, .95f)), 17, TextAlignmentOptions.Center, 13).text = "통합 도감";

        ownedWeapons = new WeaponStatsGrid(overlay, uiFont, new Vector2(.315f, .025f), new Vector2(.98f, .435f));
        var statsPanel = MakeRect("Current Character Stats", overlay, new Vector2(.02f, .06f), new Vector2(.29f, .94f));
        SurvivorUITheme.ApplyPanel(MakeImage(statsPanel, SurvivorUITheme.StonePanel), SurvivorUITheme.StonePanel);
        statsLabel = MakeText(MakeRect("Stats", statsPanel, new Vector2(.06f, .04f), new Vector2(.94f, .96f)), 20, TextAlignmentOptions.TopLeft, 13);

        BuildReplaceConfirmPanel(overlay);
        BuildCodexOverlayPanel(overlay);
        MobileSafeArea.Attach(canvas);
        modal.SetActive(false);
    }

    private void BuildReplaceConfirmPanel(RectTransform parent)
    {
        var backdrop = MakeRect("Replace Confirm Backdrop", parent, Vector2.zero, Vector2.one);
        replaceConfirmPanel = backdrop.gameObject;
        MakeImage(backdrop, new Color(0f, 0f, 0f, .82f), true);
        var border = MakeRect("Replace Confirm Border", backdrop, new Vector2(.175f, .135f), new Vector2(.825f, .865f));
        MakeImage(border, new Color(.62f, .51f, .30f, 1f), false);
        var panel = MakeRect("Replace Confirm Panel", backdrop, new Vector2(.18f, .14f), new Vector2(.82f, .86f));
        SurvivorUITheme.ApplyPanel(MakeImage(panel, SurvivorUITheme.StonePanel, true), SurvivorUITheme.StonePanel);
        replaceCompareText = MakeText(MakeRect("Compare", panel, new Vector2(.05f, .56f), new Vector2(.95f, .94f)), 21, TextAlignmentOptions.TopLeft, 14);
        for (int i = 0; i < PlayerAutoAttack.MaxWeapons; i++)
        {
            float left = .05f + i * .23f;
            var slotRect = MakeRect("Replace Slot " + (i + 1), panel, new Vector2(left, .24f), new Vector2(left + .215f, .52f));
            var img = MakeImage(slotRect, new Color(.14f, .19f, .24f), true);
            var btn = slotRect.gameObject.AddComponent<Button>(); btn.targetGraphic = img;
            var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav;
            int idx = i;
            btn.onClick.AddListener(() => { if (attack.CanReplaceSlot(idx)) { pendingReplaceSlot = idx; RefreshReplaceConfirmUI(); } });
            replaceSlotButtons[i] = btn;
            replaceSlotLabels[i] = MakeText(MakeRect("Label", slotRect, new Vector2(.06f, .06f), new Vector2(.94f, .94f)), 17, TextAlignmentOptions.Center, 13);
        }
        var okRect = MakeRect("Confirm Replace", panel, new Vector2(.52f, .06f), new Vector2(.92f, .18f));
        var okImg = MakeImage(okRect, SurvivorUITheme.ButtonGreen, true); SurvivorUITheme.ApplyButton(okImg, SurvivorUITheme.ButtonGreen);
        replaceConfirmButton = okRect.gameObject.AddComponent<Button>(); replaceConfirmButton.targetGraphic = okImg;
        replaceConfirmButton.onClick.AddListener(ConfirmReplacement);
        MakeText(MakeRect("Label", okRect, Vector2.zero, Vector2.one), 20, TextAlignmentOptions.Center, 15).text = "교체 확정";

        var cancelRect = MakeRect("Cancel Replace", panel, new Vector2(.08f, .06f), new Vector2(.48f, .18f));
        var cancelImg = MakeImage(cancelRect, SurvivorUITheme.ButtonCrimson, true); SurvivorUITheme.ApplyButton(cancelImg, SurvivorUITheme.ButtonCrimson);
        var cancelBtn = cancelRect.gameObject.AddComponent<Button>(); cancelBtn.targetGraphic = cancelImg;
        cancelBtn.onClick.AddListener(() => replaceConfirmPanel.SetActive(false));
        MakeText(MakeRect("Label", cancelRect, Vector2.zero, Vector2.one), 20, TextAlignmentOptions.Center, 15).text = "취소";

        replaceConfirmPanel.SetActive(false);
    }

    private void BuildCodexOverlayPanel(RectTransform parent)
    {
        var backdrop = MakeRect("LevelUp Codex Backdrop", parent, Vector2.zero, Vector2.one);
        codexOverlayPanel = backdrop.gameObject;
        MakeImage(backdrop, new Color(0f, 0f, 0f, .86f), true);
        var border = MakeRect("Codex Border", backdrop, new Vector2(.035f, .075f), new Vector2(.965f, .925f));
        MakeImage(border, new Color(.62f, .51f, .30f, 1f), false);
        var panel = MakeRect("Codex Panel", backdrop, new Vector2(.04f, .08f), new Vector2(.96f, .92f));
        SurvivorUITheme.ApplyPanel(MakeImage(panel, SurvivorUITheme.StonePanel, true), SurvivorUITheme.StonePanel);
        codexContentRoot = MakeRect("Codex Body", panel, new Vector2(.01f, .13f), new Vector2(.99f, .98f));

        var closeRect = MakeRect("Close Codex", panel, new Vector2(.39f, .025f), new Vector2(.61f, .11f));
        var closeImg = MakeImage(closeRect, SurvivorUITheme.ButtonIron, true); SurvivorUITheme.ApplyButton(closeImg, SurvivorUITheme.ButtonIron);
        var closeBtn = closeRect.gameObject.AddComponent<Button>(); closeBtn.targetGraphic = closeImg;
        var closeNav = closeBtn.navigation; closeNav.mode = Navigation.Mode.None; closeBtn.navigation = closeNav;
        closeBtn.onClick.AddListener(() => codexOverlayPanel.SetActive(false));
        MakeText(MakeRect("Label", closeRect, Vector2.zero, Vector2.one), 20, TextAlignmentOptions.Center, 15).text = "닫기";

        codexOverlayPanel.SetActive(false);
    }

    private void OpenCodexOverlay()
    {
        if (codexOverlayPanel == null) return;
        if (codexContentRoot != null) EvolutionCodex.BuildTabbedCodexUI(codexContentRoot, uiFont, 0);
        codexOverlayPanel.transform.SetAsLastSibling();
        codexOverlayPanel.SetActive(true);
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
