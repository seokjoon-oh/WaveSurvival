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
	private int tier;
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
		int n = Mathf.Min(targets.Count, 1 + Mathf.Min(2, tier));
		for (int i = 0; i < n; i++)
		{
			Bullet bullet = Instantiate(bulletPrefab, transform.position, Quaternion.identity);
			bullet.SetTarget(targets[i]); bullet.SetDamage(attackDamage);
			bullet.transform.localScale *= 1 + .18f * tier;
			bullet.SetHitRadius(.2f * (1 + .18f * tier));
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
		tier = Mathf.Min(3, tier + 1);
	}
}
