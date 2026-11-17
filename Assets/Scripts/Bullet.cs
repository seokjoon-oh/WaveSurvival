using UnityEngine;

public class Bullet : MonoBehaviour
{
	[SerializeField] private float speed = 9f;
	[SerializeField] private int damage = 1;

	private EnemyChase target;

	public void SetTarget(EnemyChase newTarget)
	{
		target = newTarget;
	}

	public void SetDamage(int newDamage)
	{
		damage = Mathf.Max(1, newDamage);
	}

	void Start()
	{
		Destroy(gameObject, 3f);
	}

	void Update()
	{
		if (GameManager.Instance != null &&
			GameManager.Instance.IsGameOver)
		{
			return;
		}

		// 이 아래는 기존 코드 그대로
		if (target == null)
		{
			Destroy(gameObject);
			return;
		}

		Vector3 targetPosition = target.transform.position;
		Vector3 direction =
			(targetPosition - transform.position).normalized;

		transform.position +=
			direction * speed * Time.deltaTime;

		if (Vector2.Distance(transform.position, targetPosition) < 0.2f)
		{
			target.TakeDamage(damage);
			Destroy(gameObject);
		}
	}
}