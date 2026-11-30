using System.Collections.Generic;
using UnityEngine;

public enum ElementTag
{
    None = 0,
    Fire = 1,
    Frost = 2,
    Lightning = 3,
    Poison = 4,
    Void = 5
}

// Phase 100: Lightweight Elemental Resonance system.
// Existing elemental weapons naturally prime enemies for 3.5s; hitting a primed enemy with a complementary element
// triggers a balanced, rate-limited elemental reaction (zero attack-table rewrite, zero WebGL GC pressure).
public static class ElementalResonance
{
    private struct PrimeState
    {
        public ElementTag Element;
        public float ExpiresAt;
        public float ReactionCooldownUntil;
        public float VulnerableUntil;
        public float VulnerableBonus;
    }

    private static readonly Dictionary<int, PrimeState> states = new Dictionary<int, PrimeState>(256);
    private static readonly List<EnemyChase> scratch = new List<EnemyChase>(24);
    private static PlayerAutoAttack cachedAttack;
    private static float nextCalloutAt;

    public static void ResetForRun()
    {
        states.Clear();
        cachedAttack = null;
        nextCalloutAt = 0f;
    }

    public static ElementTag ElementOf(EquippedWeapon w)
    {
        if (w == null) return ElementTag.None;
        string name = w.Evolved && !string.IsNullOrEmpty(w.EvolutionName) ? w.EvolutionName : w.Name;
        if (string.IsNullOrEmpty(name)) return ElementTag.None;

        // Transcendent & Evolved elemental tags
        if (name == "빙결 화염포") return Time.frameCount % 2 == 0 ? ElementTag.Fire : ElementTag.Frost;
        if (name == "역병 뇌전") return Time.frameCount % 2 == 0 ? ElementTag.Poison : ElementTag.Lightning;
        if (name == "운석 포격" || name == "화염 대검" || name == "종말의 화력포" || name == "파멸의 성검") return ElementTag.Fire;
        if (name == "서리 낫") return ElementTag.Frost;
        if (name == "뇌전 산탄포" || name == "폭풍 연발" || name == "별빛 신기전") return ElementTag.Lightning;
        if (name == "영혼 수확자") return ElementTag.Poison;
        if (name == "성좌 레일건" || name == "비전 폭풍봉" || name == "공허의 대현자") return ElementTag.Void;

        // Base weapon elemental tags
        if (name == "화염탄 발사기" || name == "폭렬 마법" || name == "로켓 발사기") return ElementTag.Fire;
        if (name == "빙결궁") return ElementTag.Frost;
        if (name == "연쇄 번개") return ElementTag.Lightning;
        if (name == "맹독궁") return ElementTag.Poison;
        if (name == "성좌 구체") return ElementTag.Void;

        return ElementTag.None;
    }

    public static int ModifyIncomingDamage(EnemyChase enemy, int damage)
    {
        if (enemy == null || damage <= 0 || states.Count == 0) return damage;
        int id = enemy.GetEntityId().GetHashCode();
        if (states.TryGetValue(id, out var st) && Time.time <= st.VulnerableUntil && st.VulnerableBonus > 0f)
            return Mathf.CeilToInt(damage * (1f + st.VulnerableBonus));
        return damage;
    }

    public static void OnWeaponHit(EnemyChase enemy, int weaponSlot, int dealtDamage)
    {
        if (enemy == null || weaponSlot < 0 || dealtDamage <= 0) return;
        if (cachedAttack == null) cachedAttack = Object.FindAnyObjectByType<PlayerAutoAttack>();
        if (cachedAttack == null || !cachedAttack.IsConfigured) return;

        var w = cachedAttack.WeaponAt(weaponSlot);
        ElementTag incoming = ElementOf(w);
        if (incoming == ElementTag.None) return;

        int id = enemy.GetEntityId().GetHashCode();
        if (states.Count > 400) states.Clear();

        states.TryGetValue(id, out var st);
        float now = Time.time;

        // Check for complementary elemental reaction if enemy is primed and off per-enemy cooldown
        if (st.Element != ElementTag.None && st.Element != incoming && now <= st.ExpiresAt && now >= st.ReactionCooldownUntil)
        {
            ElementTag a = st.Element;
            ElementTag b = incoming;
            bool reacted = TryTriggerReaction(enemy, a, b, dealtDamage, ref st);
            if (reacted)
            {
                st.Element = ElementTag.None;
                st.ExpiresAt = 0f;
                st.ReactionCooldownUntil = now + 1.8f;
                states[id] = st;
                return;
            }
        }

        // Otherwise prime the enemy with the incoming element for 3.5s
        st.Element = incoming;
        st.ExpiresAt = now + 3.5f;
        states[id] = st;
    }

