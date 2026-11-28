using System.Collections.Generic;
using UnityEngine;

public static class WeaponSpecialAttacks
{
    private static readonly HashSet<EnemyChase> visited = new HashSet<EnemyChase>();
    private static readonly List<EnemyChase> candidates = new List<EnemyChase>(32);

    public static void Lightning(Vector3 origin, EnemyChase first, EquippedWeapon weapon, ClassSkillController.HitWindow charge, int weaponSlot = -1)
    {
        visited.Clear();
        var target = first; Vector3 from = origin;
        float chainRange = weapon.ChainRange;
        // Unique targets bound the chain even with unlimited upgrades.
        for (int hit = 0; hit < weapon.ChainTargets && target != null; hit++)
        {
            if (!target.IsAlive) break;
            visited.Add(target); Vector3 at = target.transform.position;
            WeaponLightningTrace.Show(from, at);
            ClassShotEffect.ShowHitSpark(at, new Color(0.55f, 0.90f, 1f, 0.95f), 0.52f);
            int before = target.CurrentHealth;
            target.TakeDamage(weapon.Damage, 0, DamageVisualKind.Heavy, weaponSlot);
            if (target.CurrentHealth < before && charge != null) charge.Record(target, !target.IsAlive);
            from = at; target = null; float nearest = chainRange * chainRange;

            EnemySpatialGrid.QueryCircle(at, chainRange + 0.25f, candidates);
            for (int i = 0; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                if (candidate == null || !candidate.IsAlive || visited.Contains(candidate)) continue;
                float distance = (candidate.transform.position - at).sqrMagnitude;
                if (distance <= nearest) { nearest = distance; target = candidate; }
            }
        }
    }
}
