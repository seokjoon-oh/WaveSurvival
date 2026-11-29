using UnityEngine;

[DisallowMultipleComponent]
public class ClassSkillController : MonoBehaviour
{
    [SerializeField, Min(.1f)] private float knightDuration = 5f;
    [SerializeField, Range(0f, 1f)] private float knightExtraLifeStealChance = .2f;
    [SerializeField, Min(.1f)] private float gunnerDuration = 3.5f;
    [SerializeField, Range(.3f, 1f)] private float gunnerBurstIntervalScale = .62f;
    private PlayerAutoAttack attack;
    private PlayerHealth health;
    private PlayerExperience experience;
    private WaveSpawner wave;
    private float gauge, activeRemaining, useCooldown, volleyTimer, sweepCharge, auraTimer;
    private int chargeLevel, volleysLeft;
    private bool wasInCombat;
    public float Gauge => gauge;
    public float ChargeMultiplier => 1f + .15f * chargeLevel;
    public float ActiveFraction => activeRemaining > 0f ? Mathf.Clamp01(activeRemaining /
        (attack != null && attack.CurrentClass == SurvivorClassKind.Knight ? knightDuration : gunnerDuration)) : volleysLeft / 2f;
    public float ActiveRemaining => activeRemaining;
    public bool IsCombatActive => wave != null && wave.IsCombatActive;
    private bool Alive => isActiveAndEnabled && attack != null && attack.IsConfigured && health != null && health.CurrentHealth > 0;
    private bool Unblocked => GameManager.Instance != null && !GameManager.Instance.IsGameplayBlocked;
    public bool IsUsingSkill => activeRemaining > 0f || volleysLeft > 0;
    private bool HasSkillTarget => attack != null &&
        ((attack.CurrentClass != SurvivorClassKind.Archer && attack.CurrentClass != SurvivorClassKind.Mage) || attack.FindNearestTarget() != null);
    public bool CanActivate => Alive && Unblocked && IsCombatActive && gauge >= 100f && !IsUsingSkill && useCooldown <= 0f && HasSkillTarget;
    public float AttackIntervalScale => Alive && activeRemaining > 0f
        ? (attack.CurrentClass == SurvivorClassKind.Gunner ? Mathf.Clamp(gunnerBurstIntervalScale, .3f, 1f)
            : attack.CurrentClass == SurvivorClassKind.Knight ? 0.78f : 1f) : 1f;
    public float KnightMeleeReachScale => Alive && attack.CurrentClass == SurvivorClassKind.Knight && activeRemaining > 0f ? 1.35f : 1f;
    public bool IsGunnerOvercharged => Alive && attack.CurrentClass == SurvivorClassKind.Gunner && activeRemaining > 0f;
    public float ExtraLifeStealChance => 0f;
    public string Description
    {
        get
        {
            var kind=attack!=null?attack.CurrentClass:SurvivorClassKind.Gunner;
            string effect=kind==SurvivorClassKind.Knight ? "가장 강한 적(보스 우선)에게 하늘에서 거대한 심판의 대검 낙하 · 무기 피해 4배 + 잃은 체력 비례 처형 추가 피해" :
                kind==SurvivorClassKind.Gunner ? gunnerDuration.ToString("0.#")+"초간 연사 가속 · 탄환 +1발(2명 관통) · 주변 충격파 밀치기" :
                kind==SurvivorClassKind.Archer ? "화살 5발씩 2회 + 마무리 대형 관통 빛화살 발사" :
                "밀집 지점/보스 방향으로 관통 마력 광선 발사 · 사용 무기 피해의 3배";
            string charge=kind==SurvivorClassKind.Knight ? "검으로 적 명중" : kind==SurvivorClassKind.Archer ? "화살 명중과 회수 화살 획득" :
                kind==SurvivorClassKind.Mage ? "경험치 획득과 전투 시간 경과" : "총알 명중";
            return "<b>"+SkillName+"</b>\n"+effect+"\n충전: "+charge+
                "\n게이지 100%일 때 R 또는 스킬 버튼으로 사용"+
                ((kind==SurvivorClassKind.Archer || kind==SurvivorClassKind.Mage)?"\n사거리 안에 공격할 적이 있어야 사용 가능":"")+
                "\n충전 강화: 기본 충전량의 "+(ChargeMultiplier*100).ToString("0")+"%";
        }
    }
    public string BriefDescription
    {
        get { var lines=Description.Split('\n');return string.Join("\n",lines,0,Mathf.Min(3,lines.Length)); }
    }
    public string SkillName => NameFor(attack != null ? attack.CurrentClass : SurvivorClassKind.Gunner);
    public static string NameFor(SurvivorClassKind kind) => kind == SurvivorClassKind.Knight ? "정의의 대검" :
        kind == SurvivorClassKind.Archer ? "화살 폭풍" : kind == SurvivorClassKind.Mage ? "마력 해방" : "과충전";
    public string Status => activeRemaining > 0f ? activeRemaining.ToString("0.0") + "초" : volleysLeft > 0 ? "발사 중" :
        gauge < 100f ? Mathf.FloorToInt(gauge) + "%" : !IsCombatActive ? "전투 대기" : useCooldown > 0f ? "준비 중" : !HasSkillTarget ? "대상 없음" : "사용 가능";

