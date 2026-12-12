using UnityEngine;

public class EnemyChase : MonoBehaviour
{
    public static event System.Action<EnemyChase> Killed;
    public static event System.Action<int, int> DamageAttributed;
    public char EncounterRole { get; private set; } = 'N';
    public int EncounterRegion { get; private set; }
    private bool grantsEncounterReward;
    public void ConfigureEncounter(char role, int region, bool reward = true)
    {
        EncounterRole = role; EncounterRegion = region; grantsEncounterReward = reward;
        float sw = role == 'B' ? 2.15f : role == 'M' ? 1.65f : (role == 'E' || role == 'H' || role == 'J') ? 1.15f : 0.84f;
        float sh = sw * 0.34f;
        float sy = role == 'B' ? -1.10f : role == 'M' ? -0.82f : (role == 'E' || role == 'H' || role == 'J') ? -0.56f : -0.42f;
        groundShadow = DynamicMotionFX.AttachShadow(transform, sw, sh, sy, 11);
        if (groundShadow != null) shadowBaseScale = groundShadow.localScale;
    }

    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private int maxHealth = 10;

    [SerializeField] private int contactDamage = 1;
    [SerializeField] private float attackDistance = 0.54f;
    [SerializeField] private float stopDistance = 0.5f;

    // 적 한 마리를 처치했을 때 지급할 골드
    [SerializeField] private int goldReward = 10;
    [SerializeField, Min(1)] private int experienceReward = 1;
    [SerializeField, Min(0.1f)] private float crowdRadius = 0.38f;
    private BatLunge batMotor;
    private bool isBoss;
    public bool IsBoss => isBoss;
    private EnemyCombatPattern patternMotor;
    public float MoveSpeed => moveSpeed;
    public void EnablePatternMotor(EnemyCombatPattern motor) { patternMotor = motor; specialMotor = true; }
    public float CrowdRadius => isBoss ? Mathf.Max(0.9f, crowdRadius) : Mathf.Max(0.1f, crowdRadius);

    // Role-based mass/priority so bosses, heavies, and dashers are not blocked by slow fodder.
    public float CrowdMass
    {
        get
        {
            if (isBoss || EncounterRole == 'B' || EncounterRole == 'M') return 100f;
            if (EncounterRole == 'H' || EncounterRole == 'J') return 3.0f;
            if (EncounterRole == 'D' || EncounterRole == 'U' || EncounterRole == 'V' || EncounterRole == 'F') return 1.8f;
            return 1.0f;
        }
    }

    public bool CanReceiveSeparation => IsAlive && !isBoss &&
        (expeditionMotor == null || expeditionMotor.CanReceiveCrowdPush) &&
        (batMotor == null || !batMotor.enabled || batMotor.CanReceiveSeparation) &&
        (patternMotor == null || !patternMotor.enabled || patternMotor.CanReceiveSeparation);

    private Vector2 knockbackVelocity;
    private float knockbackTime;

    public void ApplyKnockback(Vector2 direction, float strength = 2.6f, float duration = 0.06f)
    {
        if (isDead || isBoss || EncounterRole == 'H' || EncounterRole == 'J') return;
        if (expeditionMotor != null && !expeditionMotor.CanReceiveCrowdPush) return;
        if (direction.sqrMagnitude < 0.0001f) return;
        knockbackVelocity = direction.normalized * strength;
        knockbackTime = Mathf.Max(knockbackTime, duration);
    }

    // Called once immediately after Instantiate; prefab assets remain unchanged.
    public void ApplyWaveStats(int health, float speedMultiplier, int reward)
        => ApplyWaveStats((long)health, speedMultiplier, reward);

    public void ApplyWaveStats(long health, float speedMultiplier, int reward)
    {
        long clamped = health < 1L ? 1L : health;
        maxHealth = (int)System.Math.Min(int.MaxValue, clamped);
        runtimeMaxHealth = CombatNumbers.FromLegacyLong(clamped);
        currentHealth = runtimeMaxHealth;
        appliedSpeedScale = Mathf.Max(0.1f, speedMultiplier);
        moveSpeed *= appliedSpeedScale;
        experienceReward = Mathf.Max(1, reward);
        if (batMotor != null) batMotor.ScaleCruiseSpeed(speedMultiplier);
    }

    private Transform player;
    private PlayerHealth playerHealth;
    private PlayerWallet playerWallet;

    private long currentHealth;
    private long runtimeMaxHealth;
    private bool isDead;
    public bool IsAlive => !isDead;
    public bool IsStealthUntargetable { get; set; }
    public bool IsStealthExposed { get; set; }
    public long CurrentHealth => currentHealth > 0L ? currentHealth : 0L;
    public long MaxHealth => runtimeMaxHealth > 1L ? runtimeMaxHealth : 1L;

