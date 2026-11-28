using UnityEngine;

// One poison status per enemy: refresh duration, retain strongest tick, never stack instances.
// Displays a subtle green poison ring on afflicted enemies for clear DoT visual readability.
[DisallowMultipleComponent]
public sealed class PoisonStatus : MonoBehaviour
{
    private EnemyChase enemy;
    private int tickDamage;
    private int sourceWeaponSlot = -1;
    private float remaining, untilTick = .5f;
    private SpriteRenderer poisonRing;

    public static void Apply(EnemyChase target, int damage, float duration, int weaponSlot = -1)
    {
        if (target == null || !target.IsAlive) return;
        var status = target.GetComponent<PoisonStatus>();
        if (status == null) status = target.gameObject.AddComponent<PoisonStatus>();
        if (status.remaining <= 0) { status.tickDamage = 0; status.untilTick = .5f; }
        status.enemy = target;
        if (damage >= status.tickDamage)
        {
            status.tickDamage = damage;
            if (weaponSlot >= 0) status.sourceWeaponSlot = weaponSlot;
        }
        status.remaining = Mathf.Max(status.remaining, duration);
        status.EnsureRing();
        if (status.poisonRing != null) status.poisonRing.enabled = true;
        status.enabled = true;
    }

    private void EnsureRing()
    {
        if (poisonRing != null) return;
        var go = new GameObject("Poison Visual Ring");
        go.transform.SetParent(transform, false);
        poisonRing = go.AddComponent<SpriteRenderer>();
        poisonRing.sprite = SurvivorSprites.Ring();
        poisonRing.color = new Color(0.35f, 1f, 0.35f, 0.48f);
        poisonRing.sortingOrder = 11;
        Vector3 s = transform.lossyScale;
        float r = enemy != null ? enemy.CrowdRadius * 1.9f : 0.85f;
        go.transform.localScale = new Vector3(r / Mathf.Max(0.001f, Mathf.Abs(s.x)), r / Mathf.Max(0.001f, Mathf.Abs(s.y)), 1f);
    }

    private void Update()
    {
        if (enemy == null || !enemy.IsAlive)
        {
            if (poisonRing != null) poisonRing.enabled = false;
            enabled = false;
            return;
        }
        if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked) return;
        float elapsed = Mathf.Min(Time.deltaTime, remaining);
        remaining -= elapsed; untilTick -= elapsed;
        if (poisonRing != null)
        {
            float pulse = 0.35f + 0.2f * Mathf.Sin(Time.time * 8f);
            poisonRing.color = new Color(0.35f, 1f, 0.35f, pulse);
        }
        while (untilTick <= .00001f && enemy.IsAlive)
        {
            enemy.TakeDamage(tickDamage, 0, DamageVisualKind.Poison, sourceWeaponSlot);
            untilTick += .5f;
        }
        if (remaining <= 0)
        {
            if (poisonRing != null) poisonRing.enabled = false;
            enabled = false;
        }
    }
}
