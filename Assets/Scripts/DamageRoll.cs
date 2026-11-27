using UnityEngine;
public readonly struct DamageRoll
{
    public readonly int Amount,CriticalTier;
    public DamageRoll(int amount,int tier){Amount=amount;CriticalTier=tier;}
    public static DamageRoll Resolve(int damage,float chance,float multiplier,float roll)
    {
        chance=Mathf.Max(0,chance);
        int tiers=Mathf.FloorToInt(chance)+(roll<chance-Mathf.Floor(chance)?1:0);
        return new DamageRoll(EquippedWeapon.ResolveDamage(damage,chance,multiplier,roll),tiers);
    }
}
