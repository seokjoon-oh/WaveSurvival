using System.Collections.Generic;
using UnityEngine;

// Score actual fan rays, including a ray's penetration limit. Zero per-call heap allocations.
public static class ArcherTargeting
{
    private static readonly int[] sharedRayHits = new int[17];
    private static readonly Vector2[] sharedDirections = new Vector2[17];
    private static readonly Vector2[] sharedOffsets = new Vector2[48];

    public static float FanOffset(int index, int count) => FanOffset(index, count, 16f, 80f);

    public static float FanOffset(int index, int count, float maxStepDeg, float maxHalfArcDeg)
    {
        int pairs = Mathf.Max(1, Mathf.CeilToInt((count - 1) / 2f));
        return index == 0 ? 0f : ((index + 1) / 2) * Mathf.Min(maxStepDeg, maxHalfArcDeg / pairs) * (index % 2 == 1 ? 1f : -1f);
    }

    public static float FanOffset(int index, int count, EquippedWeapon weapon)
    {
        if (weapon == null) return FanOffset(index, count);
        if (weapon.Kind == SurvivorClassKind.Archer)
        {
            // Archer piercing focus: compress extra arrows into a tight forward cone (wider only for scatter bow)
            bool scatter = weapon.Choice == 1 && !weapon.Transcendent;
            return scatter ? FanOffset(index, count, 11f, 42f) : FanOffset(index, count, 7.5f, 26f);
        }
        if (weapon.IsGenesis)
            return FanOffset(index, count, 8.5f, 30f);
        if (weapon.Kind == SurvivorClassKind.Gunner)
        {
            // Gunner compressed cone (within 110~120 deg max) so extra projectiles pack densely forward
            bool shotgun = weapon.Choice == 1 && !weapon.Transcendent;
            return shotgun ? FanOffset(index, count, 13f, 55f) : FanOffset(index, count, 9.5f, 38f);
        }
        if (weapon.Kind == SurvivorClassKind.Mage)
        {
            // Phase 180: Tight forward grouping for Mage so multi-shot salvos actually hit bosses instead of spraying 160 deg wide.
            bool focused = weapon.Choice == 2 || weapon.Transcendent || (weapon.Evolved && (weapon.EvolutionName == "성좌 레일건" || weapon.EvolutionName == "비전 폭풍봉" || weapon.EvolutionName == "마검 아케인"));
            return focused ? FanOffset(index, count, 7.5f, 28f) : FanOffset(index, count, 9.5f, 36f);
        }
        return FanOffset(index, count, 12f, 48f);
    }

    public static Vector2 Choose(Vector2 origin, List<EnemyChase> nearestFirst, EquippedWeapon weapon)
    {
        if (nearestFirst.Count == 0) return Vector2.right;
        Vector2 fallback = (Vector2)nearestFirst[0].transform.position - origin;
        if (fallback.sqrMagnitude < .0001f) fallback = Vector2.right;
        Vector2 best = fallback.normalized;
        float bestScore = -1f;
        int limit = Mathf.Min(48, nearestFirst.Count);
        int rays = Mathf.Min(17, weapon.Projectiles);
        for (int i = 0; i < limit; i++) sharedOffsets[i] = (Vector2)nearestFirst[i].transform.position - origin;

        for (int candidate = 0; candidate < Mathf.Min(24, limit); candidate++)
        for (int rotation = 0; rotation < (rays > 1 ? 3 : 1); rotation++)
        {
            Vector2 aim = sharedOffsets[candidate];
            aim = aim.sqrMagnitude < .0001f ? Vector2.right : aim.normalized;
            if (rotation > 0) aim = Quaternion.Euler(0, 0, rotation == 1 ? 8f : -8f) * (Vector3)aim;
            for (int r = 0; r < rays; r++) sharedRayHits[r] = 0;
            for (int i = 0; i < rays; i++)
                sharedDirections[i] = Quaternion.Euler(0, 0, FanOffset(rays == 1 ? 0 : Mathf.RoundToInt(i * (weapon.Projectiles - 1f) / (rays - 1)), weapon.Projectiles, weapon)) * (Vector3)aim;
            float score = 0f;
            float width = .24f * weapon.Size;
            float widthSqr = width * width;
            float range = weapon.Range;
            int piercing = weapon.Piercing;
            for (int target = 0; target < limit; target++)
            {
                Vector2 delta = sharedOffsets[target];
                bool uniqueHit = false;
                for (int ray = 0; ray < rays; ray++)
                {
                    if (sharedRayHits[ray] >= piercing) continue;
                    Vector2 direction = sharedDirections[ray];
                    float along = Vector2.Dot(delta, direction);
                    if (along < 0 || along > range || delta.sqrMagnitude - along * along > widthSqr) continue;
                    sharedRayHits[ray]++; score += .15f; uniqueHit = true;
                }
                if (uniqueHit) score += 1f + (target == 0 && delta.sqrMagnitude < 4f ? 1.5f : 0f);
            }
            if (score > bestScore + .001f) { bestScore = score; best = aim; }
        }
        return best;
    }
}
