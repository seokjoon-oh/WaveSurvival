using UnityEngine;

// One poison status per enemy: refresh duration, retain strongest tick, never stack instances.
// Emits pooled spreading toxic green mist clouds on application and each DoT tick.
[DisallowMultipleComponent]
public sealed class PoisonStatus : MonoBehaviour
{
    private EnemyChase enemy;
    private int tickDamage;
    private int sourceWeaponSlot = -1;
    private float remaining, untilTick = .5f;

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
        status.enabled = true;
        ClassShotEffect.ShowPoisonSpread(target.transform.position, 1.0f);
    }

    private void Update()
    {
        if (enemy == null || !enemy.IsAlive)
        {
            enabled = false;
            return;
        }
        if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked) return;
        float elapsed = Mathf.Min(Time.deltaTime, remaining);
        remaining -= elapsed; untilTick -= elapsed;
        while (untilTick <= .00001f && enemy.IsAlive)
        {
            enemy.TakeDamage(tickDamage, 0, DamageVisualKind.Poison, sourceWeaponSlot);
            ClassShotEffect.ShowPoisonSpread(enemy.transform.position, 0.72f);
            untilTick += .5f;
        }
        if (remaining <= 0) enabled = false;
    }
}
