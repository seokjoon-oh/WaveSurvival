using System.Collections.Generic;
using UnityEngine;

// Run after movement. Work from a snapshot so pair order does not bias the crowd.
[DefaultExecutionOrder(200)]
[DisallowMultipleComponent]
public class EnemyCrowdSeparation : MonoBehaviour
{
    [SerializeField] private bool enableSeparation = true;
    [SerializeField, Min(0f)] private float separationStrength = 18f;
    [SerializeField, Min(0f)] private float maxPushSpeed = 5.5f;
    private readonly List<EnemyChase> enemies = new List<EnemyChase>();
    private readonly List<Vector2> positions = new List<Vector2>();
    private readonly List<Vector2> pushes = new List<Vector2>();
    private readonly Dictionary<Vector2Int, List<int>> grid = new Dictionary<Vector2Int, List<int>>();
    private readonly Stack<List<int>> buckets = new Stack<List<int>>();
    private float cellSize;

    private Vector2Int Cell(Vector2 point)
    {
        return new Vector2Int(Mathf.FloorToInt(point.x / cellSize), Mathf.FloorToInt(point.y / cellSize));
    }

    private void LateUpdate()
    {
        if (!enableSeparation || Time.deltaTime <= 0f ||
            (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)) return;
        foreach (var bucket in grid.Values) { bucket.Clear(); buckets.Push(bucket); }
        grid.Clear(); enemies.Clear(); positions.Clear(); pushes.Clear();
        float largestRadius = 0.1f;
        foreach (var enemy in EnemyChase.Live)
        {
            if (enemy == null || !enemy.IsAlive) continue;
            enemies.Add(enemy);
            positions.Add(enemy.transform.position);
            pushes.Add(Vector2.zero);
            largestRadius = Mathf.Max(largestRadius, enemy.CrowdRadius);
        }
        cellSize = largestRadius * 2f;
        for (int i = 0; i < enemies.Count; i++)
        {
            Vector2Int key = Cell(positions[i]);
            if (!grid.TryGetValue(key, out var bucket))
            {
                bucket = buckets.Count > 0 ? buckets.Pop() : new List<int>();
                grid.Add(key, bucket);
            }
            bucket.Add(i);
        }
        for (int i = 0; i < enemies.Count; i++)
        {
            Vector2Int cell = Cell(positions[i]);
            for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
            {
                if (!grid.TryGetValue(cell + new Vector2Int(x, y), out var bucket)) continue;
                for (int bIdx = 0; bIdx < bucket.Count; bIdx++)
                {
                    int j = bucket[bIdx];
                    if (j <= i) continue;
                    var enemyA = enemies[i];
                    var enemyB = enemies[j];
                    bool moveA = enemyA.CanReceiveSeparation;
                    bool moveB = enemyB.CanReceiveSeparation;
                    if (!moveA && !moveB) continue;
                    float required = enemyA.CrowdRadius + enemyB.CrowdRadius;
                    Vector2 delta = positions[i] - positions[j];
                    if (delta.sqrMagnitude >= required * required) continue;
                    float distance = delta.magnitude;
                    Vector2 direction;
                    if (distance > 0.0001f) direction = delta / distance;
                    else
                    {
                        uint hash = unchecked((uint)(i + 1) * 73856093u ^ (uint)(j + 1) * 19349663u);
                        float angle = (hash % 360u) * Mathf.Deg2Rad;
                        direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    }

                    float overlap = required - distance;
                    float shareA, shareB;
                    if (moveA && moveB)
                    {
                        // Asymmetric mass-weighted separation: heavies & fast/dasher roles push slower/smaller roles aside.
                        float massA = enemyA.CrowdMass;
                        float massB = enemyB.CrowdMass;
                        float total = massA + massB;
                        shareA = massB / total;
                        shareB = massA / total;
                    }
                    else
                    {
                        shareA = moveA ? 1f : 0f;
                        shareB = moveB ? 1f : 0f;
                    }

                    // Tangential slip when a faster enemy is obstructed by a slower one.
                    Vector2 tangent = new Vector2(-direction.y, direction.x) * (((i + j) & 1) == 0 ? 1f : -1f);
                    float speedDiff = enemyA.MoveSpeed - enemyB.MoveSpeed;
                    if (moveA && speedDiff > 0.35f) pushes[i] += tangent * (overlap * 0.35f);
                    else if (moveB && speedDiff < -0.35f) pushes[j] -= tangent * (overlap * 0.35f);

                    if (moveA) pushes[i] += direction * (overlap * shareA);
                    if (moveB) pushes[j] -= direction * (overlap * shareB);
                }
            }
        }
        float response = 1f - Mathf.Exp(-Mathf.Max(0f, separationStrength) * Time.deltaTime);
        float maxStep = Mathf.Max(0f, maxPushSpeed) * Time.deltaTime;
        for (int i = 0; i < enemies.Count; i++)
        {
            if (!enemies[i].CanReceiveSeparation) continue;
            Vector2 step = Vector2.ClampMagnitude(pushes[i] * response, maxStep);
            if (step.sqrMagnitude < 0.0000001f) continue;
            Vector3 position = enemies[i].transform.position + (Vector3)step;
            if (WorldBounds2D.Active != null)
                position = WorldBounds2D.Active.Clamp(position, enemies[i].CrowdRadius);
            enemies[i].transform.position = TerrainCollision.Move(enemies[i].transform.position, position, enemies[i].CrowdRadius);
        }
    }
}
