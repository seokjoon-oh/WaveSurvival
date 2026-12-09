// Pure encounter policy. Dash variants have distinct, locked trajectories.
public static class EncounterPatterns
{
    public enum Kind
    {
        Slash, Dash, Fan, Slam, Nova, Cross, ReturnDash, FlankDash, Leap, FlameZone,
        SpiralNova, StaggerSlam, ShockwaveRing, CrossBeam, RandomScatter, MeteorRain, DoubleRing, EmberTempest, RotatingCrossBeam,
        // Stage 3 (Frosthold) exclusive mob & boss patterns
        IceSlideDash, IcicleDrop, FrostWave, FrostRake, IciclePillar, FrostRing, AbsoluteZero, BlizzardMirage, FrostLeap
    }

    public static bool IsDash(Kind kind) => kind == Kind.Dash || kind == Kind.ReturnDash || kind == Kind.FlankDash || kind == Kind.IceSlideDash;

    public static Kind Choose(char role, int region, int cycle) => Choose(role, region, cycle, false, false);

    public static Kind Choose(char role, int region, int cycle, bool phase3, bool endless = false)
    {
        // Normal / Heavy / Elite mobs strictly use mob-tier patterns (never boss signature patterns).
        if (endless)
        {
            if (role == 'U') return cycle % 2 == 1 ? Kind.Cross : Kind.ReturnDash;
            if (role == 'V') return cycle % 2 == 1 ? Kind.Fan : Kind.FlankDash;
            if (role == 'J') return cycle % 2 == 1 ? Kind.Slam : Kind.Leap;
            if (role == 'F' || role == 'D') return cycle % 3 == 2 ? Kind.ReturnDash : Kind.Dash;
            if (role == 'E') return cycle % 3 == 0 ? Kind.Fan : cycle % 3 == 1 ? Kind.StaggerSlam : Kind.Nova;
            if (role == 'N') return cycle % 3 == 2 ? Kind.Dash : Kind.Slash;
            if (role == 'H') return cycle % 4 == 2 ? Kind.Cross : cycle % 4 == 3 ? Kind.StaggerSlam : Kind.Slam;
        }

        // Stage 3 (Frosthold, region == 2) dedicated ice mob patterns
        if (region == 2 && role != 'B' && role != 'M')
        {
            if (role == 'U' || role == 'F' || role == 'D') return Kind.IceSlideDash;
            if (role == 'V') return cycle % 2 == 0 ? Kind.IceSlideDash : Kind.FlankDash;
            if (role == 'E') return cycle % 2 == 0 ? Kind.IcicleDrop : Kind.FrostWave;
            if (role == 'H') return cycle % 3 == 2 ? Kind.Slam : Kind.FrostWave;
            if (role == 'J') return Kind.Leap;
            if (role == 'N') return Kind.Slash;
        }

        if (role == 'U') return Kind.ReturnDash;
        if (role == 'V') return Kind.FlankDash;
        if (role == 'J') return Kind.Leap;
        if (role == 'F' || role == 'D') return (region >= 1 && cycle % 3 == 2) ? Kind.ReturnDash : Kind.Dash;
        // Ranged Elites: clean mob-tier ranged patterns only (no boss DoubleRing / SpiralNova)
        if (role == 'E')
        {
            if (region >= 1)
                return cycle % 3 == 0 ? Kind.Fan : cycle % 3 == 1 ? Kind.StaggerSlam : Kind.Nova;
            return cycle % 3 == 2 ? Kind.StaggerSlam : Kind.Fan;
        }
        if (role == 'N') return Kind.Slash;
        // Heavies: Slam and Cross shockwaves only (no boss ShockwaveRing / MeteorRain)
        if (role == 'H') return cycle % 3 == 2 ? Kind.Cross : Kind.Slam;

        // Void Bosses (region >= 3 / Endless): Azar (12-pattern Void Master) vs Void Arbiter (6-pattern midboss)
        if ((endless || region >= 3) && (role == 'B' || role == 'M'))
        {
            if (role == 'M')
            {
                switch (cycle % 6)
                {
                    case 0: return Kind.CrossBeam;
                    case 1: return Kind.DoubleRing;
                    case 2: return Kind.ReturnDash;
                    case 3: return Kind.SpiralNova;
                    case 4: return Kind.MeteorRain;
                    default: return Kind.ShockwaveRing;
                }
            }
            switch (cycle % 12)
            {
                case 0: return Kind.RotatingCrossBeam;
                case 1: return Kind.EmberTempest;
                case 2: return Kind.Leap;
                case 3: return Kind.DoubleRing;
                case 4: return Kind.SpiralNova;
                case 5: return Kind.MeteorRain;
                case 6: return Kind.ReturnDash;
                case 7: return Kind.Cross;
                case 8: return Kind.RandomScatter;
                case 9: return Kind.ShockwaveRing;
                case 10: return Kind.StaggerSlam;
                default: return Kind.FlankDash;
            }
        }

        // Stage 3 Bosses (region == 2: Frosthold) — 100% boss-exclusive signature patterns (zero mob patterns!)
        if (region == 2 && role == 'M')
        {
            // Stage 3 Midboss (만년설의 파수꾼): 4-pattern rotation with FrostLeap gap-closer
            switch (cycle % 4)
            {
                case 0: return Kind.FrostRake;
                case 1: return Kind.FrostLeap;
                case 2: return Kind.FrostRing;
                default: return Kind.IciclePillar;
            }
        }
        if (region == 2 && role == 'B')
        {
            // Stage 3 Final Boss (혹한의 군주): IciclePillar, FrostRake, FrostRing, BlizzardMirage, AbsoluteZero
            if (phase3 && (cycle % 6 == 0 || cycle % 6 == 3)) return Kind.BlizzardMirage;
            if (phase3 && cycle % 6 == 5) return Kind.AbsoluteZero;
            switch (cycle % 6)
            {
                case 0: return Kind.IciclePillar;
                case 1: return Kind.FrostRake;
                case 2: return Kind.BlizzardMirage;
                case 3: return Kind.FrostRing;
                case 4: return Kind.FrostLeap;
                default: return Kind.AbsoluteZero;
            }
        }

        // Midbosses (Stage 1 & Stage 2): crisp 3-4 signature patterns
        if (role == 'M')
        {
            if (region == 0) // Stage 1 Midboss (Sporecap Warden): 3 melee/shockwave patterns
                return cycle % 3 == 0 ? Kind.Dash : cycle % 3 == 1 ? Kind.ShockwaveRing : Kind.Slash;
            // Stage 2 Midboss (Crimson Executioner): 4 flame/dash patterns
            return cycle % 4 == 0 ? Kind.FlankDash : cycle % 4 == 1 ? Kind.FlameZone : cycle % 4 == 2 ? Kind.MeteorRain : Kind.Cross;
        }

        // Stage 1 Boss (Moss Hero Grandin): rich 8-pattern sword & burst rotation
        if (region == 0)
        {
            switch (cycle % 8)
            {
                case 0: return Kind.Dash;
                case 1: return Kind.Slash;
                case 2: return Kind.Fan;
                case 3: return Kind.ShockwaveRing;
                case 4: return Kind.StaggerSlam;
                case 5: return Kind.SpiralNova;
                case 6: return Kind.Cross;
                default: return Kind.RandomScatter;
            }
        }

        // Stage 2 Boss (Ember Lord Valrak): RotatingCrossBeam from Phase 1, twice per cycle in Phase 3 + EmberTempest without overriding Cross
        if (phase3 && role == 'B' && region == 1 && (cycle % 9 == 3 || cycle % 9 == 7)) return Kind.RotatingCrossBeam;
        if (phase3 && role == 'B' && region == 1 && (cycle % 9 == 0 || cycle % 9 == 5)) return Kind.EmberTempest;
        switch (cycle % 9)
        {
            case 0: return Kind.ReturnDash;
            case 1: return Kind.FlameZone;
            case 2: return Kind.MeteorRain;
            case 3: return Kind.RotatingCrossBeam;
            case 4: return Kind.Leap;
            case 5: return Kind.DoubleRing;
            case 6: return Kind.Cross;
            case 7: return Kind.RandomScatter;
            default: return Kind.StaggerSlam;
        }
    }

