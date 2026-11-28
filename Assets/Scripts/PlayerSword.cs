using UnityEngine;

[RequireComponent(typeof(PlayerAutoAttack))]
public class PlayerSword : MonoBehaviour
{
	[SerializeField] private Transform swordPivot;

	[SerializeField] private float attackRange = 1.5f;
	[SerializeField] private float attackInterval = 1f;
	[SerializeField] private float swingDuration = 0.25f;
	[SerializeField] private float swingAngle = 120f;

	[SerializeField] private int baseDamage = 3;

	private PlayerAutoAttack playerAttack;
	private EnemyChase swingTarget;

	private float attackTimer;
	private float swingTimer;
	private float aimAngle;
	private float startAngle;
	private int swingSign = 1;
	[SerializeField] private AudioClip slashSound;
	[SerializeField] private AudioClip impactSound;
	private AudioSource swordAudio;

	private bool isSwinging;
	private bool damageApplied;
	private bool slashPlayed;

	public bool IsOwned { get; private set; }

	public bool CanUnlock =>
		enabled &&
		gameObject.activeInHierarchy &&
		swordPivot != null &&
		playerAttack != null &&
		!IsOwned;

	private bool IsBlocked =>
		GameManager.Instance == null ||
		GameManager.Instance.IsGameplayBlocked;

	private void Awake()
	{
		playerAttack = GetComponent<PlayerAutoAttack>();
		swordAudio = gameObject.AddComponent<AudioSource>();
		swordAudio.playOnAwake = false;
		swordAudio.spatialBlend = 0f;
		IsOwned = false;

		if (swordPivot != null)
		{
			swordPivot.gameObject.SetActive(false);
		}
	}

	private void Start()
	{
		if (swordPivot == null)
		{
			Debug.LogError("PlayerSword: Assign Sword Pivot.");
			enabled = false;
		}
	}

	public void UnlockSword()
	{
		if (!CanUnlock || IsBlocked)
		{
			return;
		}

		IsOwned = true;
		attackTimer = 0f;

		swordPivot.localRotation = Quaternion.identity;
		swordPivot.gameObject.SetActive(true);
	}

	private void Update()
	{
		if (!IsOwned || IsBlocked || swordPivot == null)
		{
			return;
		}

		if (isSwinging)
		{
			UpdateSwing();
			return;
		}

		attackTimer -= Time.deltaTime;

		if (attackTimer > 0f)
		{
			return;
		}

		EnemyChase target = FindNearestEnemy();

		if (target == null)
		{
			return;
		}

		BeginSwing(target);
	}

	private EnemyChase FindNearestEnemy()
	{
		EnemyChase[] enemies = FindObjectsByType<EnemyChase>();

		EnemyChase nearest = null;
		float nearestDistance = attackRange;

		foreach (EnemyChase enemy in enemies)
		{
			if (enemy == null)
			{
				continue;
			}

			float distance = Vector2.Distance(
				transform.position,
				enemy.transform.position
			);

			if (distance <= nearestDistance)
			{
				nearest = enemy;
				nearestDistance = distance;
			}
		}

		return nearest;
	}

	private void BeginSwing(EnemyChase target)
	{
		swingTarget = target;

		Vector2 direction =
			target.transform.position - transform.position;

		aimAngle =
			Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

		swingTimer = 0f;
		damageApplied = false;
		slashPlayed = false;
		isSwinging = true;

		startAngle = swordPivot.eulerAngles.z;
	}

	private void UpdateSwing()
	{
		swingTimer += Time.deltaTime;

		float progress = Mathf.Clamp01(
			swingTimer / Mathf.Max(0.01f, swingDuration)
		);

		float half = swingAngle * 0.5f * swingSign;
		float angle;
		if (progress < 0.3f)
		{
			if (swingTarget != null)
			{
				Vector2 dir = swingTarget.transform.position - swordPivot.position;
				if (dir.sqrMagnitude > 0.0001f) aimAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
			}
			angle = Mathf.LerpAngle(startAngle, aimAngle - half, Mathf.SmoothStep(0f, 1f, progress / 0.3f));
		}
		else
		{
			float t = Mathf.Clamp01((progress - 0.3f) / 0.5f);
			angle = aimAngle + Mathf.Lerp(-half, half, Mathf.SmoothStep(0f, 1f, t));
			if (!slashPlayed) { slashPlayed = true; if (slashSound) swordAudio.PlayOneShot(slashSound, 0.45f); }
		}
		SetSwordAngle(angle);

		// Apply damage only once, halfway through the swing.
		if (!damageApplied && progress >= 0.55f)
		{
			damageApplied = true;
			ApplyDamage();
		}

		if (progress >= 1f)
		{
			isSwinging = false;
			swingTarget = null;
			attackTimer = attackInterval;
			swingSign = -swingSign;
		}
	}

	private void ApplyDamage()
	{
		if (swingTarget == null)
		{
			return;
		}

		float distance = Vector2.Distance(
			transform.position,
			swingTarget.transform.position
		);

		if (distance > attackRange)
		{
			return;
		}

		int upgradeBonus =
			Mathf.Max(0, playerAttack.AttackDamage / CombatNumbers.Scale - 1);

		int damage = baseDamage + upgradeBonus;

		swingTarget.TakeDamage(CombatNumbers.FromLegacy(damage));
		if (impactSound) swordAudio.PlayOneShot(impactSound, 0.65f);

		Debug.Log($"Sword hit: {damage} damage");
	}

	private void SetSwordAngle(float angle)
	{
		swordPivot.rotation = Quaternion.Euler(0f, 0f, angle);
	}
}
