using UnityEngine;

public class Bullet : MonoBehaviour
{
	[SerializeField] private float speed = 9f;
	[SerializeField] private int damage = 1;

	private EnemyChase target;
	private float hitRadius = .2f;
	public void SetHitRadius(float r) { hitRadius = r; }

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
			GameManager.Instance.IsGameplayBlocked)
		{
			return;
		}

		// 이 아래는 기존 코드 그대로
		if (target == null || !target.IsAlive)
		{
			Destroy(gameObject);
			return;
		}

		Vector3 targetPosition = target.transform.position;
		transform.position = Vector3.MoveTowards(transform.position, targetPosition, speed * Time.deltaTime);
		if (Vector2.Distance(transform.position, targetPosition) <= hitRadius)
		{
			target.TakeDamage(damage);
			Destroy(gameObject);
		}
	}
}