    public static int Repeats(char role, int region, Kind pattern, bool enraged)
    {
        if (pattern == Kind.ReturnDash || pattern == Kind.FlankDash) return 2;
        if (pattern == Kind.IceSlideDash) return role == 'B' ? (enraged ? 3 : 2) : (role == 'M' || role == 'U' || role == 'V') ? 2 : 1;
        if (pattern == Kind.IcicleDrop) return role == 'B' ? (enraged ? 3 : 2) : role == 'E' ? 2 : 1;
        if (pattern == Kind.FrostWave) return role == 'B' ? (enraged ? 2 : 1) : 1;
        if (pattern == Kind.FrostRake) return enraged ? 2 : 1;
        if (pattern == Kind.IciclePillar) return 1;
        if (pattern == Kind.FrostRing) return 2;
        if (pattern == Kind.AbsoluteZero) return 2;
        if (pattern == Kind.BlizzardMirage) return 1;
        if (pattern == Kind.FrostLeap) return enraged ? 2 : 1;
        if (pattern == Kind.RandomScatter) return enraged ? 3 : 2;
        if (pattern == Kind.StaggerSlam) return (role == 'E' || role == 'H') ? 1 : (enraged ? 3 : 2);
        if (pattern == Kind.SpiralNova) return enraged ? 3 : 2;
        if (pattern == Kind.CrossBeam) return enraged ? 2 : 1;
        if (pattern == Kind.RotatingCrossBeam) return enraged ? 6 : 5;
        if (pattern == Kind.ShockwaveRing) return enraged ? 2 : 1;
        if (pattern == Kind.EmberTempest) return 3;
        if (pattern == Kind.DoubleRing) return 2;
        if (pattern == Kind.MeteorRain) return enraged ? 2 : 1;
        if (pattern == Kind.FlameZone) return role == 'B' && enraged ? 2 : 1;
        if (pattern == Kind.Leap) return role == 'B' && enraged ? 2 : 1;
        if (role == 'B') return pattern == Kind.Dash ? (region >= 1 ? 3 : 2) + (enraged ? 1 : 0) : region >= 1 ? 2 : (enraged ? 2 : 1);
        if (role == 'M') return region >= 1 || enraged ? 2 : 1;
        if (role == 'E' && pattern == Kind.Fan) return region >= 1 ? 2 : 1;
        return region >= 1 && (role == 'D' || role == 'F' || role == 'N') ? 2 : 1;
    }

