using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyChase))]
public class EnemyCombatPattern : MonoBehaviour
{
    public enum Role { Heavy, Elite }
    [SerializeField] private Role role;
    [SerializeField, Min(.3f)] private float heavyWindup = .85f;
    [SerializeField, Min(.5f)] private float heavyRadius = 1.65f;
    [SerializeField, Min(.3f)] private float rangedWindup = .8f;
    private EnemyChase enemy;
    private PlayerHealth hero;
    private readonly List<CombatTelegraph> warnings = new List<CombatTelegraph>(3);
    private Vector2 lockedPoint, lockedDirection;
    private float timer, windupDuration, cooldown;
    private bool winding, groundAttack;
    private int shots;
    public bool CanReceiveSeparation => !winding;
    public void Configure(Role selected) { role = selected; }
    private void Awake() { enemy = GetComponent<EnemyChase>(); enemy.EnablePatternMotor(this); }
    private void Start()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) hero = player.GetComponent<PlayerHealth>();
        cooldown = Random.Range(.5f,1.2f);
    }
    private void Update()
    {
        if (!enemy.IsAlive || hero == null) { ClearWarning(); return; }
        if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked) return;
        if (winding)
        {
            timer -= Time.deltaTime;
            foreach (var warning in warnings) if (warning != null) warning.SetProgress(1f - timer / windupDuration);
            if (timer <= 0f) Resolve();
            return;
        }
        Vector2 offset = hero.transform.position - transform.position;
        float distance = offset.magnitude; cooldown -= Time.deltaTime;
        if (role == Role.Heavy)
        {
            if (distance > 1.25f) Move(offset.normalized * enemy.MoveSpeed);
            if (distance <= 1.8f && cooldown <= 0f) Begin(offset);
        }
        else
        {
            if (distance > 6f) Move(offset.normalized * enemy.MoveSpeed);
            else if (distance < 3.2f) Move(-offset.normalized * enemy.MoveSpeed * .65f);
            if (distance <= 8f && cooldown <= 0f) Begin(offset);
        }
    }
    private void Move(Vector2 velocity)
    {
        Vector3 next = transform.position + (Vector3)(velocity * Time.deltaTime);
        transform.position = WorldBounds2D.Active != null ? WorldBounds2D.Active.Clamp(next,enemy.CrowdRadius) : next;
    }
    private void Begin(Vector2 offset)
    {
        winding = true;
        lockedDirection = offset.sqrMagnitude > .001f ? offset.normalized : Vector2.right;
        groundAttack = role == Role.Elite && shots % 2 == 1;
        lockedPoint = groundAttack ? (Vector2)hero.transform.position : (Vector2)transform.position;
        windupDuration = Mathf.Max(.3f, role == Role.Heavy ? heavyWindup : rangedWindup); timer = windupDuration;
        Vector3 origin = new Vector3(lockedPoint.x,lockedPoint.y,transform.position.z);
        Color color = new Color(1f,.55f,.15f);
        if (role == Role.Heavy || groundAttack)
            warnings.Add(CombatTelegraph.WarningSector(origin,Vector2.right,role == Role.Heavy ? heavyRadius : 1.1f,360f,color));
        else for (int i = -1; i <= 1; i++)
        {
            Vector3 ray = Quaternion.Euler(0,0,i*18f) * (Vector3)lockedDirection;
            warnings.Add(CombatTelegraph.WarningCapsule(origin,origin+ray*3f,.06f,color));
        }
    }
    private void Resolve()
    {
        winding = false;
        if (role == Role.Heavy || groundAttack)
        {
            float radius = role == Role.Heavy ? heavyRadius : 1.1f;
            if (CombatTelegraph.ContainsSector(hero.transform.position,lockedPoint,Vector2.right,radius,360f))
                hero.TakeDamage(role == Role.Heavy ? 2 : 1);
            foreach (var warning in warnings) if (warning != null) warning.Impact();
            warnings.Clear();
        }
        else
        {
            ClearWarning();
            for (int i = -1; i <= 1; i++)
                EnemyProjectile.Fire(new Vector3(lockedPoint.x,lockedPoint.y,transform.position.z),
                    Quaternion.Euler(0,0,i*18f) * (Vector3)lockedDirection,hero);
        }
        shots++; cooldown = role == Role.Heavy ? 1.6f : 2f;
    }
    private void ClearWarning()
    {
        foreach (var warning in warnings) if (warning != null) Destroy(warning.gameObject);
        warnings.Clear();
    }
    private void OnDisable() { ClearWarning(); winding = false; }
    private void OnDestroy() { ClearWarning(); }
}
