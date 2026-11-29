using System.Collections.Generic;
using UnityEngine;

// Tracks hits per fired volley so point-blank multi-shot overlap uses fair diminishing returns.
public sealed class VolleyHitTracker
{
    private readonly Dictionary<int, int> hitCounts = new Dictionary<int, int>(8);
    private bool closeRangeSpreadWeapon;
    private int activeUsers;
    private static readonly Stack<VolleyHitTracker> pool = new Stack<VolleyHitTracker>(32);

    public static VolleyHitTracker Rent(bool closeRangeSpread, int projectileCount)
    {
        var tracker = pool.Count > 0 ? pool.Pop() : new VolleyHitTracker();
        tracker.hitCounts.Clear();
        tracker.closeRangeSpreadWeapon = closeRangeSpread;
        tracker.activeUsers = Mathf.Max(1, projectileCount);
        return tracker;
    }

    public float NextDamageMultiplier(EnemyChase enemy)
    {
        if (enemy == null) return 1f;
        int id = enemy.GetEntityId().GetHashCode();
        hitCounts.TryGetValue(id, out int previousHits);
        hitCounts[id] = previousHits + 1;
        if (previousHits == 0) return 1f;
        if (closeRangeSpreadWeapon)
        {
            if (previousHits == 1) return 0.85f;
            if (previousHits == 2) return 0.70f;
            return 0.55f;
        }
        return 0.50f;
    }

    public void ReleaseUser()
    {
        activeUsers--;
        if (activeUsers <= 0)
        {
            hitCounts.Clear();
            activeUsers = 0;
            if (pool.Count < 64) pool.Push(this);
        }
    }
}

public class Bullet : MonoBehaviour
{
    [SerializeField] private float speed = 9f;
    [SerializeField] private int damage = 1;
    private EnemyChase target;
    private int criticalTier;
    private int poisonDamage;
    private float poisonDuration;
    private DamageVisualKind damageVisual;
    private int weaponSlot = -1;
    private string evolutionName;
    private VolleyHitTracker volleyTracker;
    private Vector3 defaultPrefabScale;
    private bool capturedDefaultScale;
    private SpriteRenderer classVisualRenderer;
    private SpriteRenderer[] baseRenderers;
    private bool pooled;

    public void SetPoison(int amount, float duration) { poisonDamage = amount; poisonDuration = duration; }
    public void SetDamageVisual(DamageVisualKind kind) { damageVisual = kind; }
    public void SetWeaponSlot(int slot) { weaponSlot = slot; }
    public void SetEvolution(string name) { evolutionName = name; }
    public void SetVolleyTracker(VolleyHitTracker tracker) { volleyTracker = tracker; }
    public void SetPooled(bool value) { pooled = value; }

    public void SetCriticalTier(int tier) { criticalTier = 0; }
    private ClassSkillController.HitWindow chargeWindow;
    public void SetChargeWindow(ClassSkillController.HitWindow window) { chargeWindow = window; }

    private void Awake()
    {
        defaultPrefabScale = transform.localScale;
        capturedDefaultScale = true;
        baseRenderers = GetComponentsInChildren<SpriteRenderer>(true);
    }

    public void ResetState()
    {
        if (capturedDefaultScale) transform.localScale = defaultPrefabScale;
        transform.rotation = Quaternion.identity;
        target = null;
        criticalTier = 0;
        poisonDamage = 0;
        poisonDuration = 0f;
        damageVisual = DamageVisualKind.Normal;
        weaponSlot = -1;
        evolutionName = null;
        volleyTracker = null;
        chargeWindow = null;
        hitRadius = 0.2f;
        linear = false;
        direction = Vector2.right;
        hitsLeft = 1;
        classKind = SurvivorClassKind.Gunner;
        explosionRadius = 0f;
        lifetime = 3f;
        spent = false;
        maxTravelDistance = float.PositiveInfinity;
        travelled = 0f;
        struck.Clear();
        if (baseRenderers != null)
            for (int i = 0; i < baseRenderers.Length; i++)
                if (baseRenderers[i] != null) { baseRenderers[i].enabled = true; baseRenderers[i].color = Color.white; }
        if (classVisualRenderer != null)
        {
            classVisualRenderer.enabled = false;
            classVisualRenderer.color = Color.white;
        }
    }

