using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerHealth), typeof(PlayerAutoAttack))]
public class KnightSustain : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float lifeStealChance = 0f;
    [SerializeField, Min(1)] private int healAmount = 1;
    [SerializeField, Min(0.1f)] private float recoveryCooldown = 4f;
    private PlayerHealth health;
    private PlayerAutoAttack attack;
    private float nextRecoveryTime;
    public float BaseChance => Mathf.Clamp01(lifeStealChance);
    public float Chance
    {
        get
        {
            var skills = GetComponent<ClassSkillController>();
            return Mathf.Clamp01(BaseChance + (skills != null ? skills.ExtraLifeStealChance : 0f));
        }
    }
    public int HealAmount => Mathf.Max(1, healAmount);
    public float Cooldown => Mathf.Max(4f, recoveryCooldown);
    private void Awake()
    {
        health = GetComponent<PlayerHealth>(); attack = GetComponent<PlayerAutoAttack>();
    }
    public void ResetForRun() { nextRecoveryTime = 0f; }
    public HitWindow NewAttack() { return new HitWindow(this); }

    // One shared token for the main swing and every extra swing in this attack.
    public sealed class HitWindow
    {
        private readonly KnightSustain source;
        private bool rolled;
        public HitWindow(KnightSustain source) { this.source = source; }
        public void OnDamageDealt()
        {
            if (rolled) return;
            rolled = true;
            if (source != null && source.isActiveAndEnabled)
            {
                var skills = source.GetComponent<ClassSkillController>();
                if (skills != null) skills.RecordMeleeHit();
                source.TryRecover();
            }
        }
    }
    private void TryRecover()
    {
        // Lifesteal retired in favor of Iron Armor shield passive.
        return;
        var gm = GameManager.Instance;
        if (attack == null || !attack.IsConfigured || attack.CurrentClass != SurvivorClassKind.Knight ||
            health == null || health.CurrentHealth <= 0 || health.CurrentHealth >= health.MaxHealth ||
            (gm != null && gm.IsGameplayBlocked) || Time.time < nextRecoveryTime) return;
        if (Chance <= 0f || (Chance < 1f && Random.value >= Chance)) return;
        int before = health.CurrentHealth;
        health.Heal(HealAmount);
        int gained = health.CurrentHealth - before;
        if (gained <= 0) return;
        nextRecoveryTime = Time.time + Cooldown;
        KnightRecoveryEffect.Show(transform, gained);
    }
}
