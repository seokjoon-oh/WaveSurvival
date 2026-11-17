using UnityEngine;

public class PlayerAutoAttack : MonoBehaviour
{
	[SerializeField] private Bullet bulletPrefab;
	[SerializeField] private float attackInterval = 0.6f;
	[SerializeField] private float attackRange = 7f;
	[SerializeField] private int attackDamage = 1;

	private float attackTimer;
	public int AttackDamage => attackDamage;

	void Update()
	{
		if (GameManager.Instance != null &&
			GameManager.Instance.IsGameplayBlocked)
		{
			return;
		}

		attackTimer -= Time.deltaTime;

		if (attackTimer > 0f) return;

		EnemyChase target = FindNearestEnemy();

		if (target == null) return;

		Bullet newBullet = Instantiate(
			bulletPrefab,
			transform.position,
			Quaternion.identity
		);

		newBullet.SetTarget(target);
		newBullet.SetDamage(attackDamage);

		attackTimer = attackInterval;
	}

	private EnemyChase FindNearestEnemy()
	{
		EnemyChase[] enemies = FindObjectsByType<EnemyChase>();

		EnemyChase nearest = null;
		float nearestDistance = attackRange;

		foreach (EnemyChase enemy in enemies)
		{
			float distance = Vector2.Distance(
				transform.position,
				enemy.transform.position
			);

			if (distance < nearestDistance)
			{
				nearest = enemy;
				nearestDistance = distance; // 현재까지 찾은 적보다 가까우면 공격 대상으로 갱신

			}
		}

		return nearest;
	}

	public void IncreaseAttackDamage(int amount)
	{
		if (amount <= 0)
		{
			return;
		}

		attackDamage += amount;
	}
}