    private void DealDamage(EnemyChase enemy)
    {
        if (enemy == null || !enemy.IsAlive) return;
        float mult = volleyTracker != null ? volleyTracker.NextDamageMultiplier(enemy) : 1f;
        int finalDamage = Mathf.Max(1, Mathf.RoundToInt(damage * mult));
        int before = enemy.CurrentHealth;
        if ((evolutionName == "천공 관통포" || evolutionName == "성좌 레일건") && enemy.IsBoss)
            finalDamage = Mathf.CeilToInt(finalDamage * 1.35f);
        enemy.TakeDamage(finalDamage, criticalTier, damageVisual, weaponSlot);
        if (enemy.CurrentHealth < before)
        {
            Color sparkColor = poisonDamage > 0 ? new Color(0.45f, 1f, 0.35f, 0.9f)
                : classKind == SurvivorClassKind.Archer ? new Color(0.75f, 1f, 0.65f, 0.9f)
                : classKind == SurvivorClassKind.Mage ? new Color(0.65f, 0.45f, 1f, 0.9f)
                : damageVisual == DamageVisualKind.Heavy ? new Color(1f, 0.65f, 0.25f, 0.95f)
                : new Color(1f, 0.90f, 0.45f, 0.9f);
            ClassShotEffect.ShowHitSpark(enemy.transform.position, sparkColor, damageVisual == DamageVisualKind.Heavy ? 0.58f : 0.38f);
        }
        if (enemy.CurrentHealth < before && enemy.IsAlive)
        {
            if (poisonDamage > 0)
            {
                PoisonStatus.Apply(enemy, poisonDamage, poisonDuration, weaponSlot);
                if (evolutionName == "역병 뇌전")
                    WeaponSpecialAttacks.MiniArc(enemy.transform.position, enemy, Mathf.Max(80, finalDamage / 2), weaponSlot);
            }
            float kb = (evolutionName == "빙결 화염포" || evolutionName == "폭풍 산탄포") ? 4.4f : explosionRadius > 0f ? 3.2f : (damageVisual == DamageVisualKind.Heavy ? 3.0f : 1.8f);
            enemy.ApplyKnockback(linear ? direction : (Vector2)(enemy.transform.position - transform.position), kb, 0.055f);
        }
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
        if (classKind == SurvivorClassKind.Gunner)
        {
            if (baseRenderers != null)
                for (int i = 0; i < baseRenderers.Length; i++)
                    if (baseRenderers[i] != null && baseRenderers[i].enabled) baseRenderers[i].color = color;
        }
        else if (classVisualRenderer != null)
        {
            classVisualRenderer.color = color;
        }
        if (lance)
        {
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            transform.localScale = Vector3.Scale(transform.localScale, new Vector3(2f, 0.5f, 1f));
        }
    }

    private readonly HashSet<EnemyChase> struck = new HashSet<EnemyChase>();
    private static readonly List<EnemyChase> queryBuffer = new List<EnemyChase>(32);

    public void SetHitRadius(float radius) { hitRadius = Mathf.Max(0.01f, radius); }
    public void SetTarget(EnemyChase enemy) { target = enemy; linear = false; }
    public void SetDamage(int value) { damage = Mathf.Max(1, value); }

