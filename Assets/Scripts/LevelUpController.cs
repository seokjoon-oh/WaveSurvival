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

    private enum Upgrade { Attack, AttackSpeed, Caliber, Spread, Size, Thrust, Rank, Acquire, Health, Heal, Move, Gamble, ExperienceBonus, SkillCharge, Continue, Evolve, Reserved16, Reserved17, ProjectileSpeed }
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
    private UpgradeCategory category;
    private bool commonScreen => category==UpgradeCategory.Common;
    public UpgradeCategory CurrentCategory => category;
    private Button skipButton;
    private int lastSkipFrame=-1,lastChooseFrame=-1;
    private readonly UpgradeRerollBudget rerolls=new UpgradeRerollBudget();
    
    private Button rerollButton;
    private TMP_Text rerollLabel;
    public int RerollsRemaining => rerolls.Remaining;
    public void ResetForRun()
    {
        rerolls.Reset();selectionsOffered=0;sameScreenCount=0;lastSkipFrame=lastChooseFrame=-1;category=UpgradeCategory.Common;
        System.Array.Clear(levels,0,levels.Length);
    }
    private static bool SameChoice(Choice a,Choice b)
        => a.Kind==b.Kind && a.Slot==b.Slot && a.Build==b.Build && a.WeaponKind==b.WeaponKind;
    private void RerollChoices()
    {
        var gm=GameManager.Instance;
        if(selecting || !initialized || !modal.activeSelf || gm==null || gm.IsGameOver || gm.IsPaused ||
            gm.IsChoosingClass || !gm.IsChoosingUpgrade || experience.PendingUpgrades<=0)return;
        if(!rerolls.TrySpend(Time.frameCount))return;
        RollChoices(true);
    }
    private void SkipAcquisition()
    {
        var gm=GameManager.Instance;
        if(selecting || !initialized || !modal.activeSelf || category!=UpgradeCategory.WeaponAcquisition ||
            gm==null || gm.IsGameOver || gm.IsPaused || gm.IsChoosingClass || !gm.IsChoosingUpgrade ||
            experience.PendingUpgrades<=0 || lastSkipFrame==Time.frameCount)return;
        lastSkipFrame=Time.frameCount;
        category=UpgradeScreenSchedule.Next(attack.WeaponCount,false,previousCategory,sameScreenCount,Random.value);
        previousCategory=category;sameScreenCount=1;
        // Same reward, no reroll cost; this screen can no longer return to acquisition.
        RollChoices(true);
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
        if(GetComponent<RiftGamble>()==null)gameObject.AddComponent<RiftGamble>();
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
            gm.IsRevealingGamble || gm.IsResumingCombat || experience.IsCollectingWaveExperience || health.CurrentHealth <= 0 || experience.PendingUpgrades <= 0 || modal.activeSelf)
            return;
        gm.SetUpgradeSelection(true);
        RollChoices();
        modal.SetActive(true);
    }

    private int CurrentLevel(Choice choice) => choice.Slot >= 0 && attack.WeaponAt(choice.Slot) != null ? attack.WeaponAt(choice.Slot).Rank : levels[(int)choice.Kind];
    public bool IsCommonUpgradeScreen => commonScreen;
    private void BuildChoices(bool reroll)
    {
        var previousChoices=new List<Choice>(choices);
        choices.Clear(); eligible.Clear();
        if(!reroll)
        {
            bool canAcquire=RewardPower==1 && attack.WeaponCount<PlayerAutoAttack.MaxWeapons;
            category=UpgradeScreenSchedule.Next(attack.WeaponCount,canAcquire,previousCategory,sameScreenCount,Random.value);
            sameScreenCount=selectionsOffered>0 && category==previousCategory?sameScreenCount+1:1;
            previousCategory=category;selectionsOffered++;
        }
        if(category==UpgradeCategory.WeaponAcquisition && (RewardPower!=1 || attack.WeaponCount>=PlayerAutoAttack.MaxWeapons))
            category=UpgradeCategory.WeaponUpgrade;
        if(category==UpgradeCategory.WeaponAcquisition)
        {
            foreach(var definition in WeaponDatabase.All)
                if(attack.CanAcquire(definition.Kind,definition.Choice))
                    eligible.Add(new Choice(Upgrade.Acquire,-1,definition.Choice,definition.Kind));
            // Prefer two own-class weapons when available; guarantee at least one on every offer.
            for(int card=0;card<3 && eligible.Count>0;card++)
            {
                var pool=card<2?eligible.FindAll(c=>c.WeaponKind==attack.CurrentClass):new List<Choice>(eligible);
                if(pool.Count==0)pool=new List<Choice>(eligible);
                if(reroll)
                {
                    var fresh=pool.FindAll(c=>!previousChoices.Exists(p=>SameChoice(c,p)));
                    if(fresh.Count>0)pool=fresh;
                }
                var selected=pool[Random.Range(0,pool.Count)];choices.Add(selected);
                eligible.RemoveAll(c=>SameChoice(c,selected));
            }
            if(choices.Count>0)return;
            category=UpgradeCategory.WeaponUpgrade;
        }
        if (commonScreen)
        {
            foreach(var kind in new[]{Upgrade.Attack,Upgrade.AttackSpeed,Upgrade.Size,
                Upgrade.Health,Upgrade.Move,Upgrade.ExperienceBonus})
                eligible.Add(new Choice(kind));
            for(int slot=0;slot<attack.WeaponCount;slot++)
                if(attack.WeaponAt(slot).Kind!=SurvivorClassKind.Knight && attack.WeaponAt(slot).AttackType!=WeaponAttackType.ChainLightning){eligible.Add(new Choice(Upgrade.ProjectileSpeed));break;}
            if(RewardPower==1 && !GetComponent<RiftGamble>().Owned && Random.value<.15f)
                choices.Add(new Choice(Upgrade.Gamble));
            if(health.CurrentHealth < health.MaxHealth) eligible.Add(new Choice(Upgrade.Heal));
            if(attack.Skills != null) eligible.Add(new Choice(Upgrade.SkillCharge));
        }
        else
        {
            for(int slot=0;slot<attack.WeaponCount;slot++)
            {
                var weapon=attack.WeaponAt(slot);
                foreach(var kind in new[]{Upgrade.Attack,Upgrade.AttackSpeed,Upgrade.Caliber,Upgrade.Spread,
                    Upgrade.Size}) eligible.Add(new Choice(kind,slot));
                if(weapon.Kind!=SurvivorClassKind.Knight && weapon.AttackType!=WeaponAttackType.ChainLightning) eligible.Add(new Choice(Upgrade.ProjectileSpeed,slot));
                if(weapon.Kind==SurvivorClassKind.Knight && weapon.AttackType!=WeaponAttackType.Reaper) eligible.Add(new Choice(Upgrade.Thrust,slot));
                if(RewardPower==1 && attack.EvolutionFor(slot)!=null) eligible.Add(new Choice(Upgrade.Evolve,slot));
            }
            var evolutions=eligible.FindAll(c=>c.Kind==Upgrade.Evolve);
            if(evolutions.Count>0){ choices.Add(evolutions[Random.Range(0,evolutions.Count)]); eligible.RemoveAll(c=>c.Kind==Upgrade.Evolve); }

        }
        if(reroll)
        {
            var fresh=eligible.FindAll(c=>!previousChoices.Exists(p=>SameChoice(c,p)));
            if(fresh.Count>=3-choices.Count){eligible.Clear();eligible.AddRange(fresh);}
        }
        while(choices.Count<3 && eligible.Count>0)
        {
            int index=Random.Range(0,eligible.Count); choices.Add(eligible[index]); eligible.RemoveAt(index);
        }
        if(choices.Count==0) choices.Add(new Choice(Upgrade.Continue));
    }
    private void RollChoices(bool reroll=false)
    {
        BuildChoices(reroll);
        heading.text=(commonScreen ? "공통 능력치 강화" : category==UpgradeCategory.WeaponAcquisition?"신규 무기 획득":"개별 무기 강화") +
            "\n<size=18>"+experience.CurrentReward.Source+(RewardPower>1?" · 강화량 "+RewardPower+"배":"")+" · 남은 선택 " + experience.PendingUpgrades + "회 · 1 / 2 / 3</size>";
        for (int i = 0; i < buttons.Length; i++)
        {
            bool visible = i < choices.Count;
            buttons[i].gameObject.SetActive(visible); buttons[i].interactable = visible;
            if (visible)
            {
                cardLabels[i].text = CardText(choices[i], i + 1);
                buttons[i].targetGraphic.color = choices[i].Kind==Upgrade.Gamble ? new Color(.22f,.12f,.33f) : choices[i].Kind==Upgrade.Evolve ? new Color(.13f,.28f,.28f) :
                    choices[i].Kind==Upgrade.Acquire ? new Color(.28f,.22f,.12f) : new Color(.10f,.13f,.16f);
            }
        }
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        RefreshOwnedLabel();
        skipButton.gameObject.SetActive(category==UpgradeCategory.WeaponAcquisition);
        rerollLabel.text="다시 뽑기  "+rerolls.Remaining+" / 2";
        rerollButton.interactable=rerolls.Remaining>0;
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
    private string WeaponUpgradeName(EquippedWeapon w,Upgrade item)
    {
        if(item==Upgrade.Attack || item==Upgrade.AttackSpeed)return NameOf(item);
        if(item==Upgrade.Spread)
            return w.AttackType==WeaponAttackType.ChainLightning?"연쇄 대상":w.Kind==SurvivorClassKind.Knight?"연속 베기":
                w.Kind==SurvivorClassKind.Mage?"다중 마법탄":w.Kind==SurvivorClassKind.Archer?(w.Choice==1?"분산 화살 수":"다중 화살"):
                w.Choice==1?"산탄 수 증가":w.AttackType==WeaponAttackType.Rocket?"추가 로켓":"다중 사격";
        if(item==Upgrade.Size)
            return w.AttackType==WeaponAttackType.ChainLightning?"연쇄 거리":w.Kind==SurvivorClassKind.Knight?"베기 범위":
                w.Kind==SurvivorClassKind.Archer?"화살 크기":w.Kind==SurvivorClassKind.Mage?"마법탄 크기":"탄환 크기";
        if(item==Upgrade.Caliber)
            return w.AttackType==WeaponAttackType.PoisonArrow?"맹독 강화":w.AttackType==WeaponAttackType.ChainLightning?"연쇄 대상":
                w.AttackType==WeaponAttackType.Rocket?"폭발 범위":w.Kind==SurvivorClassKind.Knight?"검술 숙련":
                w.Kind==SurvivorClassKind.Archer?"관통 화살":w.Kind==SurvivorClassKind.Mage?"폭발 범위":"탄두 강화";
        if(item==Upgrade.ProjectileSpeed)return w.Kind==SurvivorClassKind.Archer?"화살 속도":w.Kind==SurvivorClassKind.Mage?"마법탄 속도":"탄속";
        if(item==Upgrade.Thrust)return "찌르기 강화";
        return NameOf(item);
    }
    private string CardText(Choice item,int number)
    {
        var w=attack.WeaponAt(item.Slot);int power=RewardPower;
        if(item.Kind==Upgrade.Evolve)
            return "<b>"+number+". "+attack.EvolutionFor(item.Slot)+"</b>\n[연계 합성·진화]\n\n피해 +300 · 간격 18% 감소\n크기 +30%p · 추가 발사 +1\n재료 무기와 기존 강화 유지";
        if(item.Kind==Upgrade.Acquire)
        {
            var build=WeaponDatabase.Get(item.WeaponKind,item.Build);
            return "<b>"+number+". "+build.Name+"</b>\n["+SurvivorClassDefinition.ClassName(item.WeaponKind)+" 무기 · 신규 획득]\n\n"+build.Description+"\n\n기존 무기 유지 · 공통 강화 계승";
        }
        bool local=item.Slot>=0&&w!=null;
        string detail;
        switch(item.Kind)
        {
            case Upgrade.Attack: detail=local?"피해 "+CombatNumbers.Format(w.Damage)+" → "+CombatNumbers.Format(w.DamageAfterUpgrade(2*power)):"모든 무기 기본 피해 +"+CombatNumbers.FromLegacy(power);break;
            case Upgrade.AttackSpeed: detail=local?"공격 간격\n"+w.Interval.ToString("0.000")+" → "+w.IntervalAfterSpeed(.25f,power).ToString("0.000")+"초":"모든 무기 공속 계수 +"+(power*.15f/.85f*100).ToString("0.#")+"%p";break;
            case Upgrade.Spread:
                int count=w.AttackType==WeaponAttackType.ChainLightning?w.ChainTargets:w.Kind==SurvivorClassKind.Knight?1+w.Spread:w.Projectiles;
                detail=(w.AttackType==WeaponAttackType.ChainLightning?"연쇄 대상 수":w.Kind==SurvivorClassKind.Knight?"연속 베기 횟수":"1회 발사 수")+"\n"+count+" → "+(count+power);break;
            case Upgrade.Size: detail=local && w.AttackType==WeaponAttackType.ChainLightning?"연쇄 거리\n"+w.ChainRange.ToString("0.00")+" → "+(w.ChainRange+.45f*power*RiftGamble.SizeScale).ToString("0.00"):local?"공격 크기\n"+(w.Size*100).ToString("0")+"% → "+((w.Size+.15f*power*RiftGamble.SizeScale)*100).ToString("0")+"%":"모든 무기 공격 크기 +"+(10*power)+"%p";break;
            case Upgrade.ProjectileSpeed: detail="탄속 계수 +"+((local?25:15)*power)+"%p\n공격 간격과 별도 적용";break;
            case Upgrade.Caliber: detail=w.AttackType==WeaponAttackType.PoisonArrow?"중독 틱 피해 +"+(5*power)+"%p\n지속시간 +"+(.5f*power).ToString("0.0")+"초 · 관통 +"+power:w.AttackType==WeaponAttackType.ChainLightning?"연쇄 대상 "+w.ChainTargets+" → "+(w.ChainTargets+power):w.AttackType==WeaponAttackType.Rocket?"폭발 기본 반경 +"+(.35f*power).ToString("0.00"):w.Kind==SurvivorClassKind.Archer?"관통 +"+power:w.Kind==SurvivorClassKind.Mage?"기본 폭발 반경 +"+(.35f*power).ToString("0.00"):"피해 +"+CombatNumbers.FromLegacy(power)+" · 무기 특성 "+power+"단계";break;
            case Upgrade.Thrust: detail="3타 찌르기 "+power+"단계 강화\n사거리·피해 배율 증가";break;
            case Upgrade.Health: detail="최대 체력·현재 체력 +"+power;break;
            case Upgrade.Heal: detail="현재 체력 최대 "+(2*power)+" 회복";break;
            case Upgrade.Move: detail="기본 이동 속도 +"+(.35f*power).ToString("0.00");break;
            case Upgrade.Gamble: detail="다음 웨이브부터 자동 발동";break;
            case Upgrade.ExperienceBonus: detail="기본 경험치 획득량 +"+(10*power)+"%p";break;
            case Upgrade.SkillCharge: detail="스킬 충전량 +"+(15*power)+"%p";break;
            default: detail="전투 계속";break;
        }
        if(item.Kind==Upgrade.Gamble)return "<b>"+number+". 균열의 도박</b>\n<color=#C9A4FF>[희귀 · 한 번만 획득]</color>\n\n다음 웨이브부터 매번 추첨\n대성공 10% / 일반 80%\n대실패 10%\n\n보너스와 불이익 적용\n<color=#F3A49C>선택 후 이번 게임 끝까지 유지</color>";
        string title=local?w.Name+" · "+WeaponUpgradeName(w,item.Kind):NameOf(item.Kind);
        int level=CurrentLevel(item);
        return "<b>"+number+". "+title+"</b>\n"+(local?"[이 무기만 강화]":"[공통 강화]")+"\nLv."+level+" → "+(level+power)+
            (power>1?" · "+power+"배 보상":" · 상한 없음")+"\n\n"+detail;
    }
    private void Choose(int index)
    {
        var gm = GameManager.Instance;
        if (selecting || lastChooseFrame==Time.frameCount || !initialized || !modal.activeSelf || gm == null || gm.IsGameOver ||
            gm.IsPaused || gm.IsChoosingClass || !gm.IsChoosingUpgrade || index < 0 || index >= choices.Count || experience.PendingUpgrades <= 0) return;
        selecting = true;lastChooseFrame=Time.frameCount;
        foreach (var button in buttons) button.interactable = false;
        Choice item = choices[index]; var w = attack.WeaponAt(item.Slot);
        if (item.Kind == Upgrade.Acquire && !attack.AcquireWeapon(item.WeaponKind, item.Build))
        { RollChoices(true); selecting = false; return; }

        if (item.Kind == Upgrade.Evolve && !attack.EvolveWeapon(item.Slot)) { RollChoices(true); selecting = false; return; }
        int repeat=(item.Kind==Upgrade.Acquire||item.Kind==Upgrade.Evolve||item.Kind==Upgrade.Gamble)?1:RewardPower;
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
            }
            w.UpgradeRank();
        }
        else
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
        heading = MakeText(MakeRect("Heading", overlay, new Vector2(0.31f, 0.875f),
            new Vector2(0.98f, 0.96f)), 34, TextAlignmentOptions.Center);
        for (int i = 0; i < 3; i++)
        {
            float left = 0.315f + i * 0.225f;
            var card = MakeRect("Upgrade Card " + (i + 1), overlay,
                new Vector2(left, 0.46f), new Vector2(left + 0.21f, 0.79f));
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
        var rerollRect=MakeRect("Reroll Choices",overlay,new Vector2(.72f,.80f),new Vector2(.98f,.865f));
        var rerollImage=MakeImage(rerollRect,new Color(.15f,.25f,.28f),true);
        rerollButton=rerollRect.gameObject.AddComponent<Button>();rerollButton.targetGraphic=rerollImage;
        var rerollNavigation=rerollButton.navigation;rerollNavigation.mode=Navigation.Mode.None;rerollButton.navigation=rerollNavigation;
        rerollButton.onClick.AddListener(RerollChoices);
        rerollLabel=MakeText(MakeRect("Label",rerollRect,new Vector2(.03f,.05f),new Vector2(.97f,.95f)),18,TextAlignmentOptions.Center);
        var skipRect=MakeRect("Skip Acquisition",overlay,new Vector2(.315f,.80f),new Vector2(.69f,.865f));
        var skipImage=MakeImage(skipRect,new Color(.20f,.22f,.27f),true);
        skipButton=skipRect.gameObject.AddComponent<Button>();skipButton.targetGraphic=skipImage;
        var skipNav=skipButton.navigation;skipNav.mode=Navigation.Mode.None;skipButton.navigation=skipNav;
        skipButton.onClick.AddListener(SkipAcquisition);
        MakeText(MakeRect("Label",skipRect,new Vector2(.03f,.05f),new Vector2(.97f,.95f)),18,TextAlignmentOptions.Center).text="무기 건너뛰기 · 다른 강화 선택";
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

