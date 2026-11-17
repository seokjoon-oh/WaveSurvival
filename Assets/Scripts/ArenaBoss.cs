using UnityEngine;

[RequireComponent(typeof(EnemyChase))]
public class ArenaBoss : MonoBehaviour
{
	[SerializeField, Min(.1f)] float chaseSpeed = 3.5f;
	[SerializeField, Min(1f)] float frenzySeconds = 9f;
	[SerializeField] bool logPatterns = false;
	enum Attack { Dash, Volley, Slam }
	enum Step { Approach, Tell, Travel, Recover }
	Attack attack;
	Step step;
	PlayerHealth hero;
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
		lastHero = p.transform.position;
		Shader shader = Shader.Find("Sprites/Default");
		if (shader) ink = new Material(shader);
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
				if (clock >= .65f)
				{
					frenzy = age >= frenzySeconds;
					attack = (Attack)(cycle % 3); cycle++;
					extra = frenzy && attack == Attack.Dash ? 1 : 0;
					Begin(target);
				}
				break;
			case Step.Tell:
				if (clock < duration) break;
				if (attack == Attack.Dash) { SetStep(Step.Travel); break; }
				for (int i = 0; i < count; i++)
				{
					if (Vector2.Distance(target, centers[i]) <= radius)
					{
						hero.TakeDamage(attack == Attack.Slam ? 2 : 1); break;
					}
				}
				Hide(); SetStep(Step.Recover); break;
			case Step.Travel:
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
				if (clock >= (frenzy ? 0.42f : .7f)) SetStep(Step.Approach);
				break;
		}
	}
	void Begin(Vector2 target)
	{
		Hide(); origin = Pos; hit = false; SetStep(Step.Tell);
		Vector2 dir = (target - origin).normalized;
		if (dir.sqrMagnitude < .01f) dir = Vector2.right;
		if (attack == Attack.Dash)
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
	void OnDestroy() { if (ink) Destroy(ink); }
}
