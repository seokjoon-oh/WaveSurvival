// Pure encounter policy. Dash variants have distinct, locked trajectories.
public static class EncounterPatterns
{
    public enum Kind { Slash, Dash, Fan, Slam, Nova, Cross, ReturnDash, FlankDash, Leap, FlameZone, SpiralNova, StaggerSlam, ShockwaveRing, CrossBeam, RandomScatter, MeteorRain, DoubleRing, EmberTempest, RotatingCrossBeam }
    public static bool IsDash(Kind kind) => kind == Kind.Dash || kind == Kind.ReturnDash || kind == Kind.FlankDash;

    public static Kind Choose(char role, int region, int cycle) => Choose(role, region, cycle, false, false);

    public static Kind Choose(char role, int region, int cycle, bool phase3, bool endless = false)
    {
        if (endless)
        {
            if (role == 'U') return cycle % 2 == 1 ? Kind.Cross : Kind.ReturnDash;
            if (role == 'V') return cycle % 2 == 1 ? Kind.Fan : Kind.FlankDash;
            if (role == 'J') return cycle % 2 == 1 ? Kind.ShockwaveRing : Kind.Leap;
            if (role == 'F' || role == 'D') return cycle % 3 == 2 ? Kind.Cross : Kind.Dash;
            if (role == 'E')
            {
                switch (cycle % 5)
                {
                    case 0: return Kind.Fan;
                    case 1: return Kind.SpiralNova;
                    case 2: return Kind.StaggerSlam;
                    case 3: return Kind.DoubleRing;
                    default: return Kind.RandomScatter;
                }
            }
            if (role == 'N') return cycle % 3 == 2 ? Kind.Dash : Kind.Slash;
            if (role == 'H')
            {
                switch (cycle % 4)
                {
                    case 0: return Kind.Cross;
                    case 1: return Kind.ShockwaveRing;
                    case 2: return Kind.Slam;
                    default: return Kind.MeteorRain;
                }
            }
        }

        if (role == 'U') return Kind.ReturnDash;
        if (role == 'V') return Kind.FlankDash;
        if (role == 'J') return Kind.Leap;
        if (role == 'F' || role == 'D') return (region >= 1 && cycle % 3 == 2) ? Kind.ReturnDash : Kind.Dash;
        // Ranged Elites: Stage 1 (3 patterns) -> Stage 2 (4 patterns)
        if (role == 'E')
        {
            if (region >= 1)
                return cycle % 4 == 0 ? Kind.Fan : cycle % 4 == 1 ? Kind.SpiralNova : cycle % 4 == 2 ? Kind.StaggerSlam : Kind.DoubleRing;
            return cycle % 3 == 0 ? Kind.Fan : cycle % 3 == 1 ? Kind.DoubleRing : Kind.StaggerSlam;
        }
        if (role == 'N') return Kind.Slash;
        // Heavies: Stage 1 (3 patterns) -> Stage 2 (4 patterns)
        if (role == 'H')
        {
            if (region >= 1)
                return cycle % 4 == 0 ? Kind.Slam : cycle % 4 == 1 ? Kind.Cross : cycle % 4 == 2 ? Kind.ShockwaveRing : Kind.MeteorRain;
            return cycle % 3 == 0 ? Kind.Slam : cycle % 3 == 1 ? Kind.Cross : Kind.ShockwaveRing;
        }

        // Void Bosses (region >= 2): Azar (12-pattern Void Master) vs Void Arbiter (6-pattern midboss)
        if (region >= 2 && (role == 'B' || role == 'M'))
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

        // Midbosses: crisp 3-4 signature patterns (clearly simpler than main region lords)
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
        if (pattern == Kind.RandomScatter) return enraged ? 3 : 2;
        if (pattern == Kind.StaggerSlam) return role == 'E' ? 1 : (enraged ? 3 : 2);
        if (pattern == Kind.SpiralNova) return enraged ? 3 : 2;
        if (pattern == Kind.CrossBeam) return enraged ? 2 : 1;
        if (pattern == Kind.RotatingCrossBeam) return enraged ? 6 : 5;
        if (pattern == Kind.ShockwaveRing) return enraged ? 2 : 1;
        if (pattern == Kind.EmberTempest) return 3;
        if (pattern == Kind.DoubleRing) return 2;
        if (pattern == Kind.MeteorRain) return enraged ? 2 : 1;
        if (pattern == Kind.FlameZone) return role == 'B' && enraged ? 2 : 1;
        if (pattern == Kind.Leap) return role == 'B' && enraged ? 2 : 1;
        if (role == 'B') return pattern == Kind.Dash ? (region == 1 ? 3 : 2) + (enraged ? 1 : 0) : region == 1 ? 2 : (enraged ? 2 : 1);
        if (role == 'M') return region == 1 || enraged ? 2 : 1;
        if (role == 'E' && pattern == Kind.Fan) return region == 1 ? 2 : 1;
        return region == 1 && (role == 'D' || role == 'F' || role == 'N') ? 2 : 1;
    }

    public static float Warning(char role, int region, Kind pattern)
    {
        if (pattern == Kind.Leap) return .88f;
        if (pattern == Kind.RandomScatter) return .68f;
        if (pattern == Kind.ShockwaveRing) return .90f;
        if (pattern == Kind.EmberTempest) return .62f;
        if (pattern == Kind.DoubleRing) return .72f;
        if (pattern == Kind.MeteorRain) return .88f;
        if (pattern == Kind.CrossBeam) return .85f;
        if (pattern == Kind.RotatingCrossBeam) return .82f;
        if (pattern == Kind.FlameZone) return .82f;
        if (pattern == Kind.StaggerSlam) return .70f;
        if (pattern == Kind.SpiralNova) return .72f;
        if (pattern == Kind.ReturnDash) return .68f;
        if (pattern == Kind.FlankDash) return .64f;
        if (role == 'B' || role == 'M') return pattern == Kind.Dash ? .66f : .80f;
        if (pattern == Kind.Dash) return role == 'D' ? .74f : (region == 1 ? .60f : .66f);
        return pattern == Kind.Slash ? .55f : .78f;
    }
}
