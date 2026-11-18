using System.Linq;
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

	private bool linear; private Vector2 direction; private int hitsLeft;
	readonly System.Collections.Generic.HashSet<EnemyChase> struck = new System.Collections.Generic.HashSet<EnemyChase>();
	public void Launch(Vector2 d, int hits) { linear = true; direction = d.normalized; hitsLeft = Mathf.Max(1, hits); }
	void Fly()
	{
		Vector2 a = transform.position, b = a + direction * speed * Time.deltaTime; float len = (b - a).magnitude;
		while (hitsLeft > 0)
		{
			EnemyChase nearest = null; float first = float.PositiveInfinity;
			foreach (var e in EnemyChase.Live)
			{
				if (!e || !e.IsAlive || struck.Contains(e)) continue;
				Vector2 diff = (Vector2)e.transform.position - a;
				float along = Vector2.Dot(diff, direction), perp = diff.sqrMagnitude - along * along;
				float rr = hitRadius * hitRadius;
				if (perp > rr) continue;
				float half = Mathf.Sqrt(Mathf.Max(0, rr - perp)), entry = Mathf.Max(0, along - half);
				if (along + half < 0 || entry > len || entry >= first) continue;
				nearest = e; first = entry;
			}
			if (!nearest) break;
			struck.Add(nearest); nearest.TakeDamage(damage); hitsLeft--;
		}
		transform.position = new Vector3(b.x, b.y, transform.position.z);
		if (hitsLeft == 0) Destroy(gameObject);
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

		if (linear) { Fly(); return; }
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
