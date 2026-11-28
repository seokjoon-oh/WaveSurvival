using UnityEngine;

public class EnemyChase : MonoBehaviour
{
    public static event System.Action<EnemyChase> Killed;
    public static event System.Action<int, int> DamageAttributed;
    public char EncounterRole { get; private set; } = 'N';
    public int EncounterRegion { get; private set; }
    private bool grantsEncounterReward;
    public void ConfigureEncounter(char role, int region, bool reward = true)
    { EncounterRole = role; EncounterRegion = region; grantsEncounterReward = reward; }

    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private int maxHealth = 10;

    [SerializeField] private int contactDamage = 1;
    [SerializeField] private float attackDistance = 0.7f;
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
    {
        maxHealth = Mathf.Max(1, health);
        runtimeMaxHealth = CombatNumbers.FromLegacy(maxHealth);
        currentHealth = runtimeMaxHealth;
        moveSpeed *= Mathf.Max(0.1f, speedMultiplier);
        experienceReward = Mathf.Max(1, reward);
        if (batMotor != null) batMotor.ScaleCruiseSpeed(speedMultiplier);
    }

    private Transform player;
    private PlayerHealth playerHealth;
    private PlayerWallet playerWallet;

    private int currentHealth;
    private int runtimeMaxHealth;
    private bool isDead;
    public bool IsAlive => !isDead;
    public int CurrentHealth => Mathf.Max(0, currentHealth);
    public int MaxHealth => Mathf.Max(1, runtimeMaxHealth);

    public float HealthRatio => runtimeMaxHealth > 0
        ? Mathf.Clamp01((float)currentHealth / runtimeMaxHealth)
        : 0f;
    internal static readonly System.Collections.Generic.List<EnemyChase> Live = new System.Collections.Generic.List<EnemyChase>();
    void OnEnable() { if (!Live.Contains(this)) Live.Add(this); BossHealthHUD.Register(this); }
    void OnDisable() { Live.Remove(this); BossHealthHUD.Unregister(this); }
    private SpriteRenderer body;
    private Material original;
    private static Material flash;
    private float flashUntil;

    void LateUpdate()
    {
        if (body && body.sharedMaterial == flash && Time.time >= flashUntil) body.sharedMaterial = original;
        if (!isDead && knockbackTime > 0f && (GameManager.Instance == null || !GameManager.Instance.IsGameplayBlocked))
        {
            float dt = Mathf.Min(Time.deltaTime, knockbackTime);
            knockbackTime -= dt;
            Vector3 next = transform.position + (Vector3)(knockbackVelocity * dt);
            transform.position = TerrainCollision.Move(transform.position, next, CrowdRadius);
        }
    }

    private bool specialMotor;
    private ExpeditionEnemyMotor expeditionMotor;
    public void UseExpeditionMotor(bool boss)
    {
        specialMotor = true; isBoss = boss; expeditionMotor = GetComponent<ExpeditionEnemyMotor>();
        if (boss) moveSpeed = CombatFeedbackPolicy.BossCruiseSpeed(EncounterRegion);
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
        var child = transform.Find("Visual/Body");
        if (child) body = child.GetComponent<SpriteRenderer>();
        if (body) original = body.sharedMaterial;
        if (!flash) { var sh = Resources.Load<Shader>("WSWhite"); if (sh) flash = new Material(sh); }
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

        if (distance <= attackDistance && playerHealth != null)
        {
            playerHealth.TakeDamage(contactDamage);
        }
    }

    public void TakeDamage(int damage, int criticalTier = 0, DamageVisualKind visual = DamageVisualKind.Normal, int weaponSlot = -1)
    {
        if (isDead || currentHealth <= 0 || damage <= 0) return;
        if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked) return;

        int dealt = Mathf.Min(currentHealth, damage);
        GateFeedback.Hit(transform.position, dealt, visual);
        if (weaponSlot >= 0) DamageAttributed?.Invoke(weaponSlot, dealt);
        currentHealth -= damage;
        if (body && flash) { body.sharedMaterial = flash; flashUntil = Time.time + .075f; }

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        if (isDead) return;
        // 보상 지급 전에 사망 상태로 바꿔 중복 처리를 막는다.
        isDead = true;
        FieldRecovery.TryDrop(transform.position);
        if (EncounterRegion == 1 && (EncounterRole == 'H' || EncounterRole == 'J') && playerHealth != null)
            DeathNovaHazard.Spawn(transform.position, 1.85f, 0.78f, playerHealth);
        Killed?.Invoke(this);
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
