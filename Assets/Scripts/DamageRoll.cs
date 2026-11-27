using UnityEngine;
public readonly struct DamageRoll
{
    public readonly int Amount,CriticalTier;
    // Retain the old signature for existing callers; critical damage is retired.
    public DamageRoll(int amount,int tier){Amount=amount;CriticalTier=0;}
    public static DamageRoll Resolve(int damage,float chance,float multiplier,float roll)
    {
        return new DamageRoll(Mathf.Max(1,damage),0);
    }
}
