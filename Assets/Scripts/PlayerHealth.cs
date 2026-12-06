using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
	[SerializeField] private int maxHealth = 5;
	[SerializeField] private float invincibleDuration = 1f;

	// Per-class vertical capsule hitbox calibrated directly from each 128px GegX hero sprite across all 8 directions.
	public float BodyRadius { get; private set; } = 0.26f;
	public float CapsuleBotY { get; private set; } = -0.54f;
	public float CapsuleTopY { get; private set; } = 0.40f;
	public float FootOffsetY { get; private set; } = -0.55f;
	public float HitboxCenterOffsetY => (CapsuleBotY + CapsuleTopY) * 0.5f;
	public float CapsuleHeight => Mathf.Max(BodyRadius * 2f, CapsuleTopY - CapsuleBotY);
	public Vector2 HitboxCenter => (Vector2)transform.position + new Vector2(0f, HitboxCenterOffsetY);
	public Vector2 FootPosition => (Vector2)transform.position + new Vector2(0f, FootOffsetY);

	public void ConfigureHitbox(SurvivorClassKind kind)
	{
		switch (kind)
		{
			case SurvivorClassKind.Archer:
				BodyRadius = 0.22f; CapsuleBotY = -0.50f; CapsuleTopY = 0.42f; FootOffsetY = -0.53f;
				break;
			case SurvivorClassKind.Mage:
				BodyRadius = 0.25f; CapsuleBotY = -0.52f; CapsuleTopY = 0.44f; FootOffsetY = -0.55f;
				break;
			case SurvivorClassKind.Knight:
				BodyRadius = 0.28f; CapsuleBotY = -0.52f; CapsuleTopY = 0.42f; FootOffsetY = -0.55f;
				break;
			case SurvivorClassKind.Monk:
				BodyRadius = 0.23f; CapsuleBotY = -0.52f; CapsuleTopY = 0.43f; FootOffsetY = -0.55f;
				break;
			default: // Gunner
				BodyRadius = 0.26f; CapsuleBotY = -0.54f; CapsuleTopY = 0.40f; FootOffsetY = -0.57f;
				break;
		}
	}

	public Vector2 ClosestBodyPoint(Vector2 worldPoint)
	{
		float x = transform.position.x;
		float minY = transform.position.y + CapsuleBotY + BodyRadius;
		float maxY = transform.position.y + CapsuleTopY - BodyRadius;
		float clampedY = maxY > minY ? Mathf.Clamp(worldPoint.y, minY, maxY) : (minY + maxY) * 0.5f;
		return new Vector2(x, clampedY);
	}

	public bool OverlapsBody(Vector2 worldPoint, float extraRadius = 0f)
	{
		return Vector2.Distance(ClosestBodyPoint(worldPoint), worldPoint) <= BodyRadius + extraRadius;
	}

	public int CurrentHealth { get; private set; }
	public static int DamageTakenCount { get; private set; }
	public int MaxHealth => maxHealth;
    public int ShieldCapacity { get; private set; }
    public int CurrentShield { get; private set; }
    public int DamageSequence { get; private set; }
    private float shieldRechargeAt,shieldTick;
    public void IncreaseShield(int amount) { if(amount<=0)return;ShieldCapacity+=amount;CurrentShield+=amount; }
    public void RefillShield() { if (ShieldCapacity > 0 && CurrentHealth > 0) { CurrentShield = ShieldCapacity; shieldTick = 0f; } }
    private void Update()
    {
        if(CurrentHealth<=0 || CurrentShield>=ShieldCapacity || Time.time<shieldRechargeAt ||
            (GameManager.Instance!=null&&GameManager.Instance.IsGameplayBlocked))return;
        shieldTick+=Time.deltaTime;
        while(shieldTick>=1f&&CurrentShield<ShieldCapacity){shieldTick-=1f;CurrentShield++;}
    }
    public float InvincibleRemaining => Mathf.Max(0f,nextDamageTime-Time.time);
    public float InvincibleDuration => Mathf.Max(0f,invincibleDuration);

	private float nextDamageTime;
    private PlayerVitalsFeedback feedback;
    private PlayerHitAudio hitAudio;
    private ExpeditionHUD expeditionHUD;

	// Called only when choosing the starting class, before combat begins.
	public void SetStartingHealth(int value)
	{
		maxHealth = Mathf.Max(1, value);
        ShieldCapacity=CurrentShield=DamageSequence=0;shieldTick=0;shieldRechargeAt=0;
		CurrentHealth = maxHealth;
		nextDamageTime = 0f;
		if (GameManager.Instance != null) GameManager.Instance.RefreshHealthUI();
	}

	private void Awake()
	{
        if(GetComponent<FieldRecovery>()==null)gameObject.AddComponent<FieldRecovery>();
        hitAudio=GetComponent<PlayerHitAudio>();if(hitAudio==null)hitAudio=gameObject.AddComponent<PlayerHitAudio>();
        expeditionHUD=GetComponent<ExpeditionHUD>();if(expeditionHUD==null)expeditionHUD=gameObject.AddComponent<ExpeditionHUD>();
        feedback = GetComponent<PlayerVitalsFeedback>();
        if (feedback == null) feedback = gameObject.AddComponent<PlayerVitalsFeedback>();
		CurrentHealth = maxHealth;
		nextDamageTime = 0f;
	}

	// 피해를 받는 기능
	public void TakeDamage(int damage)
	{
		if (CurrentHealth <= 0 || damage <= 0)
		{
			return;
		}

		if (GameManager.Instance != null &&
			GameManager.Instance.IsGameplayBlocked)
		{
			return;
		}

		if (Time.time < nextDamageTime)
		{
			return;
		}

		DamageSequence++;shieldRechargeAt=Time.time+8f;shieldTick=0;
        int absorbed=Mathf.Min(CurrentShield,damage);CurrentShield-=absorbed;
        int lost = Mathf.Min(CurrentHealth, damage-absorbed);
		CurrentHealth -= lost;
		if(lost>0){DamageTakenCount++; GateFeedback.Hurt(transform.position, lost); CombatFeedbackFX.ShowDamageFlash(); RiftRelicSystem.OnPlayerDamaged(this);}
        else KnightRecoveryEffect.Show(transform,absorbed,"방어");
        if (feedback != null) feedback.NotifyChange(true);
        if(hitAudio!=null && hitAudio.enabled && hitAudio.gameObject.activeInHierarchy)hitAudio.Play();if(expeditionHUD!=null)expeditionHUD.Hit();

		nextDamageTime = Time.time + invincibleDuration;
		if (CurrentHealth > 0 && ArenaFloorVisual.Active != null && ArenaFloorVisual.Active.Region == 2)
			PlayerFrostStatus.ApplyFrostFromDamage(this);

		Debug.Log($"Player HP: {CurrentHealth}");

		if (GameManager.Instance != null)
		{
			GameManager.Instance.RefreshHealthUI();

			if (CurrentHealth <= 0)
			{
				GameManager.Instance.FinishGame(false);
			}
		}
	}

	// 추가 1: 현재 체력 회복
	public void Heal(int amount)
	{
		if (amount <= 0 || CurrentHealth <= 0)
		{
			return;
		}

		if (GameManager.Instance != null &&
			(GameManager.Instance.IsGameOver || GameManager.Instance.IsPaused))
		{
			return;
		}

		int previousHealth = CurrentHealth;
        CurrentHealth = Mathf.Min(
			CurrentHealth + amount,
			maxHealth
		);
        if (CurrentHealth > previousHealth && feedback != null) feedback.NotifyChange(false);

		if (GameManager.Instance != null)
		{
			GameManager.Instance.RefreshHealthUI();
		}
	}

	// 추가 2: 최대 체력과 현재 체력을 함께 증가
	public void IncreaseMaxHealth(int amount)
	{
		if (amount <= 0 || CurrentHealth <= 0)
		{
			return;
		}

		if (GameManager.Instance != null &&
			(GameManager.Instance.IsGameOver || GameManager.Instance.IsPaused))
		{
			return;
		}

		maxHealth += amount;
		CurrentHealth += amount;
        if (feedback != null) feedback.NotifyChange(false);

		if (GameManager.Instance != null)
		{
			GameManager.Instance.RefreshHealthUI();
		}
	}
}

