using System.Collections.Generic;
using UnityEngine;

public enum FieldPowerupKind { Heal, Magnet, Stopwatch, Frenzy, Nuke }

// Global temporary field buffs inspired by Megabonk / Vampire Survivors powerups.
public static class FieldPowerupState
{
    public static float FreezeRemaining { get; private set; }
    public static float FrenzyRemaining { get; private set; }
    public static bool IsFrozen => FreezeRemaining > 0f;
    public static bool IsFrenzy => FrenzyRemaining > 0f;
    public static float AttackIntervalScale => IsFrenzy ? 0.65f : 1f;
    public static float MoveSpeedScale => IsFrenzy ? 1.22f : 1f;

    public static void Reset() { FreezeRemaining = 0f; FrenzyRemaining = 0f; }
    public static void TriggerFreeze(float seconds) { FreezeRemaining = Mathf.Max(FreezeRemaining, seconds); }
    public static void TriggerFrenzy(float seconds) { FrenzyRemaining = Mathf.Max(FrenzyRemaining, seconds); }

    public static void Tick(float dt)
    {
        if (FreezeRemaining > 0f) FreezeRemaining = Mathf.Max(0f, FreezeRemaining - dt);
        if (FrenzyRemaining > 0f) FrenzyRemaining = Mathf.Max(0f, FrenzyRemaining - dt);
    }
}

// A field pickup, not a permanent item/inventory system. Owned by the current player/run.
[DisallowMultipleComponent]
public class FieldRecovery : MonoBehaviour
{
    public const float DropChance = .01f;
    public const float PowerupDropChance = .012f;
    public const float DropCooldown = 20f;
    public const float PowerupCooldown = 26f;
    public const float Lifetime = 45f;
    public const int MaximumOnField = 2;
    private readonly List<RecoveryPickup> drops = new List<RecoveryPickup>();
    private PlayerHealth health;
    private float sinceDrop = DropCooldown;
    private float sincePowerup = PowerupCooldown * 0.5f;
    private int region = -1;

    private void Awake()
    {
        health = GetComponent<PlayerHealth>();
        region = ArenaFloorVisual.Active != null ? ArenaFloorVisual.Active.Region : 0;
        FieldPowerupState.Reset();
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.IsGameOver) { Clear(); FieldPowerupState.Reset(); return; }
        if (gm != null && gm.IsGameplayBlocked) return;
        FieldPowerupState.Tick(Time.deltaTime);
        int current = ArenaFloorVisual.Active != null ? ArenaFloorVisual.Active.Region : 0;
        if (region != current) { Clear(); region = current; }
        sinceDrop += Time.deltaTime;
        sincePowerup += Time.deltaTime;
    }

    public static bool Eligible(float roll, float elapsed, int count) => roll < DropChance && elapsed >= DropCooldown && count < MaximumOnField;

    public static void TryDrop(Vector3 position)
    {
        var xp = PlayerExperience.Active; if (xp == null) return;
        var source = xp.GetComponent<FieldRecovery>(); if (source != null) source.TrySpawn(position);
    }

    private void TrySpawn(Vector3 position)
    {
        drops.RemoveAll(p => p == null);
        var gm = GameManager.Instance;
        if (health == null || health.CurrentHealth <= 0 || (gm != null && gm.IsGameplayBlocked)) return;

        FieldPowerupKind chosenKind;
        if (!RiftPathChoice.BlocksFieldHealing && Eligible(Random.value, sinceDrop, drops.Count))
        {
            chosenKind = FieldPowerupKind.Heal;
            sinceDrop = 0f;
        }
        else if (drops.Count < MaximumOnField + 1 && sincePowerup >= PowerupCooldown && Random.value < PowerupDropChance)
        {
            float r = Random.value;
            chosenKind = r < 0.30f ? FieldPowerupKind.Magnet
                : r < 0.58f ? FieldPowerupKind.Frenzy
                : r < 0.82f ? FieldPowerupKind.Stopwatch
                : FieldPowerupKind.Nuke;
            sincePowerup = 0f;
        }
        else
        {
            return;
        }

        Vector2 point = position; bool found = TerrainCollision.IsFree(point, .5f);
        for (int ring = 1; ring <= 4 && !found; ring++)
            for (int i = 0; i < 12 && !found; i++)
            {
                float a = i * Mathf.PI * 2f / 12f; var test = (Vector2)position + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * ring * .5f;
                if (TerrainCollision.IsFree(test, .5f)) { point = test; found = true; }
            }
        if (!found) return;
        var go = new GameObject("Field Pickup " + chosenKind); go.transform.position = point;
        var pickup = go.AddComponent<RecoveryPickup>(); pickup.Initialize(this, health, chosenKind);
        drops.Add(pickup);
    }

    public void Forget(RecoveryPickup pickup) { drops.Remove(pickup); }
    private void Clear() { foreach (var p in drops) if (p != null) Destroy(p.gameObject); drops.Clear(); }
    private void OnDestroy() { Clear(); FieldPowerupState.Reset(); }
}