    private void Awake()
    {
        attack = GetComponent<PlayerAutoAttack>(); health = GetComponent<PlayerHealth>();
        experience = GetComponent<PlayerExperience>(); wave = Object.FindAnyObjectByType<WaveSpawner>();
    }
    private void OnEnable() { if (experience != null) experience.ExperienceCollected += OnExperienceCollected; }
    private void Start()
    {
        if (GetComponent<ClassSkillHUD>() == null) gameObject.AddComponent<ClassSkillHUD>();
    }
    public void ResetForRun()
    {
        gauge = activeRemaining = useCooldown = volleyTimer = sweepCharge = 0f;
        chargeLevel = volleysLeft = 0; wasInCombat = false;
        RecoverableArrow.ClearFor(this);
    }
    public void ImproveChargeRate() { chargeLevel++; }
    public float ChargeMultiplierAfterUpgrade => 1f + .15f * (chargeLevel + 1);
    private void AddCharge(float amount)
    {
        if (!Alive || IsUsingSkill || amount <= 0f) return;
        gauge = Mathf.Min(100f, gauge + amount * ChargeMultiplier);
    }
    public void RecordMeleeHit()
    {
        if (Alive && Unblocked && IsCombatActive && attack.CurrentClass == SurvivorClassKind.Knight) AddCharge(3.5f / Mathf.Max(1, attack.CompatibleWeaponCount));
    }
    public void CollectArrow()
    {
        if (Alive && Unblocked && IsCombatActive && attack.CurrentClass == SurvivorClassKind.Archer) AddCharge(15f);
    }
    private void OnExperienceCollected(float amount)
    {
        if (!Alive || attack.CurrentClass != SurvivorClassKind.Mage || amount <= 0f) return;
        if (IsCombatActive) { AddCharge(amount * 4f); return; }
        if (experience == null || !experience.IsCollectingWaveExperience) return;
        // Actual gauge gain is capped per end-of-wave sweep, including charge upgrades.
        float gain = Mathf.Min(Mathf.Max(0f, 20f - sweepCharge), amount * 4f * ChargeMultiplier);
        gauge = Mathf.Min(100f, gauge + gain); sweepCharge += gain;
    }
    // Share one budget across all pellets and penetrations in a normal attack.
    public HitWindow NewRangedAttack(float interval, int projectiles)
    {
        if (IsUsingSkill || (attack.CurrentClass != SurvivorClassKind.Gunner && attack.CurrentClass != SurvivorClassKind.Archer)) return null;
        float rate = attack.CurrentClass == SurvivorClassKind.Gunner ? 8.5f : 3f;
        float budget = Mathf.Min(15f, Mathf.Max(0f, interval) * rate) / Mathf.Max(1, attack.CompatibleWeaponCount);
        return new HitWindow(this, budget, budget / Mathf.Max(1, projectiles));
    }
    public sealed class HitWindow
    {
        private readonly ClassSkillController owner;
        private readonly float perHit;
        private float remaining;
        public HitWindow(ClassSkillController owner, float budget, float perHit)
        { this.owner = owner; remaining = budget; this.perHit = perHit; }
        public void Record(EnemyChase enemy, bool killed)
        {
            if (owner == null || !owner.Alive || !owner.Unblocked || !owner.IsCombatActive) return;
            var kind = owner.attack.CurrentClass;
            if (kind != SurvivorClassKind.Gunner && kind != SurvivorClassKind.Archer) return;
            float gain = Mathf.Min(remaining, perHit); remaining -= gain; owner.AddCharge(gain);
            if (kind == SurvivorClassKind.Archer && killed && enemy != null && Random.value < .5f)
                RecoverableArrow.Spawn(enemy.transform.position, owner);
        }
    }
    public bool TryActivate()
    {
        if (!CanActivate) return false;
        var kind = attack.CurrentClass;
        if ((kind == SurvivorClassKind.Archer || kind == SurvivorClassKind.Mage) && attack.FindNearestTarget() == null) return false;
        gauge = 0f; useCooldown = 1.25f;
        if (kind == SurvivorClassKind.Knight)
        {
            attack.CastKnightJudgement();
        }
        else if (kind == SurvivorClassKind.Gunner)
        {
            activeRemaining = Mathf.Max(.1f, gunnerDuration);
            attack.RefreshAttackTimer();
            attack.TriggerGunnerOverchargePulse();
        }
        else if (kind == SurvivorClassKind.Archer) { volleysLeft = 2; volleyTimer = 0f; }
        else attack.CastMageSkill();
        if (kind == SurvivorClassKind.Knight || kind == SurvivorClassKind.Gunner)
            CombatTelegraph.Sector(transform.position, Vector2.right, 1.1f, 360f,
                kind == SurvivorClassKind.Knight ? new Color(1f,.35f,.4f) : new Color(1f,.85f,.3f), .3f);
        return true;
    }
    private void Update()
    {
        bool combat = IsCombatActive;
        if (combat && !wasInCombat) sweepCharge = 0f;
        wasInCombat = combat;
        if (!Alive || !combat || (GameManager.Instance != null && GameManager.Instance.IsGameOver))
        { activeRemaining = 0f; volleysLeft = 0; return; }
        if (!Unblocked) return;
        activeRemaining = Mathf.Max(0f, activeRemaining - Time.deltaTime);
        useCooldown = Mathf.Max(0f, useCooldown - Time.deltaTime);
        if (attack.CurrentClass == SurvivorClassKind.Mage) AddCharge(2f * Time.deltaTime);
        if (SurvivorInput.GetKeyDown(KeyCode.R)) TryActivate();
        if (IsGunnerOvercharged)
        {
            auraTimer -= Time.deltaTime;
            if (auraTimer <= 0f)
            {
                auraTimer = 0.22f;
                ClassShotEffect.ShowExplosion(transform.position, 1.05f, new Color(1f, 0.84f, 0.26f, 0.55f));
                ClassShotEffect.ShowHitSpark(transform.position + (Vector3)(Random.insideUnitCircle * 0.65f), new Color(1f, 0.90f, 0.35f, 0.9f), 0.38f);
            }
        }
        if (volleysLeft > 0)
        {
            volleyTimer -= Time.deltaTime;
            if (volleyTimer <= 0f)
            {
                bool finalVolley = volleysLeft == 1;
                attack.FireArcherSkillVolley(finalVolley); volleysLeft--; volleyTimer = .18f;
            }
        }
    }
#if UNITY_EDITOR
    [ContextMenu("Test/Fill Skill Gauge (Play Mode)")]
    private void FillForTest() { if (Application.isPlaying && Alive) gauge = 100f; }
#endif
    private void OnDisable()
    {
        if (experience != null) experience.ExperienceCollected -= OnExperienceCollected;
        activeRemaining = 0f; volleysLeft = 0; RecoverableArrow.ClearFor(this);
    }
}

