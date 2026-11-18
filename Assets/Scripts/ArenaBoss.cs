using UnityEngine;

[RequireComponent(typeof(EnemyChase))]
public class ArenaBoss : MonoBehaviour
{
	[SerializeField, Min(.1f)] float chaseSpeed = 3.5f;
	[SerializeField, Min(1f)] float frenzySeconds = 9f;
	[SerializeField] bool logPatterns = false;
	enum Attack { Dash, Slash, Volley, Slam }
	enum Step { Approach, Tell, Travel, Recover }
	Attack attack;
	Step step;
	PlayerHealth hero;
	EnemyChase bossHealth;
	Material ink;
	readonly LineRenderer[] lines = new LineRenderer[3];
	readonly Vector2[] centers = new Vector2[3];
	Vector2 origin, destination, lastHero, aimDir;
	int cycle, extra, count;
	float clock, age, duration, radius;
	bool frenzy, hit;
	const float width = .95f;
	Vector2 Pos => transform.position;
	void Start()
	{
		var p = GameObject.FindGameObjectWithTag("Player");
		if (!p || !p.TryGetComponent(out hero)) { enabled = false; return; }
		bossHealth = GetComponent<EnemyChase>();

		Shader shader = Shader.Find("Sprites/Default");
		if (shader)
		{
			ink = new Material(shader);
		}

		InitPose();
		lastHero = p.transform.position;
		for (int i = 0; i < lines.Length; i++)
		{
			var go = new GameObject("Boss warning " + i);
			go.transform.SetParent(transform, false);
			var l = lines[i] = go.AddComponent<LineRenderer>();
			if (ink) l.sharedMaterial = ink;
			l.useWorldSpace = true; l.sortingOrder = 20; l.enabled = false;
		}
	}
	void Move(Vector2 p) { transform.position = new Vector3(p.x, p.y, transform.position.z); }
	void Hide() { foreach (var l in lines) if (l) l.enabled = false; }
	void SetStep(Step s) { step = s; clock = 0; }
	void Update()
	{
		if (!hero || (GameManager.Instance && GameManager.Instance.IsGameplayBlocked)) return;
		float dt = Time.deltaTime;
		if (dt <= 0) return;
		Vector2 target = hero.transform.position;
		Vector2 delta = target - lastHero;
		if (delta.sqrMagnitude > .000001f) aimDir = delta.normalized;
		lastHero = target;
		age += dt; clock += dt;
		switch (step)
		{
			case Step.Approach:
				Move(Vector2.MoveTowards(Pos, target, chaseSpeed * dt));
				if (clock >= (frenzy ? 0.35f : 0.5f))
				{
					// 체력이 절반 이하이거나 일정 시간이 지나면 강화 상태로 전환.
					// 한 번 강화되면 전투가 끝날 때까지 유지.
					frenzy = frenzy
						|| (bossHealth != null && bossHealth.HealthRatio <= 0.5f)
						|| age >= frenzySeconds;

					attack = (Attack)(cycle % 4);
					cycle++;

					// 강화 상태에서는 첫 돌진 이후 두 번 더 돌진.
					extra = frenzy && attack == Attack.Dash ? 2 : 0;

					Begin(target);
				}
				break;
			case Step.Tell:
				if (clock < duration) break;
				if (attack == Attack.Dash || attack == Attack.Slash) { SetStep(Step.Travel); break; }
				for (int i = 0; i < count; i++)
				{
					if (Vector2.Distance(target, centers[i]) <= radius)
					{
						hero.TakeDamage(attack == Attack.Slam ? 2 : 1); break;
					}
				}
				Hide(); SetStep(Step.Recover); break;
			case Step.Travel:
				if (attack == Attack.Slash)
				{
					float now = Mathf.Lerp(-65, 65, clock / .32f), prev = Mathf.Lerp(-65, 65, (clock - dt) / .32f);
					Vector2 offset = target - origin;
					float angle = Vector2.SignedAngle(Ray(0), offset);
					if (!hit && offset.magnitude <= reach && angle >= prev - 7 && angle <= now + 7) { hit = true; hero.TakeDamage(2); }
					if (clock >= .32f) { Hide(); SetStep(Step.Recover); }
					break;
				}
				Vector2 from = Pos, to = Vector2.Lerp(origin, destination, clock / .38f);
				Move(to);
				Vector2 seg = to - from;
				float along = Mathf.Clamp01(Vector2.Dot(target - from, seg) / Mathf.Max(.000001f, seg.sqrMagnitude));
				if (!hit && Vector2.Distance(target, from + seg * along) <= width * .5f) { hit = true; hero.TakeDamage(1); }
				if (clock >= .38f)
				{
					Hide();
					if (extra > 0) { extra--; Begin(target); } else SetStep(Step.Recover);
				}
				break;
			case Step.Recover:
				if (clock >= (frenzy ? 0.3f : 0.55f))
				{
					SetStep(Step.Approach);
				}
				break;
		}
	}
	void Begin(Vector2 target)
	{
		Hide(); origin = Pos; hit = false; SetStep(Step.Tell);
		Vector2 dir = (target - origin).normalized;
		if (dir.sqrMagnitude < .01f) dir = Vector2.right;
		facing = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
		if (attack == Attack.Slash)
		{
			duration = .65f;
			var l = Wire(0, false, .065f, new Color(1, .78f, .26f));
			l.positionCount = 27; l.SetPosition(0, origin); l.SetPosition(26, origin);
			for (int k = 0; k < 25; k++) l.SetPosition(k + 1, origin + Ray(-65 + 130f * k / 24) * reach);
		}
		else if (attack == Attack.Dash)
		{
			destination = origin + dir * Mathf.Min(8f, Vector2.Distance(origin, target) + .7f);
			duration = frenzy ? 0.48f : .65f;
			var l = Wire(0, false, width, new Color(1, .55f, .12f, .65f));
			l.positionCount = 2; l.SetPosition(0, origin); l.SetPosition(1, destination);
		}
		else if (attack == Attack.Volley)
		{
			Vector2 forward = aimDir.sqrMagnitude > .5f ? aimDir : dir;
			radius = 1.05f; count = frenzy ? 3 : 2; duration = .85f;
			centers[0] = target; centers[1] = target + forward * 1.65f;
			centers[2] = target + forward * 3.3f;
			for (int i = 0; i < count; i++) Ring(i, centers[i], radius, new Color(1, .25f, .65f));
		}
		else
		{
			// If kited, place a remote slam at the last seen position.
			centers[0] = Vector2.Distance(origin, target) < 2.4f ? origin : target;
			radius = frenzy ? 2.35f : 2f; count = 1; duration = frenzy ? 0.75f : .9f;
			Ring(0, centers[0], radius, new Color(1, .45f, .1f));
		}
		if (logPatterns) Debug.Log($"Boss: {attack} / {(frenzy ? "Frenzy" : "Normal")}", this);
	}
	LineRenderer Wire(int i, bool loop, float w, Color c)
	{
		var l = lines[i]; l.enabled = true; l.loop = loop; l.startWidth = l.endWidth = w; l.startColor = l.endColor = c; return l;
	}
	void Ring(int i, Vector2 c, float r, Color color)
	{
		var l = Wire(i, true, .075f, color); l.positionCount = 64;
		for (int k = 0; k < 64; k++) { float a = k * Mathf.PI / 32f; l.SetPosition(k, c + r * new Vector2(Mathf.Cos(a), Mathf.Sin(a))); }
	}
	[SerializeField] Transform bodyArt;
	[SerializeField] Transform weaponGrip;
	[SerializeField, Min(.5f)] float reach = 2.3f;
	Vector3 bodyPos, bodyScale; Quaternion bodyRot; float facing;
	Vector2 Ray(float offset) { float r = (facing + offset) * Mathf.Deg2Rad; return new Vector2(Mathf.Cos(r), Mathf.Sin(r)); }
	void InitPose()
	{
		if (!bodyArt) bodyArt = transform.Find("Visual/Body");
		if (bodyArt) { bodyPos = bodyArt.localPosition; bodyScale = bodyArt.localScale; bodyRot = bodyArt.localRotation; }
		if (!weaponGrip)
		{
			weaponGrip = new GameObject("Gate blade").transform;
			weaponGrip.SetParent(transform, false);
			BladeLine("Hilt", 0, .36f, .13f, new Color(.48f, .28f, .12f));
			BladeLine("Guard", .35f, .52f, .48f, new Color(1, .75f, .32f));
			BladeLine("Blade", .48f, reach, .23f, new Color(.78f, .88f, .94f), .025f);
		}
	}
	void BladeLine(string label, float a, float b, float wide, Color tint, float tip = -1)
	{
		var part = new GameObject(label); part.transform.SetParent(weaponGrip, false);
		var l = part.AddComponent<LineRenderer>(); if (ink) l.sharedMaterial = ink;
		l.useWorldSpace = false; l.positionCount = 2; l.sortingOrder = 12;
		float scale = Mathf.Max(.001f, Mathf.Abs(transform.lossyScale.x));
		l.SetPosition(0, new Vector3(a / scale, 0)); l.SetPosition(1, new Vector3(b / scale, 0));
		l.startWidth = wide / scale; l.endWidth = (tip < 0 ? wide : tip) / scale; l.startColor = l.endColor = tint;
	}
	void LateUpdate()
	{
		if (!hero || !weaponGrip || (GameManager.Instance && GameManager.Instance.IsGameplayBlocked)) return;
		float phase = step == Step.Tell ? Mathf.Clamp01(clock / Mathf.Max(.01f, duration)) : 0;
		Vector2 dir = Ray(0); float lean = 0, squat = 0, lift = 0, angle = facing;
		if (step == Step.Approach)
		{
			Vector2 d = (Vector2)hero.transform.position - Pos;
			facing = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; angle = facing + 25;
			lift = .035f * Mathf.Abs(Mathf.Sin(age * 9));
		}
		else if (step == Step.Tell)
		{
			lean = -.18f * phase; squat = .09f * phase;
			angle = facing + (attack == Attack.Slash ? -65 : attack == Attack.Slam ? 85 : attack == Attack.Volley ? 55 : 12) * phase;
		}
		else if (step == Step.Travel)
		{
			lean = attack == Attack.Dash ? .28f : .16f;
			angle = facing + (attack == Attack.Slash ? Mathf.Lerp(-65, 65, clock / .32f) : 0);
		}
		else
		{
			var ease = Mathf.Exp(-clock * 8); angle = facing + (attack == Attack.Slash ? 65 : 0) * ease;
			squat = .13f * ease;
		}
		if (bodyArt)
		{
			bodyArt.localPosition = bodyPos + (Vector3)(dir * lean) + Vector3.up * lift;
			bodyArt.localRotation = bodyRot * Quaternion.Euler(0, 0, -dir.x * lean * 55);
			bodyArt.localScale = Vector3.Scale(bodyScale, new Vector3(1 + squat, 1 - squat, 1));
		}
		weaponGrip.rotation = Quaternion.Euler(0, 0, angle);
	}
	void OnDestroy() { if (ink) Destroy(ink); }
}
