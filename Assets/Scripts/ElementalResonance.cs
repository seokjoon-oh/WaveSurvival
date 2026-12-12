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
        public int SourceSlot;
        public float ExpiresAt;
        public float ReactionCooldownUntil;
        public float VulnerableUntil;
        public float VulnerableBonus;
    }

    private static readonly Dictionary<EntityId, PrimeState> states = new Dictionary<EntityId, PrimeState>(256);
    private static readonly Dictionary<EntityId, float> weaknessVfxCooldown = new Dictionary<EntityId, float>(16);
    private static readonly List<EnemyChase> scratch = new List<EnemyChase>(24);
    private static PlayerAutoAttack cachedAttack;
    private static float nextCalloutAt;

    public static void ResetForRun()
    {
        states.Clear();
        weaknessVfxCooldown.Clear();
        cachedAttack = null;
        nextCalloutAt = 0f;
    }

    public static ElementTag ElementOfName(string name)
    {
        if (string.IsNullOrEmpty(name)) return ElementTag.None;
        if (name == "빙결 화염포") return ElementTag.Fire;
        if (name == "역병 뇌전") return ElementTag.Lightning;
        if (name == "운석 포격" || name == "화염 대검" || name == "용암 전투도끼" || name == "종말의 화력포" || name == "파멸의 성검") return ElementTag.Fire;
        if (name == "서리 낫" || name == "서리 유탄포" || name == "빙결 사신낫" || name == "별빛 신기전") return ElementTag.Frost;
        if (name == "뇌전 산탄포" || name == "뇌전 쌍발총" || name == "폭풍 연발") return ElementTag.Lightning;
        if (name == "영혼 수확자" || name == "독침 세검" || name == "맹독 폭우궁") return ElementTag.Poison;
        if (name == "성좌 레일건" || name == "비전 폭풍봉" || name == "공허 저격포" || name == "비전 발도검" || name == "마검 아케인" || name == "공허의 대현자") return ElementTag.Void;
        if (name == "화염탄 발사기" || name == "폭렬 마법" || name == "로켓 발사기") return ElementTag.Fire;
        if (name == "빙결궁") return ElementTag.Frost;
        if (name == "연쇄 번개") return ElementTag.Lightning;
        if (name == "맹독궁") return ElementTag.Poison;
        if (name == "성좌 구체") return ElementTag.Void;
        return ElementTag.None;
    }

    public static string BadgeOfName(string name)
    {
        if (name == "창세의 원초병기") return " <color=#FFE89E>[창세]</color>";
        if (name == "빙결 화염포") return " <color=#FF8844>[화염]</color><color=#7FE2FF>[빙결]</color>";
        if (name == "역병 뇌전") return " <color=#7DFF66>[독]</color><color=#FFE566>[번개]</color>";
        switch (ElementOfName(name))
        {
            case ElementTag.Fire: return " <color=#FF8844>[화염]</color>";
            case ElementTag.Frost: return " <color=#7FE2FF>[빙결]</color>";
            case ElementTag.Lightning: return " <color=#FFE566>[번개]</color>";
            case ElementTag.Poison: return " <color=#7DFF66>[독]</color>";
            case ElementTag.Void: return " <color=#C996FF>[공허]</color>";
            default: return "";
        }
    }

    public static string ActiveResonanceSummary(PlayerAutoAttack attack)
    {
        if (attack == null || !attack.IsConfigured) return "";
        bool fire = false, frost = false, lightning = false, poison = false, voidEl = false;
        for (int i = 0; i < attack.WeaponCount; i++)
        {
            var w = attack.WeaponAt(i);
            if (w == null) continue;
            string n = w.Evolved && !string.IsNullOrEmpty(w.EvolutionName) ? w.EvolutionName : w.Name;
            if (n == "빙결 화염포") { fire = true; frost = true; continue; }
            if (n == "역병 뇌전") { poison = true; lightning = true; continue; }
            switch (ElementOfName(n))
            {
                case ElementTag.Fire: fire = true; break;
                case ElementTag.Frost: frost = true; break;
                case ElementTag.Lightning: lightning = true; break;
                case ElementTag.Poison: poison = true; break;
                case ElementTag.Void: voidEl = true; break;
            }
        }
        var active = new List<string>(4);
        if (attack.WeaponCount >= 2)
        {
            if (fire && frost) active.Add("열충격");
            if (fire && poison) active.Add("부식 폭발");
            if (frost && lightning) active.Add("과전도");
            if (voidEl && (fire || frost || lightning || poison)) active.Add("균열 붕괴");
        }
        return active.Count > 0 ? string.Join(" · ", active) : "";
    }

    private static bool dualFireFrostToggle, dualPoisonLightningToggle;
    private static int genesisElementCycle;

    public static ElementTag ElementOf(EquippedWeapon w)
    {
        if (w == null) return ElementTag.None;
        string name = w.Evolved && !string.IsNullOrEmpty(w.EvolutionName) ? w.EvolutionName : w.Name;
        if (string.IsNullOrEmpty(name)) return ElementTag.None;

        if (name == "창세의 원초병기")
        {
            int c = genesisElementCycle++ & 3;
            return c == 0 ? ElementTag.Fire : c == 1 ? ElementTag.Frost : c == 2 ? ElementTag.Lightning : ElementTag.Void;
        }
        if (name == "빙결 화염포") { dualFireFrostToggle = !dualFireFrostToggle; return dualFireFrostToggle ? ElementTag.Fire : ElementTag.Frost; }
        if (name == "역병 뇌전") { dualPoisonLightningToggle = !dualPoisonLightningToggle; return dualPoisonLightningToggle ? ElementTag.Poison : ElementTag.Lightning; }
        return ElementOfName(name);
    }

    public static int ModifyIncomingDamage(EnemyChase enemy, int damage)
        => ModifyIncomingDamage(enemy, damage, -1);

    private static bool IsBossWeakTo(EnemyChase boss, ElementTag element)
    {
        if (boss == null || !boss.IsBoss || element == ElementTag.None) return false;
        switch (boss.EncounterRegion)
        {
            case 0: return element == ElementTag.Fire || element == ElementTag.Lightning; // 그란딘
            case 1: return element == ElementTag.Frost || element == ElementTag.Void;     // 발락
            case 2: return element == ElementTag.Fire || element == ElementTag.Poison;    // 브로키스
            default: return element == ElementTag.Lightning || element == ElementTag.Void;// 엔드리스 아자르
        }
    }

    private static ElementTag MatchBossWeakness(EnemyChase boss, EquippedWeapon w)
    {
        if (boss == null || !boss.IsBoss || w == null) return ElementTag.None;
        string name = w.Evolved && !string.IsNullOrEmpty(w.EvolutionName) ? w.EvolutionName : w.Name;
        if (string.IsNullOrEmpty(name)) return ElementTag.None;
        if (name == "창세의 원초병기")
        {
            if (boss.EncounterRegion == 0) return ElementTag.Fire;
            if (boss.EncounterRegion == 1) return ElementTag.Frost;
            if (boss.EncounterRegion == 2) return ElementTag.Fire;
            return ElementTag.Void;
        }
        if (name == "빙결 화염포")
        {
            if (IsBossWeakTo(boss, ElementTag.Fire)) return ElementTag.Fire;
            if (IsBossWeakTo(boss, ElementTag.Frost)) return ElementTag.Frost;
            return ElementTag.None;
        }
        if (name == "역병 뇌전")
        {
            if (IsBossWeakTo(boss, ElementTag.Lightning)) return ElementTag.Lightning;
            if (IsBossWeakTo(boss, ElementTag.Poison)) return ElementTag.Poison;
            return ElementTag.None;
        }
        ElementTag el = ElementOfName(name);
        return IsBossWeakTo(boss, el) ? el : ElementTag.None;
    }

    public static int ModifyIncomingDamage(EnemyChase enemy, int damage, int weaponSlot)
    {
        if (enemy == null || damage <= 0) return damage;
        EntityId id = enemy.GetEntityId();
        if (states.Count > 0 && states.TryGetValue(id, out var st) && Time.time <= st.VulnerableUntil && st.VulnerableBonus > 0f)
            damage = Mathf.CeilToInt(damage * (1f + st.VulnerableBonus));

        if (enemy.IsBoss && weaponSlot >= 0)
        {
            if (cachedAttack == null) cachedAttack = Object.FindAnyObjectByType<PlayerAutoAttack>();
            if (cachedAttack != null && cachedAttack.IsConfigured)
            {
                var w = cachedAttack.WeaponAt(weaponSlot);
                ElementTag weak = MatchBossWeakness(enemy, w);
                if (weak != ElementTag.None)
                {
                    damage = Mathf.CeilToInt(damage * 1.20f);
                    float now = Time.time;
                    if (!weaknessVfxCooldown.TryGetValue(id, out float nextAt) || now >= nextAt)
                    {
                        weaknessVfxCooldown[id] = now + 0.55f;
                        ClassShotEffect.ShowBossWeaknessBreak(enemy.transform.position, weak, enemy.CrowdRadius);
                    }
                }
            }
        }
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

        EntityId id = enemy.GetEntityId();
        if (states.Count > 400) states.Clear();

        states.TryGetValue(id, out var st);
        float now = Time.time;

        // Check for complementary elemental reaction ONLY across 2 different weapon slots (no solo self-proc on dual-tag weapons)
        if (st.Element != ElementTag.None && st.SourceSlot != weaponSlot && st.Element != incoming && now <= st.ExpiresAt && now >= st.ReactionCooldownUntil)
        {
            ElementTag a = st.Element;
            ElementTag b = incoming;
            bool reacted = TryTriggerReaction(enemy, a, b, dealtDamage, ref st);
            if (reacted) AchievementSystem.Unlock("resonance_1");
            if (reacted)
            {
                st.Element = ElementTag.None;
                st.ExpiresAt = 0f;
                st.ReactionCooldownUntil = now + 2.4f;
                states[id] = st;
                return;
            }
        }

        // Otherwise prime the enemy with the incoming element for 3.5s
        st.Element = incoming;
        st.SourceSlot = weaponSlot;
        st.ExpiresAt = now + 3.5f;
        states[id] = st;
    }

    public static void OnEnemyKilled(EnemyChase enemy)
    {
        if (enemy == null) return;
        EntityId id = enemy.GetEntityId();
        if (states.Count > 0) states.Remove(id);
        if (weaknessVfxCooldown.Count > 0) weaknessVfxCooldown.Remove(id);
    }

    private static bool PairIs(ElementTag a, ElementTag b, ElementTag x, ElementTag y)
        => (a == x && b == y) || (a == y && b == x);

    private static void ShowReactionText(EnemyChase enemy, string label)
    {
        // Show crisp reaction text only on Bosses, Midbosses, and Elites to keep normal mob combat uncluttered.
        if (enemy == null || (!enemy.IsBoss && enemy.EncounterRole != 'E') || Time.time < nextCalloutAt) return;
        nextCalloutAt = Time.time + 1.1f;
        KnightRecoveryEffect.Show(enemy.transform, 0, label);
    }

    private static bool TryTriggerReaction(EnemyChase enemy, ElementTag a, ElementTag b, int baseDamage, ref PrimeState st)
    {
        Vector3 pos = enemy.transform.position;

        // 1. Fire + Frost -> 열충격 (Thermal Shock): burst + 3s +15% vulnerability
        if (PairIs(a, b, ElementTag.Fire, ElementTag.Frost))
        {
            int bonus = Mathf.Max(60, Mathf.CeilToInt(baseDamage * 0.24f));
            st.VulnerableUntil = Time.time + 3.0f;
            st.VulnerableBonus = Mathf.Max(st.VulnerableBonus, 0.12f);
            ClassShotEffect.ShowExplosion(pos, 1.85f, new Color(0.70f, 0.92f, 1f, 0.55f));
            if (enemy.IsAlive) enemy.TakeDamage(bonus, 0, DamageVisualKind.Heavy, -1);
            ShowReactionText(enemy, "열충격!");
            return true;
        }

        // 2. Fire + Poison -> 부식 폭발 (Corrosive Blast): AoE blast (60% damage, radius 2.2)
        if (PairIs(a, b, ElementTag.Fire, ElementTag.Poison))
        {
            int blast = Mathf.Max(80, Mathf.CeilToInt(baseDamage * 0.42f));
            ClassShotEffect.ShowExplosion(pos, 2.0f, new Color(0.55f, 0.96f, 0.30f, 0.52f));
            EnemySpatialGrid.QueryCircle(pos, 2.0f, scratch);
            for (int i = 0; i < scratch.Count; i++)
            {
                var foe = scratch[i];
                if (foe == null || !foe.IsAlive) continue;
                foe.TakeDamage(blast, 0, DamageVisualKind.Heavy, -1);
            }
            ShowReactionText(enemy, "부식 폭발!");
            return true;
        }

        // 3. Frost + Lightning -> 과전도 (Superconduct): chain shock to up to 3 nearby enemies (50% dmg + knockback)
        if (PairIs(a, b, ElementTag.Frost, ElementTag.Lightning))
        {
            int arcDmg = Mathf.Max(70, Mathf.CeilToInt(baseDamage * 0.35f));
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
            ShowReactionText(enemy, "과전도!");
            return true;
        }

        // 4. Void + any other element -> 균열 붕괴 (Rift Collapse): bonus implosion + 3s +12% vulnerability
        if (a == ElementTag.Void || b == ElementTag.Void)
        {
            int bonus = Mathf.Max(80, Mathf.CeilToInt(baseDamage * 0.32f));
            st.VulnerableUntil = Time.time + 3.0f;
            st.VulnerableBonus = Mathf.Max(st.VulnerableBonus, 0.10f);
            ClassShotEffect.ShowExplosion(pos, 2.0f, new Color(0.76f, 0.40f, 1f, 0.56f));
            if (enemy.IsAlive) enemy.TakeDamage(bonus, 0, DamageVisualKind.Heavy, -1);
            ShowReactionText(enemy, "균열 붕괴!");
            return true;
        }

        return false;
    }
}
