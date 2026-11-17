using UnityEngine;

public class EnemyChase : MonoBehaviour
{
	[SerializeField] private float moveSpeed = 2f;
	[SerializeField] private int maxHealth = 10;

	[SerializeField] private int contactDamage = 1;
	[SerializeField] private float attackDistance = 0.7f;
	[SerializeField] private float stopDistance = 0.5f;

	// 적 한 마리를 처치했을 때 지급할 골드
	[SerializeField] private int goldReward = 10;

	private Transform player;
	private PlayerHealth playerHealth;
	private PlayerWallet playerWallet;

	private int currentHealth;
	private bool isDead;

	private void Awake()
	{
		currentHealth = maxHealth;
		isDead = false;
	}

	private void Start()
	{
		GameObject playerObject =
			GameObject.FindGameObjectWithTag("Player");

		if (playerObject != null)
		{
			player = playerObject.transform;

			playerHealth =
				playerObject.GetComponent<PlayerHealth>();

			playerWallet =
				playerObject.GetComponent<PlayerWallet>();
		}
	}

	private void Update()
	{
		if (isDead)
		{
			return;
		}

		if (GameManager.Instance != null &&
			GameManager.Instance.IsGameOver)
		{
			return;
		}

		if (player == null)
		{
			return;
		}

		Vector2 offset =
			(Vector2)(player.position - transform.position);

		float distance = offset.magnitude;

		if (distance > stopDistance)
		{
			Vector2 direction = offset.normalized;

			transform.position +=
				(Vector3)(direction * moveSpeed * Time.deltaTime);
		}

		if (distance <= attackDistance && playerHealth != null)
		{
			playerHealth.TakeDamage(contactDamage);
		}
	}

	public void TakeDamage(int damage)
	{
		if (isDead || currentHealth <= 0 || damage <= 0)
		{
			return;
		}

		if (GameManager.Instance != null &&
			GameManager.Instance.IsGameOver)
		{
			return;
		}

		currentHealth -= damage;

		if (currentHealth <= 0)
		{
			Die();
		}
	}

	private void Die()
	{
		if (isDead)
		{
			return;
		}

		// 보상 지급 전에 사망 상태로 바꿔 중복 처리를 막는다.
		isDead = true;

		if (playerWallet != null)
		{
			playerWallet.AddGold(goldReward);
		}

		Destroy(gameObject);
	}
}