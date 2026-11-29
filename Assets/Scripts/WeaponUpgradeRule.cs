using UnityEngine;

// Data-driven per-weapon upgrade policy for all 20 weapons and future 24/28-weapon expansions.
// Filler upgrades (ProjectileSpeed, single-target bullet/arrow Size) are excluded so every level-up feels impactful.
public static class WeaponUpgradeRule
{
    public enum StatKind { Attack, AttackSpeed, Caliber, Spread, Size, Thrust, ProjectileSpeed }

    public static bool Allows(EquippedWeapon w, StatKind stat)
    {
        if (w == null) return false;
        if (stat == StatKind.Attack || stat == StatKind.AttackSpeed) return true;
        // Remove low-impact ProjectileSpeed filler from all individual weapon pools.
        if (stat == StatKind.ProjectileSpeed) return false;

        // Chain Lightning: Spread is Chain Targets, Size is Chain Range. No duplicate Caliber.
        if (w.AttackType == WeaponAttackType.ChainLightning)
            return stat == StatKind.Spread || stat == StatKind.Size;

        // Reaper Scythe: always 360-degree spin. No Thrust, no unused arc Caliber.
        if (w.AttackType == WeaponAttackType.Reaper)
            return stat == StatKind.Spread || stat == StatKind.Size;

        // Sniper Rifle: high-impact single shot identity; exclude Spread and Size.
        if (w.Kind == SurvivorClassKind.Gunner && w.Choice == 2)
            return stat == StatKind.Caliber;

        // Rocket Launcher: AoE weapon keeps Size (blast scale), Caliber (blast radius), Spread (extra rockets).
        if (w.AttackType == WeaponAttackType.Rocket || (w.Kind == SurvivorClassKind.Gunner && w.Choice == 5))
            return stat == StatKind.Caliber || stat == StatKind.Spread || stat == StatKind.Size;

        // Knight melee weapons: Thrust is strictly exclusive to Rapier (Choice == 3); Size scales melee reach.
        if (w.Kind == SurvivorClassKind.Knight)
        {
            if (stat == StatKind.Thrust) return w.Choice == 3;
            if (stat == StatKind.Caliber && w.Choice == 3) return false;
            return stat == StatKind.Caliber || stat == StatKind.Spread || stat == StatKind.Size;
        }

        // Mage AoE weapons: Caliber (blast radius), Spread (multishot), Size (blast scale).
        if (w.Kind == SurvivorClassKind.Mage)
            return stat == StatKind.Caliber || stat == StatKind.Spread || stat == StatKind.Size;

        // Gunner bullets & Archer arrows: exclude low-impact Size; keep Caliber (damage/piercing/poison) & Spread.
        return stat == StatKind.Caliber || stat == StatKind.Spread;
    }

    // Slow heavy-hitter weapons gain higher damage steps on individual Attack upgrades so they keep pace with rapid-fire builds.
    public static int IndividualAttackSteps(EquippedWeapon w)
    {
        if (w == null) return 2;
        if (w.AttackType == WeaponAttackType.Rocket || w.AttackType == WeaponAttackType.Reaper) return 4;
        if (w.Kind == SurvivorClassKind.Gunner && w.Choice == 2) return 4; // Sniper
        if (w.Kind == SurvivorClassKind.Archer && w.Choice == 2) return 3; // Longbow
        if (w.Kind == SurvivorClassKind.Mage && w.Choice == 1) return 3;   // Explosive Magic
        if (w.Kind == SurvivorClassKind.Knight && w.Choice == 2) return 3; // Greatsword
        if (w.Choice == 5 && w.Kind != SurvivorClassKind.Archer) return 3; // Flame Launcher / Astral Orb / Battleaxe
        return 2;
    }

    public static string UpgradeTitle(EquippedWeapon w, StatKind stat)
    {
        if (w == null) return stat.ToString();
        switch (stat)
        {
            case StatKind.Attack:
                if (w.Kind == SurvivorClassKind.Gunner && w.Choice == 2) return "단발 고위력 강화";
                if (w.AttackType == WeaponAttackType.Rocket) return "폭발 피해 강화";
                return "공격력";
            case StatKind.AttackSpeed:
                if (w.Kind == SurvivorClassKind.Gunner && w.Choice == 3) return "연사 속도";
                if (w.Kind == SurvivorClassKind.Archer && w.Choice == 3) return "속사 가속";
                return "공격 속도";
            case StatKind.Spread:
                if (w.AttackType == WeaponAttackType.ChainLightning) return "연쇄 횟수";
                if (w.AttackType == WeaponAttackType.Reaper) return "연속 회전 베기";
                if (w.Kind == SurvivorClassKind.Knight) return w.Choice == 3 ? "연속 찌르기" : "연속 베기";
                if (w.Kind == SurvivorClassKind.Mage) return "다중 마법탄";
                if (w.Kind == SurvivorClassKind.Archer) return w.Choice == 1 ? "분산 화살 수" : "다중 화살";
                if (w.AttackType == WeaponAttackType.Rocket) return "추가 로켓";
                return w.Choice == 1 ? "산탄 수 증가" : "다중 사격";
            case StatKind.Size:
                if (w.AttackType == WeaponAttackType.ChainLightning) return "연쇄 거리";
                if (w.AttackType == WeaponAttackType.Reaper) return "회전 공격 범위";
                if (w.Kind == SurvivorClassKind.Knight) return w.Choice == 3 ? "찌르기 범위" : w.Choice == 2 ? "넓은 베기 범위" : "베기 범위";
                if (w.AttackType == WeaponAttackType.Rocket) return "로켓 폭발 크기";
                if (w.Kind == SurvivorClassKind.Mage) return "폭발 크기";
                return "공격 크기";
            case StatKind.Caliber:
                if (w.AttackType == WeaponAttackType.PoisonArrow) return "맹독 강화";
                if (w.AttackType == WeaponAttackType.Rocket) return "폭발 범위";
                if (w.Kind == SurvivorClassKind.Gunner && w.Choice == 2) return "철갑 탄두";
                if (w.Kind == SurvivorClassKind.Knight) return "검술 숙련";
                if (w.Kind == SurvivorClassKind.Archer) return "관통 화살";
                if (w.Kind == SurvivorClassKind.Mage) return "폭발 범위";
                return "탄두 강화";
            case StatKind.Thrust:
                return "직선 찌르기 강화";
            default:
                return "강화";
        }
    }
}
