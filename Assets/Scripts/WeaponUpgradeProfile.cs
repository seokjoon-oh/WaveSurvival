// One character-common profile plus one independent profile per equipped weapon.
public sealed class WeaponUpgradeProfile
{
    public int Rank = 1;
    public int Damage, Speed, Caliber, Spread, Size, Thrust;
    public float SpeedPower, ProjectileSpeedBonus;
    public int CriticalChance, CriticalDamage;
}
