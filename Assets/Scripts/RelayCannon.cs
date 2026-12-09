using UnityEngine;

// An installed turret gains a mortar shot while the player holds its support zone.
public class RelayCannon : MonoBehaviour
{
	[SerializeField] private float supportRadius = 3f, range = 6f, blastRadius = 1.3f, interval = 3.5f;
	[SerializeField] private int damage = 4;
	[SerializeField] private AudioClip boom;
	private Transform player;
	private AudioSource source;
	private SpriteRenderer shell, ring;
	private static Sprite disk, outline;
	private Vector3 landing;
	private float cooldown, flight = -1, fade;
	private readonly System.Collections.Generic.List<EnemyChase> blastTargets = new System.Collections.Generic.List<EnemyChase>(16);
	private bool blocked => GameManager.Instance && GameManager.Instance.IsGameplayBlocked;
	void Start()
	{
		var p = GameObject.FindGameObjectWithTag("Player"); if (p) player = p.transform;
		source = gameObject.AddComponent<AudioSource>(); source.playOnAwake = false;
		if (!disk) disk = MakeSprite(false); if (!outline) outline = MakeSprite(true);
		shell = Effect("Shell", disk, new Color(1, .67f, .18f)); ring = Effect("Landing", outline, new Color(1, .64f, .17f));
		var zone = Effect("Support zone", outline, new Color(.3f, .8f, 1, .14f));
		zone.transform.localScale = Vector3.one * supportRadius * 2; zone.sortingOrder = -1; zone.enabled = true;
		cooldown = .5f;
	}
	static Sprite MakeSprite(bool rim)
	{
		const int n = 32;
		var tex = new Texture2D(n, n, TextureFormat.RGBA32, false); tex.filterMode = FilterMode.Point;
		for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
			{
				float d = new Vector2(x - 15.5f, y - 15.5f).magnitude;
				tex.SetPixel(x, y, d <= 15.5f && (!rim || d >= 13) ? Color.white : Color.clear);
			}
		tex.Apply(); return Sprite.Create(tex, new Rect(0, 0, n, n), Vector2.one * .5f, n);
	}
	SpriteRenderer Effect(string label, Sprite sprite, Color tint)
	{
		var go = new GameObject(label); go.transform.SetParent(transform, false);
		var r = go.AddComponent<SpriteRenderer>(); r.sprite = sprite; r.color = tint; r.sortingOrder = 12; r.enabled = false; return r;
	}
	void Update()
	{
		if (blocked || !player) return;
		float dt = Time.deltaTime;
		if (flight >= 0)
		{
			flight += dt; float t = Mathf.Clamp01(flight / .45f);
			shell.transform.position = Vector3.Lerp(transform.position, landing, t) + Vector3.up * (4 * t * (1 - t) * .7f);
			if (t >= 1)
			{
				flight = -1; shell.enabled = false; fade = .16f;
				float r2 = blastRadius * blastRadius;
				blastTargets.Clear();
				var live = EnemyChase.Live;
				for (int i = 0; i < live.Count; i++)
				{
					var e = live[i];
					if (e && e.IsAlive && ((Vector2)(e.transform.position - landing)).sqrMagnitude <= r2) blastTargets.Add(e);
				}
				for (int i = 0; i < blastTargets.Count; i++)
				{
					var e = blastTargets[i];
					if (e && e.IsAlive) e.TakeDamage(CombatNumbers.FromLegacy(damage));
				}
				blastTargets.Clear();
				if (boom) source.PlayOneShot(boom, .45f);
			}
			return;
		}
		if (fade > 0) { fade -= dt; ring.color = new Color(1, .86f, .5f, Mathf.Clamp01(fade / .16f)); if (fade <= 0) ring.enabled = false; }
		cooldown -= dt;
		if (cooldown > 0 || Vector2.Distance(player.position, transform.position) > supportRadius) return;
		EnemyChase target = null; float closest = range * range;
		foreach (var e in EnemyChase.Live)
		{
			if (!e || !e.IsAlive) continue;
			float d = ((Vector2)(e.transform.position - transform.position)).sqrMagnitude;
			if (d <= closest) { closest = d; target = e; }
		}
		if (!target) { cooldown = .12f; return; }
		landing = target.transform.position; flight = 0; cooldown = interval;
		shell.transform.position = transform.position; shell.transform.localScale = Vector3.one * .22f; shell.enabled = true;
		ring.transform.position = landing; ring.transform.localScale = Vector3.one * blastRadius * 2; ring.color = new Color(1, .65f, .2f, .45f); ring.enabled = true;
	}
}
