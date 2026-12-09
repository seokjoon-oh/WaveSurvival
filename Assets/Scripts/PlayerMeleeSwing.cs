using System.Collections.Generic;
using UnityEngine;

public class PlayerMeleeSwing : MonoBehaviour
{
    private Transform owner;
    private KnightSustain.HitWindow sustainWindow;
    private Vector2 direction;
    private float radius, angle, age;
    private int damage, criticalTier, weaponSlot = -1;
    private DamageVisualKind damageVisual;
    private bool thrust;
    private float halfWidth;
    private LineRenderer thrustLine;
    private CombatTelegraph visual;
    private bool playedImpact;
    private bool soulReaperLifesteal;
    private static float nextReaperHealAt;
    // Private buffer: damage callbacks may change the shared live-enemy registry.
    private readonly List<EnemyChase> hitCandidates = new List<EnemyChase>(32);
    private readonly HashSet<EnemyChase> struck = new HashSet<EnemyChase>();

    public static void Spawn(Transform owner, Vector2 direction, float radius, float angle, int damage,
        KnightSustain.HitWindow sustainWindow = null, int criticalTier = 0, int weaponSlot = -1, Color? customColor = null, bool soulReaper = false)
    {
        var swing = new GameObject("Knight Slash").AddComponent<PlayerMeleeSwing>();
        swing.damageVisual = angle >= 359f ? DamageVisualKind.Heavy : DamageVisualKind.Normal;
        swing.criticalTier = 0; swing.owner = owner; swing.sustainWindow = sustainWindow;
        swing.direction = direction; swing.radius = radius; swing.angle = angle;
        swing.damage = damage; swing.weaponSlot = weaponSlot; swing.soulReaperLifesteal = soulReaper;
        Color tint = customColor ?? (angle >= 359f ? new Color(0.55f, 0.95f, 1f) : new Color(0.65f, 0.9f, 1f));
        tint.a *= CombatFeedbackFX.EffectAlpha;
        swing.visual = CombatTelegraph.Sector(owner.position, direction, radius, angle, tint, 0.18f);
    }

    public static void SpawnThrust(Transform owner, Vector2 direction, float length, float width, int damage,
        KnightSustain.HitWindow sustainWindow = null, int criticalTier = 0, int weaponSlot = -1)
    {
        var swing = new GameObject("Knight Piercing Thrust").AddComponent<PlayerMeleeSwing>();
        swing.damageVisual = DamageVisualKind.Heavy;
        swing.criticalTier = 0; swing.owner = owner; swing.sustainWindow = sustainWindow;
        swing.direction = direction.normalized; swing.radius = length;
        swing.damage = damage; swing.thrust = true; swing.halfWidth = width; swing.weaponSlot = weaponSlot;
        swing.thrustLine = swing.gameObject.AddComponent<LineRenderer>();
        var mat = ThrustMaterial; if (mat != null) swing.thrustLine.sharedMaterial = mat;
        swing.thrustLine.useWorldSpace = true; swing.thrustLine.positionCount = 2;
        swing.thrustLine.startWidth = swing.thrustLine.endWidth = width * 2f;
        float ea = CombatFeedbackFX.EffectAlpha;
        swing.thrustLine.startColor = new Color(1f, 0.85f, 0.35f, 0.8f * ea);
        swing.thrustLine.endColor = new Color(1f, 0.95f, 0.7f, 0.15f * ea);
        swing.thrustLine.sortingOrder = 18;
        swing.DrawThrust();
    }

    private static Material thrustMaterial;
    private static Material ThrustMaterial
    {
        get { if (thrustMaterial == null) { var shader = Shader.Find("Sprites/Default"); if (shader != null) thrustMaterial = new Material(shader); } return thrustMaterial; }
    }

    private void DrawThrust()
    {
        if (thrustLine == null || owner == null) return;
        thrustLine.SetPosition(0, owner.position);
        thrustLine.SetPosition(1, owner.position + (Vector3)(direction * radius));
    }

    private void Update()
    {
        if (owner == null || (GameManager.Instance != null && GameManager.Instance.IsGameOver)) { Destroy(gameObject); return; }
        if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked) return;
        // Active swing lasts 0.16s. A target is hit at most once per swing.
        EnemySpatialGrid.QueryCircle(owner.position, radius + 1.1f, hitCandidates);
        for (int i = 0; i < hitCandidates.Count; i++)
        {
            var enemy = hitCandidates[i];
            if (enemy == null || !enemy.isActiveAndEnabled || !enemy.IsAlive || struck.Contains(enemy)) continue;
            Vector2 offset = enemy.transform.position - owner.position;
            float bodyPad = enemy.IsBoss ? 0.65f : Mathf.Min(0.20f, enemy.CrowdRadius * 0.40f);
            if (thrust)
            {
                float forward = Vector2.Dot(offset, direction);
                float side = Mathf.Abs(offset.x * direction.y - offset.y * direction.x);
                if (forward < -bodyPad || forward > radius + bodyPad || side > halfWidth + bodyPad) continue;
            }
            else
            {
                float reach = radius + bodyPad;
                float angleGrace = enemy.IsBoss ? 12f : 0f;
                if (offset.sqrMagnitude > reach * reach || (offset.sqrMagnitude > 0.0001f && Vector2.Angle(direction, offset) > angle * 0.5f + angleGrace)) continue;
            }
            struck.Add(enemy);
            long before = enemy.CurrentHealth;
            enemy.TakeDamage(damage, criticalTier, damageVisual, weaponSlot);
            if (enemy.CurrentHealth < before)
            {
                Color slashCol = angle >= 359f ? new Color(0.55f, 1f, 0.78f, 0.95f) : thrust ? new Color(1f, 0.88f, 0.40f, 0.95f) : new Color(0.75f, 0.92f, 1f, 0.92f);
                ClassShotEffect.ShowSlashHit(enemy.transform.position, slashCol, angle >= 359f ? 0.70f : 0.52f);
                enemy.ApplyKnockback(offset.sqrMagnitude > 0.0001f ? offset.normalized : direction, angle >= 359f ? 3.2f : 2.4f, 0.06f);
                if (soulReaperLifesteal && !enemy.IsAlive && owner != null && Time.time >= nextReaperHealAt && Random.value < 0.08f)
                {
                    var hp = owner.GetComponent<PlayerHealth>();
                    if (hp != null && hp.CurrentHealth > 0 && hp.CurrentHealth < hp.MaxHealth)
                    {
                        nextReaperHealAt = Time.time + 10f;
                        hp.Heal(1);
                        KnightRecoveryEffect.Show(owner, 1, "영혼 수확");
                    }
                }
                if (!playedImpact)
                {
                    playedImpact = true;
                    PlayerAutoAttack.PlayMeleeImpact(owner);
                }
                // Only accepted damage can trigger recovery. Misses and blocked hits cannot.
                if (sustainWindow != null) sustainWindow.OnDamageDealt();
                RiftRelicSystem.OnMeleeHit(enemy, owner.position, damage, weaponSlot);
            }
        }
        if (visual != null) visual.DrawSector(owner.position, direction, radius, angle);
        DrawThrust();
        age += Time.deltaTime;
        if (age >= 0.16f) Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (visual != null) visual.Release();
    }
}
