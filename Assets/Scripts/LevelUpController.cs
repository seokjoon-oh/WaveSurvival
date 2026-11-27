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

    private enum Upgrade { Attack, AttackSpeed, Caliber, Spread, Size, Thrust, Rank, Acquire, Health, Heal, Move, Shield, ExperienceBonus, SkillCharge, Continue, Evolve, CriticalChance, CriticalDamage, ProjectileSpeed }
    private struct Choice
    {
        public Upgrade Kind;
        public int Slot, Build;
        public SurvivorClassKind WeaponKind;
        public Choice(Upgrade kind, int slot = -1, int build = 0, SurvivorClassKind weaponKind = SurvivorClassKind.Gunner) { Kind = kind; Slot = slot; Build = build; WeaponKind = weaponKind; }
    }
    private readonly int[] levels = new int[20]; // Counts for character-common choices only.
    private readonly List<Choice> choices = new List<Choice>(3);
    private readonly List<Choice> eligible = new List<Choice>();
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
    private bool commonScreen;
    private int selectionsOffered, sameScreenCount;
    private bool previousCommon;
    private bool initialized;
    private bool selecting;
    private int RewardPower => experience.CurrentReward.Strength;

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

    private void OnExperienceChanged()
    {
        if (!initialized) return;
        RefreshExperienceUI();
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

    private int CurrentLevel(Choice choice) => choice.Slot >= 0 && attack.WeaponAt(choice.Slot) != null ? attack.WeaponAt(choice.Slot).Rank : levels[(int)choice.Kind];
    public bool IsCommonUpgradeScreen => commonScreen;
    private void RollChoices()
    {
        choices.Clear(); eligible.Clear();
        // Introduce both systems first, then randomly choose ONE category per screen.
        commonScreen = UpgradeScreenSchedule.IsCommon(selectionsOffered,previousCommon,sameScreenCount,Random.value);
        sameScreenCount = selectionsOffered > 0 && commonScreen == previousCommon ? sameScreenCount + 1 : 1;
        previousCommon = commonScreen; selectionsOffered++;
        if (commonScreen)
        {
            foreach(var kind in new[]{Upgrade.Attack,Upgrade.AttackSpeed,Upgrade.Spread,Upgrade.Size,
                Upgrade.CriticalChance,Upgrade.CriticalDamage,Upgrade.Health,Upgrade.Move,Upgrade.Shield,Upgrade.ExperienceBonus})
                eligible.Add(new Choice(kind));
            for(int slot=0;slot<attack.WeaponCount;slot++)
                if(attack.WeaponAt(slot).Kind!=SurvivorClassKind.Knight){eligible.Add(new Choice(Upgrade.ProjectileSpeed));break;}
            if(health.CurrentHealth < health.MaxHealth) eligible.Add(new Choice(Upgrade.Heal));
            if(attack.Skills != null) eligible.Add(new Choice(Upgrade.SkillCharge));
        }
        else
        {
            for(int slot=0;slot<attack.WeaponCount;slot++)
            {
                var weapon=attack.WeaponAt(slot);
                foreach(var kind in new[]{Upgrade.Attack,Upgrade.AttackSpeed,Upgrade.Caliber,Upgrade.Spread,
                    Upgrade.Size,Upgrade.CriticalChance,Upgrade.CriticalDamage}) eligible.Add(new Choice(kind,slot));
                if(weapon.Kind!=SurvivorClassKind.Knight) eligible.Add(new Choice(Upgrade.ProjectileSpeed,slot));
                if(weapon.Kind==SurvivorClassKind.Knight) eligible.Add(new Choice(Upgrade.Thrust,slot));
                if(RewardPower==1 && attack.EvolutionFor(slot)!=null) eligible.Add(new Choice(Upgrade.Evolve,slot));
            }
            if(RewardPower==1) for(int kind=0;kind<4;kind++) for(int build=1;build<=3;build++)
                    if(attack.CanAcquire((SurvivorClassKind)kind,build)) eligible.Add(new Choice(Upgrade.Acquire,-1,build,(SurvivorClassKind)kind));
            var evolutions=eligible.FindAll(c=>c.Kind==Upgrade.Evolve);
            if(evolutions.Count>0){ choices.Add(evolutions[Random.Range(0,evolutions.Count)]); eligible.RemoveAll(c=>c.Kind==Upgrade.Evolve); }
            var acquisitions=eligible.FindAll(c=>c.Kind==Upgrade.Acquire);
            if(acquisitions.Count>0){ choices.Add(acquisitions[Random.Range(0,acquisitions.Count)]); eligible.RemoveAll(c=>c.Kind==Upgrade.Acquire); }
        }
        while(choices.Count<3 && eligible.Count>0)
        {
            int index=Random.Range(0,eligible.Count); choices.Add(eligible[index]); eligible.RemoveAt(index);
        }
        if(choices.Count==0) choices.Add(new Choice(Upgrade.Continue));
        heading.text=(commonScreen ? "비전서 · 공통 능력치 강화" : "무기 강화") +
            "\n<size=18>"+experience.CurrentReward.Source+(RewardPower>1?" · 강화량 "+RewardPower+"배":"")+" · 남은 선택 " + experience.PendingUpgrades + "회 · 1 / 2 / 3</size>";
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
            case Upgrade.ProjectileSpeed: return "발사체 속도";
            case Upgrade.CriticalChance: return "정밀함";
            case Upgrade.CriticalDamage: return "치명적 일격";
            case Upgrade.Attack: return "공격력";
            case Upgrade.AttackSpeed: return "공격 속도";
            case Upgrade.Caliber: return "무기 특성";
            case Upgrade.Spread: return "분산 사격 · 연속 베기";
            case Upgrade.Size: return "공격 크기";
            case Upgrade.Thrust: return "직선 찌르기";
            case Upgrade.Rank: return "무기 숙련";
            case Upgrade.Health: return "최대 체력";
            case Upgrade.Heal: return "체력 회복";
            case Upgrade.Move: return "이동 속도";
            case Upgrade.Shield: return "방패의 서";
            case Upgrade.ExperienceBonus: return "성장 가속";
            case Upgrade.SkillCharge: return "스킬 충전";
            default: return "계속하기";
        }
    }
    private string CardText(Choice item,int number)
    {
        var w=attack.WeaponAt(item.Slot);int power=RewardPower;
        if(item.Kind==Upgrade.Evolve)
            return "<b>"+number+". "+attack.EvolutionFor(item.Slot)+"</b>\n[연계 합성·진화]\n\n피해 +3 · 간격 18% 감소\n크기 +30%p · 추가 발사 +1\n재료 무기와 기존 강화 유지";
        if(item.Kind==Upgrade.Acquire)
        {
            var build=WeaponBuild.Get(item.WeaponKind,item.Build);
            return "<b>"+number+". "+build.name+"</b>\n[새 무기]\n\n"+build.description+"\n\n기존 무기 유지 · 공통 강화 계승";
        }
        bool local=item.Slot>=0&&w!=null;
        string detail;
        switch(item.Kind)
        {
            case Upgrade.Attack: detail=local?"피해 "+w.Damage+" → "+(w.Damage+2*power):"모든 무기 피해 +"+power;break;
            case Upgrade.AttackSpeed: detail=local?"공격 간격\n"+w.Interval.ToString("0.000")+" → "+w.IntervalAfterSpeed(.25f,power).ToString("0.000")+"초":"모든 무기 공속 계수 +"+(power*.15f/.85f*100).ToString("0.#")+"%p";break;
            case Upgrade.Spread: detail="원거리 발사 / 검 연속 베기 +"+power;break;
            case Upgrade.Size: detail="공격 크기 +"+(15*power)+"%p";break;
            case Upgrade.ProjectileSpeed: detail="탄속 계수 +"+((local?25:15)*power)+"%p\n공격 간격과 별도 적용";break;
            case Upgrade.CriticalChance: detail=local?"치명타 "+(w.CriticalChance*100).ToString("0")+"% → "+((w.CriticalChance+.15f*power)*100).ToString("0")+"%":"모든 무기 치명타 +"+(10*power)+"%p\n100% 초과도 추가 단계 적용";break;
            case Upgrade.CriticalDamage: detail="치명타 배율 +"+((local?.30f:.15f)*power).ToString("0.00");break;
            case Upgrade.Caliber: detail=w.Kind==SurvivorClassKind.Archer?"관통 +"+power:w.Kind==SurvivorClassKind.Mage?"기본 폭발 반경 +"+(.35f*power).ToString("0.00"):"피해 +"+power+" · 무기 특성 "+power+"단계";break;
            case Upgrade.Thrust: detail="3타 찌르기 "+power+"단계 강화\n사거리·피해 배율 증가";break;
            case Upgrade.Health: detail="최대 체력·현재 체력 +"+power;break;
            case Upgrade.Heal: detail="현재 체력 최대 "+(2*power)+" 회복";break;
            case Upgrade.Move: detail="이동 속도 +"+(.35f*power).ToString("0.00");break;
            case Upgrade.Shield: detail="보호막 최대치·현재량 +"+power+"\n6초간 피격이 없으면\n1초마다 보호막 1 재생";break;
            case Upgrade.ExperienceBonus: detail="경험치 획득량 +"+(10*power)+"%p";break;
            case Upgrade.SkillCharge: detail="스킬 충전량 +"+(15*power)+"%p";break;
            default: detail="전투 계속";break;
        }
        string title=local?w.Name+" · "+NameOf(item.Kind):NameOf(item.Kind);
        int level=CurrentLevel(item);
        return "<b>"+number+". "+title+"</b>\n"+(local?"[이 무기만 강화]":"[공통 강화]")+"\nLv."+level+" → "+(level+power)+
            (power>1?" · "+power+"배 보상":" · 상한 없음")+"\n\n"+detail;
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
        int repeat=(item.Kind==Upgrade.Acquire||item.Kind==Upgrade.Evolve)?1:RewardPower;
        for(int step=0;step<repeat;step++)
        {
        if(item.Slot>=0 && w!=null && item.Kind!=Upgrade.Evolve)
        {
            switch(item.Kind)
            {
                case Upgrade.ProjectileSpeed: w.AddProjectileSpeed(.25f); break;
                case Upgrade.Attack: w.AddDamage(2); break;
                case Upgrade.AttackSpeed: w.ImproveSpeed(.25f); break;
                case Upgrade.Caliber: w.AddCaliber(); break;
                case Upgrade.Spread: w.AddSpread(); break;
                case Upgrade.Size: w.AddSize(); break;
                case Upgrade.Thrust: w.AddThrust(); break;
                case Upgrade.CriticalChance: w.AddCriticalChance(); break;
                case Upgrade.CriticalDamage: w.AddCriticalDamage(); w.AddCriticalDamage(); break;
            }
            w.UpgradeRank();
        }
        else
        switch (item.Kind)
        {
            case Upgrade.ProjectileSpeed: attack.AddCommonProjectileSpeed(); break;
            case Upgrade.CriticalChance: attack.AddCommonCriticalChance(); break;
            case Upgrade.CriticalDamage: attack.AddCommonCriticalDamage(); break;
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
            case Upgrade.Shield: health.IncreaseShield(1); break;
            case Upgrade.ExperienceBonus: experience.IncreaseExperienceBonus(10); break;
            case Upgrade.SkillCharge: attack.Skills.ImproveChargeRate(); break;
        }
        if (item.Slot < 0 && item.Kind != Upgrade.Acquire && item.Kind != Upgrade.Heal && item.Kind != Upgrade.Continue) levels[(int)item.Kind]++;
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

        var overlay = MakeRect("Level Up Panel", canvasRoot.transform, Vector2.zero, Vector2.one);
        modal = overlay.gameObject;
        MakeImage(overlay, new Color(0.025f, 0.04f, 0.065f, 1f), true);
        heading = MakeText(MakeRect("Heading", overlay, new Vector2(0.31f, 0.84f),
            new Vector2(0.98f, 0.96f)), 34, TextAlignmentOptions.Center);
        for (int i = 0; i < 3; i++)
        {
            float left = 0.315f + i * 0.225f;
            var card = MakeRect("Upgrade Card " + (i + 1), overlay,
                new Vector2(left, 0.46f), new Vector2(left + 0.21f, 0.81f));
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
                new Vector2(0.93f, 0.93f)), 21, TextAlignmentOptions.MidlineLeft);
        }
        ownedWeapons=new WeaponStatsGrid(overlay,uiFont,new Vector2(.315f,.025f),new Vector2(.98f,.435f));
        var statsPanel=MakeRect("Current Character Stats",overlay,new Vector2(.02f,.06f),new Vector2(.29f,.94f));
        MakeImage(statsPanel,new Color(.06f,.09f,.12f));
        statsLabel=MakeText(MakeRect("Stats",statsPanel,new Vector2(.06f,.04f),new Vector2(.94f,.96f)),20,TextAlignmentOptions.TopLeft);
        MobileSafeArea.Attach(canvas);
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
