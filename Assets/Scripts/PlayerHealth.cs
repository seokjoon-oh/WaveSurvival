using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
	[SerializeField] private int maxHealth = 5;
	[SerializeField] private float invincibleDuration = 1f;

	public int CurrentHealth { get; private set; }
	public int MaxHealth => maxHealth;

	private float nextDamageTime;
    private PlayerVitalsFeedback feedback;
    private PlayerHitAudio hitAudio;
    private ExpeditionHUD expeditionHUD;

	// Called only when choosing the starting class, before combat begins.
	public void SetStartingHealth(int value)
	{
		maxHealth = Mathf.Max(1, value);
		CurrentHealth = maxHealth;
		nextDamageTime = 0f;
		if (GameManager.Instance != null) GameManager.Instance.RefreshHealthUI();
	}

	private void Awake()
	{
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

		int lost = Mathf.Min(CurrentHealth, damage);
		CurrentHealth -= lost;
		GateFeedback.Hurt(transform.position, lost);
        if (feedback != null) feedback.NotifyChange(true);
        if(hitAudio!=null)hitAudio.Play();if(expeditionHUD!=null)expeditionHUD.Hit();

		nextDamageTime = Time.time + invincibleDuration;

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