    public float HealthRatio => runtimeMaxHealth > 0L
        ? Mathf.Clamp01((float)((double)currentHealth / runtimeMaxHealth))
        : 0f;
    internal static readonly System.Collections.Generic.List<EnemyChase> Live = new System.Collections.Generic.List<EnemyChase>();
    void OnEnable() { if (!Live.Contains(this)) Live.Add(this); BossHealthHUD.Register(this); }
    void OnDisable() { Live.Remove(this); BossHealthHUD.Unregister(this); }
    private SpriteRenderer body;
    private float flashUntil;
    private Color restBodyColor = Color.white;
    private bool hasRestBodyColor;
    private bool isColorFlashing;
    private float hitSquashUntil;
    private float waddleSeed;
    private Vector3 restBodyPos, restBodyScale, shadowBaseScale, lastFramePos;
    private Transform groundShadow;
    private bool capturedRestBody;

    public bool IsHitFlashing => Time.time < flashUntil;
    public float HitSquashFactor => Time.time < hitSquashUntil ? Mathf.Clamp01((hitSquashUntil - Time.time) / 0.11f) : 0f;
    public Transform GroundShadow => groundShadow;
    public Vector3 ShadowBaseScale => shadowBaseScale;

    void LateUpdate()
    {
        if (body && !isBoss)
        {
            if (Time.time < flashUntil)
            {
                if (!isColorFlashing)
                {
                    if (!hasRestBodyColor) { restBodyColor = body.color; hasRestBodyColor = true; }
                    isColorFlashing = true;
                }
                body.color = new Color(1f, 0.36f, 0.30f, restBodyColor.a);
            }
            else if (isColorFlashing)
            {
                body.color = restBodyColor;
                isColorFlashing = false;
            }
        }
        bool blocked = GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked;
        if (!isDead && knockbackTime > 0f && !blocked)
        {
            float dt = Mathf.Min(Time.deltaTime, knockbackTime);
            knockbackTime -= dt;
            Vector3 next = transform.position + (Vector3)(knockbackVelocity * dt);
            transform.position = TerrainCollision.Move(transform.position, next, CrowdRadius);
        }
        // Standard enemies (without ExpeditionEnemyMotor) get lively waddle walk + hit squash here.
        if (!isDead && !blocked && expeditionMotor == null && body != null && body.transform != transform)
        {
            if (!capturedRestBody)
            {
                restBodyPos = body.transform.localPosition;
                restBodyScale = body.transform.localScale;
                lastFramePos = transform.position;
                capturedRestBody = true;
            }
            bool moving = (transform.position - lastFramePos).sqrMagnitude > 0.00001f;
            lastFramePos = transform.position;
            float phase = Time.time * 10f + waddleSeed;
            float hop = moving ? Mathf.Abs(Mathf.Sin(phase)) * 0.045f : 0f;
            float hit = HitSquashFactor;
            float sx = 1f + hit * 0.09f;
            float sy = 1f - hit * 0.08f;
            body.transform.localPosition = restBodyPos + Vector3.up * hop;
            body.transform.localRotation = Quaternion.identity;
            if (restBodyScale.sqrMagnitude > 0.0001f)
                body.transform.localScale = new Vector3(restBodyScale.x * sx, restBodyScale.y * sy, restBodyScale.z);
            if (groundShadow != null && shadowBaseScale.sqrMagnitude > 0.0001f)
            {
                float shScale = Mathf.Clamp(1f - hop * 1.6f, 0.75f, 1f);
                groundShadow.localScale = new Vector3(shadowBaseScale.x * shScale, shadowBaseScale.y * shScale, 1f);
            }
        }
    }

    private bool specialMotor;
    private float appliedSpeedScale = 1f;
    private ExpeditionEnemyMotor expeditionMotor;
    public void UseExpeditionMotor(bool boss)
    {
        specialMotor = true; isBoss = boss; expeditionMotor = GetComponent<ExpeditionEnemyMotor>();
        if (boss) moveSpeed = CombatFeedbackPolicy.BossCruiseSpeed(EncounterRegion) * Mathf.Clamp(appliedSpeedScale, 0.85f, 1.85f);
        if (boss) BossHealthHUD.Register(this);
    }

    private void Awake()
    {
        batMotor = GetComponent<BatLunge>();
        isBoss = GetComponent<ArenaBoss>() != null;
        patternMotor = GetComponent<EnemyCombatPattern>();
        specialMotor = GetComponent<ArenaBoss>() || GetComponent<BatLunge>() || patternMotor;
        runtimeMaxHealth = CombatNumbers.FromLegacy(maxHealth);
        currentHealth = runtimeMaxHealth;
        waddleSeed = Random.Range(0f, 6.283f);
        var child = transform.Find("Visual/Body");
        if (child) body = child.GetComponent<SpriteRenderer>();
        isDead = false;
    }

