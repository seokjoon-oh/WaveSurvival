using System.Collections.Generic;
using UnityEngine;

// Score actual fan rays, including a ray's penetration limit. Zero per-call heap allocations.
public static class ArcherTargeting
{
    private static readonly int[] sharedRayHits = new int[17];
    private static readonly Vector2[] sharedDirections = new Vector2[17];
    private static readonly Vector2[] sharedOffsets = new Vector2[48];

    public static float FanOffset(int index, int count)
    {
        int pairs = Mathf.Max(1, Mathf.CeilToInt((count - 1) / 2f));
        return index == 0 ? 0f : ((index + 1) / 2) * Mathf.Min(16f, 80f / pairs) * (index % 2 == 1 ? 1f : -1f);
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
                sharedDirections[i] = Quaternion.Euler(0, 0, FanOffset(rays == 1 ? 0 : Mathf.RoundToInt(i * (weapon.Projectiles - 1f) / (rays - 1)), weapon.Projectiles)) * (Vector3)aim;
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