    public void ConfigureClass(SurvivorClassKind kind, float shotSpeed, float blastRadius, float seconds)
    {
        classKind = kind;
        speed = Mathf.Max(0.1f, shotSpeed);
        explosionRadius = Mathf.Max(0f, blastRadius);
        lifetime = Mathf.Max(0.1f, seconds);
        if (kind == SurvivorClassKind.Gunner)
        {
            if (baseRenderers != null)
                for (int i = 0; i < baseRenderers.Length; i++)
                    if (baseRenderers[i] != null) baseRenderers[i].enabled = true;
            if (classVisualRenderer != null) classVisualRenderer.enabled = false;
            return;
        }
        if (baseRenderers != null)
            for (int i = 0; i < baseRenderers.Length; i++)
                if (baseRenderers[i] != null) baseRenderers[i].enabled = false;
        if (classVisualRenderer == null)
        {
            var visual = new GameObject("Class Projectile Art");
            visual.transform.SetParent(transform, false);
            classVisualRenderer = visual.AddComponent<SpriteRenderer>();
            classVisualRenderer.sortingOrder = 20;
        }
        classVisualRenderer.enabled = true;
        classVisualRenderer.sprite = SurvivorSprites.Projectile(kind);
        classVisualRenderer.color = Color.white;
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

    private void Finish()
    {
        if (volleyTracker != null)
        {
            volleyTracker.ReleaseUser();
            volleyTracker = null;
        }
        spent = true;
        if (pooled)
        {
            ObjectPool.ReleaseBullet(this);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (volleyTracker != null)
        {
            volleyTracker.ReleaseUser();
            volleyTracker = null;
        }
    }

    // Lifetime advances only during combat, just like movement and poison ticks.
    private void Update()
    {
        if (spent || (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)) return;
        lifetime -= Time.deltaTime;
        if (lifetime <= 0) { Finish(); return; }
        if (linear) { Fly(); return; }
        if (target == null || !target.IsAlive) { Finish(); return; }
        transform.position = Vector3.MoveTowards(transform.position, target.transform.position, speed * Time.deltaTime);
        if (Vector2.Distance(transform.position, target.transform.position) <= hitRadius)
        {
            if (explosionRadius > 0f) Explode(transform.position, target);
            else DealDamage(target);
            Finish();
        }
    }

    private void Fly()
    {
        Vector2 start = transform.position;
        float step = Mathf.Min(speed * Time.deltaTime, Mathf.Max(0f, maxTravelDistance - travelled));
        Vector2 end = start + direction * step;
        travelled += step;
        float length = (end - start).magnitude;

        Vector2 mid = (start + end) * 0.5f;
        float searchRadius = length * 0.5f + hitRadius + 1.0f;
        EnemySpatialGrid.QueryCircle(mid, searchRadius, queryBuffer);

        // Check the whole travelled segment, including at low frame rates.
        while (hitsLeft > 0)
        {
            EnemyChase nearest = null;
            float first = float.PositiveInfinity;
            for (int i = 0; i < queryBuffer.Count; i++)
            {
                var enemy = queryBuffer[i];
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
                Vector2 contact = start + direction * first;
                Explode(new Vector3(contact.x, contact.y, transform.position.z), nearest);
                Finish();
                return;
            }
            DealDamage(nearest);
        }
        transform.position = new Vector3(end.x, end.y, transform.position.z);
        if (hitsLeft <= 0 || travelled >= maxTravelDistance) Finish();
    }

    private void Explode(Vector3 center, EnemyChase directHit)
    {
        float radiusSquared = explosionRadius * explosionRadius;
        EnemySpatialGrid.QueryCircle(center, explosionRadius + 0.5f, queryBuffer);
        bool directIncluded = false;
        // Include the direct hit in this loop: do not deal a second direct-hit damage.
        for (int i = 0; i < queryBuffer.Count; i++)
        {
            var enemy = queryBuffer[i];
            if (!enemy || !enemy.IsAlive) continue;
            if (enemy == directHit) directIncluded = true;
            if (enemy == directHit || ((Vector2)(enemy.transform.position - center)).sqrMagnitude <= radiusSquared)
                DealDamage(enemy);
        }
        if (!directIncluded && directHit != null && directHit.IsAlive) DealDamage(directHit);

        Color blastColor = damageVisual == DamageVisualKind.Heavy
            ? new Color(1f, 0.52f, 0.16f)
            : new Color(0.35f, 0.85f, 1f);
        ClassShotEffect.ShowExplosion(center, explosionRadius, blastColor);
        if (explosionRadius >= 1.5f) CameraFollow2D.Shake(0.08f, 0.09f);
    }
}