    public static float Warning(char role, int region, Kind pattern)
    {
        bool boss = role == 'B' || role == 'M';
        float stageMult = region >= 3 ? 0.84f : region == 2 ? 0.88f : region == 1 ? 0.94f : 1.00f;
        float baseWarn;
        if (pattern == Kind.IceSlideDash) baseWarn = boss ? .58f : .68f;
        else if (pattern == Kind.IcicleDrop) baseWarn = boss ? .68f : .78f;
        else if (pattern == Kind.FrostWave) baseWarn = boss ? .66f : .76f;
        else if (pattern == Kind.FrostRake) baseWarn = .66f;
        else if (pattern == Kind.IciclePillar) baseWarn = .76f;
        else if (pattern == Kind.FrostRing) baseWarn = .68f;
        else if (pattern == Kind.AbsoluteZero) baseWarn = 1.06f;
        else if (pattern == Kind.BlizzardMirage) baseWarn = .66f;
        else if (pattern == Kind.FrostLeap) baseWarn = .68f;
        else if (pattern == Kind.Leap) baseWarn = boss ? .72f : .82f;
        else if (pattern == Kind.RandomScatter) baseWarn = boss ? .60f : .68f;
        else if (pattern == Kind.ShockwaveRing) baseWarn = .78f;
        else if (pattern == Kind.EmberTempest) baseWarn = .60f;
        else if (pattern == Kind.DoubleRing) baseWarn = .66f;
        else if (pattern == Kind.MeteorRain) baseWarn = .76f;
        else if (pattern == Kind.CrossBeam) baseWarn = .74f;
        else if (pattern == Kind.RotatingCrossBeam) baseWarn = .70f;
        else if (pattern == Kind.FlameZone) baseWarn = .72f;
        else if (pattern == Kind.StaggerSlam) baseWarn = boss ? .64f : .72f;
        else if (pattern == Kind.SpiralNova) baseWarn = .64f;
        else if (pattern == Kind.ReturnDash) baseWarn = boss ? .60f : .68f;
        else if (pattern == Kind.FlankDash) baseWarn = boss ? .58f : .64f;
        else if (boss) baseWarn = pattern == Kind.Dash ? .58f : .70f;
        else if (pattern == Kind.Dash) baseWarn = role == 'D' ? .74f : .64f;
        else baseWarn = pattern == Kind.Slash ? .55f : .78f;
        float scaled = baseWarn * stageMult;
        return scaled < 0.36f ? 0.36f : scaled;
    }
}
