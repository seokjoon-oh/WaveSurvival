using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(EnemyChase))]
public class ArenaBoss : MonoBehaviour
{
    [SerializeField, Min(.1f)] float chaseSpeed = 3.5f;
    [SerializeField, Min(1f)] float frenzySeconds = 9f;
    [SerializeField] bool logPatterns = false;
    enum Attack { Dash, Slash, Volley, Slam, Fan, Nova }
    enum Step { Approach, Tell, Travel, Recover }
    Attack attack;
    Step step;
    PlayerHealth hero;
    EnemyChase bossHealth;
    Material ink;
    readonly List<CombatTelegraph> warnings = new List<CombatTelegraph>(20);
    readonly Vector2[] centers = new Vector2[3];
    Vector2 origin, destination, lastHero, aimDir;
    int cycle, extra, count;
    int lastAttack = -1;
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
        if (shader) ink = new Material(shader);
        InitPose(); lastHero = p.transform.position;
    }
    public bool IsApproaching => step == Step.Approach;
    void Move(Vector2 p) { transform.position = TerrainCollision.Move(transform.position,new Vector3(p.x,p.y,transform.position.z),.9f); }
    Vector3 World(Vector2 p) { return new Vector3(p.x,p.y,transform.position.z); }
    void Hide()
    {
        foreach (var warning in warnings) if (warning != null) Destroy(warning.gameObject);
        warnings.Clear();
    }
    void Impact()
    {
        foreach (var warning in warnings) if (warning != null) warning.Impact();
        warnings.Clear(); // brief impacts own their remaining lifetime
    }
    void Progress()
    {
        float progress = Mathf.Clamp01(clock / Mathf.Max(.01f,duration));
        foreach (var warning in warnings) if (warning != null) warning.SetProgress(progress);
    }
    void SetStep(Step s) { step = s; clock = 0; }
    void Update()
    {
        if (!hero || (bossHealth != null && !bossHealth.IsAlive)) { Hide(); return; }
        if (GameManager.Instance && GameManager.Instance.IsGameplayBlocked) return;
        float dt = Time.deltaTime;
        if (dt <= 0) return;
        Vector2 target = hero.transform.position;
        Vector2 delta = target - lastHero;
        if (delta.sqrMagnitude > .000001f) aimDir = delta.normalized;
        lastHero = target; age += dt; clock += dt;
        switch (step)
        {
            case Step.Approach:
                Move(Vector2.MoveTowards(Pos,target,chaseSpeed * dt));
                if (Vector2.Distance(Pos,target) > 8.5f) { clock = 0; age -= dt; break; }
                if (clock >= (frenzy ? .35f : .5f))
                {
                    frenzy = frenzy || (bossHealth != null && bossHealth.HealthRatio <= .5f) || age >= frenzySeconds;
                    var options = new List<Attack>();
                    for (int k = 0; k < 6; k++)
                        if (k != lastAttack && (k != (int)Attack.Slash || Vector2.Distance(Pos,target) <= reach+1f)) options.Add((Attack)k);
                    attack = options[Random.Range(0,options.Count)]; lastAttack = (int)attack; cycle++;
                    extra = frenzy && attack == Attack.Dash ? 2 : 0;
                    Begin(target);
                }
                break;
            case Step.Tell:
                Progress();
                if (clock < duration) break;
                if (attack == Attack.Dash || attack == Attack.Slash) { SetStep(Step.Travel); break; }
                if (attack == Attack.Fan || attack == Attack.Nova)
                { FireProjectiles(); Hide(); SetStep(Step.Recover); break; }
                for (int i = 0; i < count; i++)
                    if (CombatTelegraph.ContainsSector(target,centers[i],Vector2.right,radius,360f))
                    { hero.TakeDamage(attack == Attack.Slam ? 2 : 1); break; }
                Impact(); SetStep(Step.Recover); break;
            case Step.Travel:
                if (attack == Attack.Slash)
                {
                    float now = Mathf.Lerp(-65,65,clock/.32f);
                    float prev = Mathf.Lerp(-65,65,Mathf.Max(0,clock-dt)/.32f);
                    Vector2 offset = target-origin;
                    float angle = Vector2.SignedAngle(Ray(0),offset);
                    // The old +/-7-degree blade padding no longer extends beyond the 130-degree tell.
                    if (!hit && CombatTelegraph.ContainsSector(target,origin,Ray(0),reach,130f) &&
                        angle >= Mathf.Max(-65,prev-7) && angle <= Mathf.Min(65,now+7))
                    { hit = true; hero.TakeDamage(2); }
                    if (clock >= .32f) { Impact(); SetStep(Step.Recover); }
                    break;
                }
                Vector2 from = Pos, to = Vector2.Lerp(origin,destination,clock/.38f);
                Move(to); to=Pos;
                if (!hit && CombatTelegraph.ContainsCapsule(target,from,to,width*.5f))
                { hit = true; hero.TakeDamage(1); }
                if (clock >= .38f)
                {
                    Hide();
                    if (extra > 0) { extra--; Begin(target); } else SetStep(Step.Recover);
                }
                break;
            case Step.Recover:
                if (clock >= (frenzy ? .3f : .55f)) SetStep(Step.Approach);
                break;
        }
    }
    void AddSector(Vector2 point, float r, float degrees, Color color)
    { warnings.Add(CombatTelegraph.WarningSector(World(point),Ray(0),r,degrees,color)); }
    void AddShotPath(float angle)
    {
        // These paths show launch direction, not a ground explosion or projectile lifetime boundary.
        warnings.Add(CombatTelegraph.WarningCapsule(World(origin),World(origin + Ray(angle)*4f),.06f,new Color(1f,.65f,.15f)));
    }
    void Begin(Vector2 target)
    {
        Hide(); origin = Pos; hit = false; SetStep(Step.Tell);
        Vector2 dir = (target-origin).normalized;
        if (dir.sqrMagnitude < .01f) dir = Vector2.right;
        facing = Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg;
        if (attack == Attack.Slash)
        { duration = .65f; AddSector(origin,reach,130f,new Color(1f,.78f,.26f)); }
        else if (attack == Attack.Dash)
        {
            destination = TerrainCollision.Move(World(origin),World(origin + dir * Mathf.Min(8f,Vector2.Distance(origin,target)+.7f)),.9f);
            duration = frenzy ? .48f : .65f;
            warnings.Add(CombatTelegraph.WarningCapsule(World(origin),World(destination),width*.5f,new Color(1f,.55f,.12f)));
        }
        else if (attack == Attack.Volley)
        {
            Vector2 forward = aimDir.sqrMagnitude > .5f ? aimDir : dir;
            radius = 1.05f; count = frenzy ? 3 : 2; duration = .85f;
            centers[0] = target; centers[1] = target + forward*1.65f; centers[2] = target + forward*3.3f;
            for (int i = 0; i < count; i++) AddSector(centers[i],radius,360f,new Color(1f,.25f,.65f));
        }
        else if (attack == Attack.Fan || attack == Attack.Nova)
        {
            duration = frenzy ? .8f : 1f;
            if (attack == Attack.Fan)
            {
                int half = frenzy ? 3 : 2;
                for (int i = -half; i <= half; i++) AddShotPath(i*18f);
            }
            else
            {
                int total = frenzy ? 18 : 12;
                for (int i = 0; i < total; i++)
                {
                    float angle = i*360f/total;
                    if (Mathf.Abs(Mathf.DeltaAngle(0,angle)) < 25f) continue;
                    AddShotPath(angle);
                }
            }
        }
        else
        {
            centers[0] = Vector2.Distance(origin,target) < 2.4f ? origin : target;
            radius = frenzy ? 2.35f : 2f; count = 1; duration = frenzy ? .75f : .9f;
            AddSector(centers[0],radius,360f,new Color(1f,.45f,.1f));
        }
        if (logPatterns) Debug.Log($"Boss: {attack} / {(frenzy ? "Frenzy" : "Normal")}",this);
    }
    void FireProjectiles()
    {
        if (attack == Attack.Fan)
        {
            int half = frenzy ? 3 : 2;
            for (int i = -half; i <= half; i++) EnemyProjectile.Fire(World(origin),Ray(i*18f),hero,frenzy ? 6f : 5f);
        }
        else
        {
            int total = frenzy ? 18 : 12;
            for (int i = 0; i < total; i++)
            {
                float angle = i*360f/total;
                if (Mathf.Abs(Mathf.DeltaAngle(0,angle)) < 25f) continue;
                EnemyProjectile.Fire(World(origin),Ray(angle),hero,frenzy ? 4.8f : 4f);
            }
        }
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
	void OnDisable() { Hide(); }
    void OnDestroy() { Hide(); if (ink) Destroy(ink); }
}

