using System.Collections.Generic;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    [SerializeField] private float speed = 9f;
    [SerializeField] private int damage = 1;
    private EnemyChase target;
    private int criticalTier;
    private int poisonDamage;
    private float poisonDuration;
    private DamageVisualKind damageVisual;
    public void SetPoison(int amount,float duration){poisonDamage=amount;poisonDuration=duration;}
    public void SetDamageVisual(DamageVisualKind kind){damageVisual=kind;}

    public void SetCriticalTier(int tier) { criticalTier=0; }
    private ClassSkillController.HitWindow chargeWindow;
    public void SetChargeWindow(ClassSkillController.HitWindow window) { chargeWindow = window; }
    private void DealDamage(EnemyChase enemy)
    {
        if (enemy == null || !enemy.IsAlive) return;
        int before = enemy.CurrentHealth;
        enemy.TakeDamage(damage,criticalTier,damageVisual);
        if(enemy.CurrentHealth<before && enemy.IsAlive && poisonDamage>0)PoisonStatus.Apply(enemy,poisonDamage,poisonDuration);
        if (enemy.CurrentHealth < before && chargeWindow != null) chargeWindow.Record(enemy, !enemy.IsAlive);
    }
    private float hitRadius = 0.2f;
    private bool linear;
    private Vector2 direction;
    private int hitsLeft;
    private SurvivorClassKind classKind = SurvivorClassKind.Gunner;
    private float explosionRadius;
    private float lifetime = 3f;
    private bool spent;
    private float maxTravelDistance = float.PositiveInfinity, travelled;
    public void SetMaxTravelDistance(float value) { maxTravelDistance = Mathf.Max(0.1f, value); }
    public void SetBuildTint(Color color, bool lance)
    {
        foreach (var art in GetComponentsInChildren<SpriteRenderer>()) if (art.enabled) art.color = color;
        if (lance)
        {
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            transform.localScale = Vector3.Scale(transform.localScale, new Vector3(2f, 0.5f, 1f));
        }
    }
    private readonly HashSet<EnemyChase> struck = new HashSet<EnemyChase>();

    public void SetHitRadius(float radius) { hitRadius = Mathf.Max(0.01f, radius); }
    public void SetTarget(EnemyChase enemy) { target = enemy; linear = false; }
    public void SetDamage(int value) { damage = Mathf.Max(1, value); }

    public void ConfigureClass(SurvivorClassKind kind, float shotSpeed, float blastRadius, float seconds)
    {
        classKind = kind;
        speed = Mathf.Max(0.1f, shotSpeed);
        explosionRadius = Mathf.Max(0f, blastRadius);
        lifetime = Mathf.Max(0.1f, seconds);
        if (kind == SurvivorClassKind.Gunner) return;
        foreach (var oldRenderer in GetComponentsInChildren<SpriteRenderer>())
            oldRenderer.enabled = false;
        var visual = new GameObject("Class Projectile Art");
        visual.transform.SetParent(transform, false);
        var renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sprite = SurvivorSprites.Projectile(kind);
        renderer.sortingOrder = 20;
        renderer.color = Color.white;
        transform.localScale = Vector3.one * (kind == SurvivorClassKind.Archer ? 0.7f : 0.4f);
    }

    public void Launch(Vector2 shotDirection, int hits)
    {
        linear = true;
        direction = shotDirection.sqrMagnitude > 0.0001f ? shotDirection.normalized : Vector2.right;
        hitsLeft = classKind == SurvivorClassKind.Archer ? Mathf.Max(1, hits) : 1;
        if (classKind == SurvivorClassKind.Archer)
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }

    // Lifetime advances only during combat, just like movement and poison ticks.

    private void Update()
    {
        if (spent || (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)) return;
        lifetime-=Time.deltaTime;
        if(lifetime<=0){Destroy(gameObject);return;}
        if (linear) { Fly(); return; }
        if (target == null || !target.IsAlive) { Destroy(gameObject); return; }
        transform.position = Vector3.MoveTowards(transform.position, target.transform.position, speed * Time.deltaTime);
        if (Vector2.Distance(transform.position, target.transform.position) <= hitRadius)
        {
            spent = true;
            if (explosionRadius > 0f) Explode(transform.position, target);
            else DealDamage(target);
            Destroy(gameObject);
        }
    }

    private void Fly()
    {
        Vector2 start = transform.position;
        float step = Mathf.Min(speed * Time.deltaTime, Mathf.Max(0f, maxTravelDistance - travelled));
        Vector2 end = start + direction * step;
        travelled += step;
        float length = (end - start).magnitude;
        // Check the whole travelled segment, including at low frame rates.
        while (hitsLeft > 0)
        {
            EnemyChase nearest = null;
            float first = float.PositiveInfinity;
            foreach (var enemy in EnemyChase.Live)
            {
                if (!enemy || !enemy.IsAlive || struck.Contains(enemy)) continue;
                Vector2 diff = (Vector2)enemy.transform.position - start;
                float along = Vector2.Dot(diff, direction);
                float perpendicular = Mathf.Max(0f, diff.sqrMagnitude - along * along);
                float radiusSquared = hitRadius * hitRadius;
                if (perpendicular > radiusSquared) continue;
                float half = Mathf.Sqrt(Mathf.Max(0f, radiusSquared - perpendicular));
                float entry = Mathf.Max(0f, along - half);
                if (along + half < 0f || entry > length || entry >= first) continue;
                nearest = enemy;
                first = entry;
            }
            if (!nearest) break;
            struck.Add(nearest);
            hitsLeft--;
            if (explosionRadius > 0f)
            {
                spent = true;
                Vector2 contact = start + direction * first;
                Explode(new Vector3(contact.x, contact.y, transform.position.z), nearest);
                Destroy(gameObject);
                return;
            }
            DealDamage(nearest);
        }
        transform.position = new Vector3(end.x, end.y, transform.position.z);
        if (hitsLeft <= 0 || travelled >= maxTravelDistance) { spent = true; Destroy(gameObject); }
    }

    private void Explode(Vector3 center, EnemyChase directHit)
    {
        float radiusSquared = explosionRadius * explosionRadius;
        // Include the direct hit in this loop: do not deal a second direct-hit damage.
        EnemyChase[] snapshot = EnemyChase.Live.ToArray();
        foreach (var enemy in snapshot)
        {
            if (!enemy || !enemy.IsAlive) continue;
            if (enemy == directHit || ((Vector2)(enemy.transform.position - center)).sqrMagnitude <= radiusSquared)
                DealDamage(enemy);
        }
        ClassShotEffect.ShowExplosion(center, explosionRadius);
    }
}

