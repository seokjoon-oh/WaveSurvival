using System.Collections.Generic;
using UnityEngine;

// Explicit sweeps are needed because the existing motors move Transform, not Rigidbody2D.
public static class TerrainCollision
{
    private static readonly List<Vector2> sharedNodes = new List<Vector2>(64);
    private static float[] sharedCost = new float[64];
    private static int[] sharedPrevious = new int[64];
    private static bool[] sharedUsed = new bool[64];

    private static Rect Expanded(Rect r, float pad) => new Rect(r.xMin - pad, r.yMin - pad, r.width + 2 * pad, r.height + 2 * pad);

    public static bool IsFree(Vector2 point, float radius)
    {
        var b = WorldBounds2D.Active;
        if (b != null)
        {
            var arena = ArenaFloorVisual.Active;
            Vector2 min = arena != null ? arena.WalkMin : b.Min, max = arena != null ? arena.WalkMax : b.Max;
            if (point.x < min.x + radius || point.x > max.x - radius || point.y < min.y + radius || point.y > max.y - radius) return false;
        }
        if (ArenaFloorVisual.Active != null)
        {
            var obstacles = ArenaFloorVisual.Active.Obstacles;
            for (int i = 0; i < obstacles.Count; i++)
                if (Expanded(obstacles[i], radius).Contains(point)) return false;
        }
        return true;
    }

    public static Vector2 NearestFree(Vector2 point, float radius)
    {
        if (IsFree(point, radius)) return point;
        for (int ring = 1; ring <= 4; ring++)
        {
            float dist = ring * 0.45f;
            for (int k = 0; k < 16; k++)
            {
                float a = k * Mathf.PI * 2f / 16f;
                Vector2 candidate = point + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * dist;
                if (IsFree(candidate, radius)) return candidate;
            }
        }
        return point;
    }

    public static Vector3 Move(Vector3 from, Vector3 to, float radius)
    {
        Vector2 delta = (Vector2)(to - from);
        float distance = delta.magnitude;
        if (distance < .00001f) return from;
        int steps = Mathf.Max(1, Mathf.CeilToInt(distance / .12f));
        Vector2 position = from, step = delta / steps;
        for (int i = 0; i < steps; i++)
        {
            var next = position + step;
            if (IsFree(next, radius)) position = next;
            else
            {
                next = position + new Vector2(step.x, 0); if (IsFree(next, radius)) position = next;
                next = position + new Vector2(0, step.y); if (IsFree(next, radius)) position = next;
            }
        }
        return new Vector3(position.x, position.y, to.z);
    }

    public static bool ClearSegment(Vector2 a, Vector2 b, float radius)
    {
        if (!IsFree(a, radius) || !IsFree(b, radius)) return false;
        if (ArenaFloorVisual.Active == null) return true;
        var obstacles = ArenaFloorVisual.Active.Obstacles;
        Vector2 d = b - a;
        for (int i = 0; i < obstacles.Count; i++)
        {
            var r = Expanded(obstacles[i], radius);
            float enter = 0f, exit = 1f;
            if (Slab(a.x, d.x, r.xMin, r.xMax, ref enter, ref exit) && Slab(a.y, d.y, r.yMin, r.yMax, ref enter, ref exit))
                return false;
        }
        return true;
    }

    private static bool Slab(float origin, float direction, float min, float max, ref float enter, ref float exit)
    {
        if (Mathf.Abs(direction) < .000001f) return origin >= min && origin <= max;
        float a = (min - origin) / direction, b = (max - origin) / direction;
        if (a > b) { float tmp = a; a = b; b = tmp; }
        enter = Mathf.Max(enter, a); exit = Mathf.Min(exit, b);
        return enter <= exit;
    }

    private static void EnsureCapacity(int n)
    {
        if (sharedCost.Length >= n) return;
        int cap = Mathf.Max(64, n * 2);
        sharedCost = new float[cap];
        sharedPrevious = new int[cap];
        sharedUsed = new bool[cap];
    }

    // Visibility graph around expanded rectangle corners; reuses static buffers (zero GC) and recovers if stuck on corners.
    public static Vector2 NextWaypoint(Vector2 from, Vector2 target, float radius)
    {
        Vector2 start = IsFree(from, radius) ? from : NearestFree(from, radius);
        if (!IsFree(target, radius))
        {
            Vector2 resolvedTarget = NearestFree(target, radius);
            if (!IsFree(resolvedTarget, radius)) return start != from ? start : target;
            target = resolvedTarget;
        }
        if (ClearSegment(start, target, radius)) return target;

        sharedNodes.Clear();
        sharedNodes.Add(start);
        sharedNodes.Add(target);
        if (ArenaFloorVisual.Active != null)
        {
            var obstacles = ArenaFloorVisual.Active.Obstacles;
            for (int i = 0; i < obstacles.Count; i++)
            {
                Rect r = Expanded(obstacles[i], radius + .10f);
                Vector2 c0 = new Vector2(r.xMin, r.yMin); if (IsFree(c0, radius)) sharedNodes.Add(c0);
                Vector2 c1 = new Vector2(r.xMin, r.yMax); if (IsFree(c1, radius)) sharedNodes.Add(c1);
                Vector2 c2 = new Vector2(r.xMax, r.yMin); if (IsFree(c2, radius)) sharedNodes.Add(c2);
                Vector2 c3 = new Vector2(r.xMax, r.yMax); if (IsFree(c3, radius)) sharedNodes.Add(c3);
            }
        }

        int n = sharedNodes.Count;
        EnsureCapacity(n);
        for (int i = 0; i < n; i++) { sharedCost[i] = float.PositiveInfinity; sharedPrevious[i] = -1; sharedUsed[i] = false; }
        sharedCost[0] = 0f;

        for (int k = 0; k < n; k++)
        {
            int u = -1;
            for (int i = 0; i < n; i++) if (!sharedUsed[i] && (u < 0 || sharedCost[i] < sharedCost[u])) u = i;
            if (u < 0 || float.IsPositiveInfinity(sharedCost[u])) break;
            if (u == 1) break;
            sharedUsed[u] = true;
            for (int v = 0; v < n; v++)
            {
                if (sharedUsed[v] || v == u || !ClearSegment(sharedNodes[u], sharedNodes[v], radius)) continue;
                float value = sharedCost[u] + Vector2.Distance(sharedNodes[u], sharedNodes[v]);
                if (value < sharedCost[v]) { sharedCost[v] = value; sharedPrevious[v] = u; }
            }
        }

        if (sharedPrevious[1] >= 0)
        {
            int node = 1;
            while (sharedPrevious[node] > 0) node = sharedPrevious[node];
            return sharedNodes[node];
        }

        // Fallback: pick the reachable corner closest to the target so bosses/enemies never freeze in place.
        int bestNode = -1;
        float bestDist = float.PositiveInfinity;
        for (int i = 2; i < n; i++)
        {
            if (sharedPrevious[i] < 0) continue;
            float d = (sharedNodes[i] - target).sqrMagnitude;
            if (d < bestDist) { bestDist = d; bestNode = i; }
        }
        if (bestNode >= 0)
        {
            int node = bestNode;
            while (sharedPrevious[node] > 0) node = sharedPrevious[node];
            return sharedNodes[node];
        }
        return start != from ? start : target;
    }
}