    private void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            player = playerObject.transform;
            playerHealth = playerObject.GetComponent<PlayerHealth>();
            playerWallet = playerObject.GetComponent<PlayerWallet>();
        }
    }

    private void Update()
    {
        if (isDead || specialMotor) return;
        if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked) return;
        if (player == null) return;

        Vector2 offset = (Vector2)(player.position - transform.position);
        float distance = offset.magnitude;

        if (distance > stopDistance)
        {
            Vector2 direction = offset.normalized;
            transform.position += (Vector3)(direction * moveSpeed * Time.deltaTime);
        }

        if (playerHealth != null && playerHealth.OverlapsBody(transform.position, 0.26f))
        {
            int ew = (WaveSpawner.Active != null && WaveSpawner.Active.IsEndlessMode) ? WaveSpawner.Active.EndlessWave : 0;
            int dmg = ew >= 7 ? Mathf.Max(contactDamage, 3) : ew >= 4 ? Mathf.Max(contactDamage, 2) : contactDamage;
            playerHealth.TakeDamage(dmg);
        }
    }

    public int TakeDamage(int damage, int criticalTier = 0, DamageVisualKind visual = DamageVisualKind.Normal, int weaponSlot = -1)
    {
        if (isDead || currentHealth <= 0L || damage <= 0) return 0;
        if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked) return 0;

        if (RiftRelicSystem.Has(RiftRelicKind.WarBanner) && (IsBoss || EncounterRole == 'E'))
            damage = Mathf.CeilToInt(damage * 1.25f);
        damage = PassiveWeaponSystem.ModifyIncomingDamage(this, damage);
        damage = ElementalResonance.ModifyIncomingDamage(this, damage, weaponSlot);
        if (IsStealthUntargetable) damage = Mathf.Max(1, Mathf.RoundToInt(damage * 0.5f));
        if (IsStealthExposed) damage = Mathf.CeilToInt(damage * 1.25f);
        int dealt = (int)System.Math.Min(currentHealth, (long)damage);
        GateFeedback.Hit(transform.position, dealt, visual);
        CombatFeedbackFX.PlayHitSfx(visual == DamageVisualKind.Heavy);
        if (weaponSlot >= 0) DamageAttributed?.Invoke(weaponSlot, dealt);
        currentHealth -= damage;
        hitSquashUntil = Time.time + 0.11f;
        // Native URP 2D color hit-flash (avoids legacy WSWhite shader material swap that caused WebGL sprite-atlas batching glitches).
        if (body)
        {
            if (!isBoss && !isColorFlashing && !hasRestBodyColor) { restBodyColor = body.color; hasRestBodyColor = true; }
            flashUntil = Time.time + 0.08f;
            if (!isBoss) { body.color = new Color(1f, 0.36f, 0.30f, restBodyColor.a); isColorFlashing = true; }
        }

        if (currentHealth <= 0L)
        {
            Die();
        }
        else if (weaponSlot >= 0)
        {
            ElementalResonance.OnWeaponHit(this, weaponSlot, dealt);
        }
        return dealt;
    }

    private void Die()
    {
        if (isDead) return;
        // 보상 지급 전에 사망 상태로 바꿔 중복 처리를 막는다.
        isDead = true;
        FieldRecovery.TryDrop(transform.position);
        if (EncounterRegion == 1 && (EncounterRole == 'H' || EncounterRole == 'J') && playerHealth != null)
            DeathNovaHazard.Spawn(transform.position, 1.85f, 0.78f, playerHealth);
        else if (EncounterRegion == 2 && EncounterRole == 'J' && playerHealth != null)
        {
            // Stage 3 Ice Shard Wisp: shatters into 4 icy projectiles on death.
            for (int k = 0; k < 4; k++)
            {
                float rad = (k * 90f + 45f) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                EnemyProjectile.FireWave(transform.position, dir, playerHealth, 2, 5.6f, 1, 0.92f);
            }
            ClassShotEffect.ShowHitSpark(transform.position, new Color(0.55f, 0.92f, 1f, 0.95f), 0.95f);
        }
        Killed?.Invoke(this);
        CombatFeedbackFX.PlayKillSfx(IsBoss);
        CombatJuiceFX.SpawnDeathShards(transform.position, IsBoss, EncounterRegion);
        if (IsBoss) CombatJuiceFX.TriggerBossKillSlowMo();
        if (EncounterRole == 'B' && WaveSpawner.Active != null && !WaveSpawner.Active.IsEndlessMode) BossIntroBanner.ShowLastWords(EncounterRegion);
        RiftRelicSystem.OnEnemyKilled(this, playerHealth);
        PassiveWeaponSystem.OnEnemyKilled(this);
        ElementalResonance.OnEnemyKilled(this);
        if (grantsEncounterReward && PlayerExperience.Active != null && (EncounterRole == 'M' || EncounterRole == 'B'))
        {
            PlayerExperience.Active.GrantReward(EncounterRole == 'B' ? "보스 처치" : "중간보스 처치", EncounterRole == 'B' ? 2 : 1);
            if (playerHealth != null) BossTreasureChest.Spawn(transform.position, playerHealth, PlayerExperience.Active);
        }

        if (PlayerExperience.Active != null)
        {
            ExperienceGem.Spawn(transform.position, experienceReward, PlayerExperience.Active);
            GateFeedback.Kill(transform.position, 0);
        }
        else
        {
            int before = playerWallet ? playerWallet.CurrentGold : 0;
            if (playerWallet) playerWallet.AddGold(goldReward);
            GateFeedback.Kill(transform.position, playerWallet ? playerWallet.CurrentGold - before : 0);
        }

        Destroy(gameObject);
    }
}
