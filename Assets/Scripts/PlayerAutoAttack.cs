using UnityEngine;

public class PlayerAutoAttack : MonoBehaviour
{
	[SerializeField] private Bullet bulletPrefab;
	[SerializeField] private float attackInterval = 0.6f;
	[SerializeField] private float attackRange = 7f;
	[SerializeField] private int attackDamage = 1;

	private float attackTimer;
	public int AttackDamage => attackDamage;

	[SerializeField] private AudioClip gunShot;
	private AudioSource audioOut;
	public int Caliber { get; private set; }
	public int Spread { get; private set; }
	public void AddCaliber()
	{
		Caliber++;
	}

	public void AddSpread()
	{
		Spread++;
	}
	private readonly System.Collections.Generic.List<EnemyChase> targets = new System.Collections.Generic.List<EnemyChase>();
	void Awake() { audioOut = gameObject.AddComponent<AudioSource>(); audioOut.playOnAwake = false; }
	void Update()
	{
		if (!bulletPrefab || (GameManager.Instance && GameManager.Instance.IsGameplayBlocked)) return;
		attackTimer -= Time.deltaTime;
		if (attackTimer > 0) return;
		targets.Clear();
		foreach (var e in EnemyChase.Live)
			if (e && e.IsAlive && ((Vector2)(e.transform.position - transform.position)).sqrMagnitude <= attackRange * attackRange) targets.Add(e);
		if (targets.Count == 0) { attackTimer = .06f; return; }
		targets.Sort((a, b) => (a.transform.position - transform.position).sqrMagnitude.CompareTo((b.transform.position - transform.position).sqrMagnitude));
		int n = 1 + Spread;
		Vector2 dir = (targets[0].transform.position - transform.position).normalized;
		if (dir.sqrMagnitude < .01f) dir = Vector2.right;
		for (int i = 0; i < n; i++)
		{
			// The first bullet always aims at the selected enemy.
			// 첫 탄환은 정면, 추가 탄환은 좌우로 번갈아 발사.
			int pair = (i + 1) / 2;

			// 탄환이 많아져도 전체 사격 범위는 좌우 80도 안에 유지.
			int maxPairs = Mathf.Max(1, Mathf.CeilToInt((n - 1) / 2f));
			float angleStep = Mathf.Min(16f, 80f / maxPairs);

			float offset = i == 0
				? 0f
				: pair * angleStep * (i % 2 == 1 ? 1f : -1f);
			Vector2 shot = Quaternion.Euler(0, 0, offset) * (Vector3)dir;
			Bullet bullet = Instantiate(bulletPrefab, transform.position, Quaternion.identity);
			bullet.SetDamage(attackDamage);
			bullet.transform.localScale *= 1 + .35f * Caliber;
			bullet.SetHitRadius(.22f + .09f * Caliber);
			bullet.Launch(shot, 1 + Caliber);
		}
		if (gunShot) audioOut.PlayOneShot(gunShot, .35f);
		attackTimer = attackInterval;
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
