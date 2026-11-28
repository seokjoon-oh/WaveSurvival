// Pure encounter policy. Dash variants have distinct, locked trajectories.
public static class EncounterPatterns
{
    public enum Kind { Slash, Dash, Fan, Slam, Nova, Cross, ReturnDash, FlankDash, Leap, FlameZone, SpiralNova, StaggerSlam, ShockwaveRing, CrossBeam, RandomScatter, MeteorRain, DoubleRing }
    public static bool IsDash(Kind kind) => kind == Kind.Dash || kind == Kind.ReturnDash || kind == Kind.FlankDash;

    public static Kind Choose(char role, int region, int cycle)
    {
        if (role == 'U') return Kind.ReturnDash;
        if (role == 'V') return Kind.FlankDash;
        if (role == 'J') return Kind.Leap;
        if (role == 'F' || role == 'D') return Kind.Dash;
        // Ranged Elites alternate Fan, delayed Slam, and randomized artillery StaggerSlam.
        if (role == 'E') return cycle % 3 == 2 ? Kind.StaggerSlam : Kind.Fan;
        if (role == 'N') return Kind.Slash;
        // Heavies alternate Slam and Cross shockwaves in both regions.
        if (role == 'H') return cycle % 2 == 1 ? Kind.Cross : Kind.Slam;
        if (role == 'M')
        {
            if (region == 0)
                return cycle % 4 == 0 ? Kind.Dash : cycle % 4 == 1 ? Kind.RandomScatter : cycle % 4 == 2 ? Kind.ShockwaveRing : Kind.Cross;
            return cycle % 4 == 0 ? Kind.FlankDash : cycle % 4 == 1 ? Kind.MeteorRain : cycle % 4 == 2 ? Kind.FlameZone : Kind.CrossBeam;
        }
        if (region == 0)
            return cycle % 8 == 0 ? Kind.Dash : cycle % 8 == 1 ? Kind.Fan : cycle % 8 == 2 ? Kind.RandomScatter :
                cycle % 8 == 3 ? Kind.SpiralNova : cycle % 8 == 4 ? Kind.ShockwaveRing : cycle % 8 == 5 ? Kind.CrossBeam :
                cycle % 8 == 6 ? Kind.StaggerSlam : Kind.Slash;
        return cycle % 8 == 0 ? Kind.ReturnDash : cycle % 8 == 1 ? Kind.Cross : cycle % 8 == 2 ? Kind.MeteorRain :
            cycle % 8 == 3 ? Kind.FlameZone : cycle % 8 == 4 ? Kind.CrossBeam : cycle % 8 == 5 ? Kind.RandomScatter :
            cycle % 8 == 6 ? Kind.DoubleRing : Kind.Leap;
    }

    public static int Repeats(char role, int region, Kind pattern, bool enraged)
    {
        if (pattern == Kind.ReturnDash || pattern == Kind.FlankDash) return 2;
        if (pattern == Kind.RandomScatter) return enraged ? 3 : 2;
        if (pattern == Kind.StaggerSlam) return role == 'E' ? 1 : (enraged ? 3 : 2);
        if (pattern == Kind.SpiralNova) return enraged ? 3 : 2;
        if (pattern == Kind.CrossBeam) return enraged ? 2 : 1;
        if (pattern == Kind.ShockwaveRing) return enraged ? 2 : 1;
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
        if (pattern == Kind.DoubleRing) return .72f;
        if (pattern == Kind.MeteorRain) return .88f;
        if (pattern == Kind.CrossBeam) return .85f;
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