    public static void OnEnemyKilled(EnemyChase enemy)
    {
        if (enemy == null || states.Count == 0) return;
        states.Remove(enemy.GetEntityId().GetHashCode());
    }

    private static bool PairIs(ElementTag a, ElementTag b, ElementTag x, ElementTag y)
        => (a == x && b == y) || (a == y && b == x);

    private static void ShowReactionText(Transform target, string label)
    {
        if (target == null || Time.time < nextCalloutAt) return;
        nextCalloutAt = Time.time + 0.55f;
        KnightRecoveryEffect.Show(target, 0, label);
    }

    private static bool TryTriggerReaction(EnemyChase enemy, ElementTag a, ElementTag b, int baseDamage, ref PrimeState st)
    {
        Vector3 pos = enemy.transform.position;

        // 1. Fire + Frost -> 열충격 (Thermal Shock): burst + 3s +15% vulnerability
        if (PairIs(a, b, ElementTag.Fire, ElementTag.Frost))
        {
            int bonus = Mathf.Max(100, Mathf.CeilToInt(baseDamage * 0.35f));
            st.VulnerableUntil = Time.time + 3.0f;
            st.VulnerableBonus = Mathf.Max(st.VulnerableBonus, 0.15f);
            ClassShotEffect.ShowExplosion(pos, 1.85f, new Color(0.70f, 0.92f, 1f, 0.55f));
            if (enemy.IsAlive) enemy.TakeDamage(bonus, 0, DamageVisualKind.Heavy, -1);
            ShowReactionText(enemy.transform, "열충격!");
            return true;
        }

        // 2. Fire + Poison -> 부식 폭발 (Corrosive Blast): AoE blast (60% damage, radius 2.2)
        if (PairIs(a, b, ElementTag.Fire, ElementTag.Poison))
        {
            int blast = Mathf.Max(120, Mathf.CeilToInt(baseDamage * 0.60f));
            ClassShotEffect.ShowExplosion(pos, 2.2f, new Color(0.55f, 0.96f, 0.30f, 0.52f));
            EnemySpatialGrid.QueryCircle(pos, 2.2f, scratch);
            for (int i = 0; i < scratch.Count; i++)
            {
                var foe = scratch[i];
                if (foe == null || !foe.IsAlive) continue;
                foe.TakeDamage(blast, 0, DamageVisualKind.Heavy, -1);
            }
            ShowReactionText(enemy.transform, "부식 폭발!");
            return true;
        }

        // 3. Frost + Lightning -> 과전도 (Superconduct): chain shock to up to 3 nearby enemies (50% dmg + knockback)
        if (PairIs(a, b, ElementTag.Frost, ElementTag.Lightning))
        {
            int arcDmg = Mathf.Max(100, Mathf.CeilToInt(baseDamage * 0.50f));
            ClassShotEffect.ShowExplosion(pos, 1.7f, new Color(0.55f, 0.85f, 1f, 0.55f));
            EnemySpatialGrid.QueryCircle(pos, 3.2f, scratch);
            int hits = 0;
            for (int i = 0; i < scratch.Count && hits < 3; i++)
            {
                var foe = scratch[i];
                if (foe == null || !foe.IsAlive) continue;
                foe.TakeDamage(arcDmg, 0, DamageVisualKind.Normal, -1);
                Vector2 push = (Vector2)(foe.transform.position - pos);
                if (push.sqrMagnitude > 0.001f) foe.ApplyKnockback(push.normalized, foe.IsBoss ? 0.3f : 1.8f, 0.05f);
                hits++;
            }
            ShowReactionText(enemy.transform, "과전도!");
            return true;
        }

        // 4. Void + any other element -> 균열 붕괴 (Rift Collapse): bonus implosion + 3s +12% vulnerability
        if (a == ElementTag.Void || b == ElementTag.Void)
        {
            int bonus = Mathf.Max(120, Mathf.CeilToInt(baseDamage * 0.45f));
            st.VulnerableUntil = Time.time + 3.0f;
            st.VulnerableBonus = Mathf.Max(st.VulnerableBonus, 0.12f);
            ClassShotEffect.ShowExplosion(pos, 2.0f, new Color(0.76f, 0.40f, 1f, 0.56f));
            if (enemy.IsAlive) enemy.TakeDamage(bonus, 0, DamageVisualKind.Heavy, -1);
            ShowReactionText(enemy.transform, "균열 붕괴!");
            return true;
        }

        return false;
    }
}
