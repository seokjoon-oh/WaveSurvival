// Stable display preference; unlike weapons cannot be ranked by real combat DPS alone.
public static class RepresentativeWeapon
{
    public static bool Better(EquippedWeapon candidate, EquippedWeapon current)
    {
        if(candidate==null)return false;
        if(current==null)return true;
        if(candidate.Rank!=current.Rank)return candidate.Rank>current.Rank;
        if(candidate.Evolved!=current.Evolved)return candidate.Evolved;
        return (double)candidate.Damage/candidate.Interval > (double)current.Damage/current.Interval;
    }
}
