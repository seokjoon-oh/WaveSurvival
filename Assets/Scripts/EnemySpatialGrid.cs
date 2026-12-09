using System.Collections.Generic;
using UnityEngine;

// Shared spatial hash grid for fast O(k) enemy queries across projectiles, targeting, chain lightning, and melee.
public static class EnemySpatialGrid
{
    private const float CellSize = 2.5f;
    private const float InvCellSize = 1f / CellSize;
    private static readonly Dictionary<long, List<EnemyChase>> cells = new Dictionary<long, List<EnemyChase>>(128);
    private static readonly Stack<List<EnemyChase>> bucketPool = new Stack<List<EnemyChase>>(128);
    private static int lastFrame = -1;
    private static int lastCount = -1;

    private static long Pack(int x, int y) => ((long)x << 32) | (uint)y;

    private static void RebuildIfNeeded()
    {
        int frame = Time.frameCount;
        var live = EnemyChase.Live;
        if (frame == lastFrame && live.Count == lastCount) return;
        lastFrame = frame;
        lastCount = live.Count;

        foreach (var kv in cells)
        {
            kv.Value.Clear();
            bucketPool.Push(kv.Value);
        }
        cells.Clear();

        for (int i = 0; i < live.Count; i++)
        {
            var e = live[i];
            if (e == null || !e.IsAlive || !e.isActiveAndEnabled) continue;
            Vector3 p = e.transform.position;
            int cx = Mathf.FloorToInt(p.x * InvCellSize);
            int cy = Mathf.FloorToInt(p.y * InvCellSize);
            long key = Pack(cx, cy);
            if (!cells.TryGetValue(key, out var list))
            {
                list = bucketPool.Count > 0 ? bucketPool.Pop() : new List<EnemyChase>(8);
                cells.Add(key, list);
            }
            list.Add(e);
        }
    }

    public static void Invalidate() { lastFrame = -1; }

    public static void QueryCircle(Vector2 center, float radius, List<EnemyChase> results)
    {
        results.Clear();
        var live = EnemyChase.Live;
        if (live.Count == 0) return;

        // For very small enemy counts, a direct scan is faster than grid hashing.
        if (live.Count <= 16)
        {
            for (int i = 0; i < live.Count; i++)
            {
                var e = live[i];
                if (e == null || !e.IsAlive || !e.isActiveAndEnabled) continue;
                float bodyPad = e.IsBoss ? 0.65f : Mathf.Min(0.20f, e.CrowdRadius * 0.40f);
                float eff = radius + bodyPad;
                Vector2 diff = (Vector2)e.transform.position - center;
                if (diff.sqrMagnitude <= eff * eff) results.Add(e);
            }
            return;
        }

        RebuildIfNeeded();
        float searchR = radius + 0.70f;
        int minX = Mathf.FloorToInt((center.x - searchR) * InvCellSize);
        int maxX = Mathf.FloorToInt((center.x + searchR) * InvCellSize);
        int minY = Mathf.FloorToInt((center.y - searchR) * InvCellSize);
        int maxY = Mathf.FloorToInt((center.y + searchR) * InvCellSize);

        for (int y = minY; y <= maxY; y++)
        for (int x = minX; x <= maxX; x++)
        {
            if (!cells.TryGetValue(Pack(x, y), out var bucket)) continue;
            for (int i = 0; i < bucket.Count; i++)
            {
                var e = bucket[i];
                if (e == null || !e.IsAlive) continue;
                float bodyPad = e.IsBoss ? 0.65f : Mathf.Min(0.20f, e.CrowdRadius * 0.40f);
                float eff = radius + bodyPad;
                Vector2 diff = (Vector2)e.transform.position - center;
                if (diff.sqrMagnitude <= eff * eff) results.Add(e);
            }
        }
    }
}
