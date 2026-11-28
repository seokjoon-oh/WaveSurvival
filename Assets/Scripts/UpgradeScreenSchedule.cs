using UnityEngine;

public static class UpgradeScreenSchedule
{
    // Raw weights; the no-three-consecutive rule renormalizes the other eligible categories.
    public static Vector3 Weights(int weaponCount,bool acquisitionAllowed)
    {
        if(!acquisitionAllowed || weaponCount>=PlayerAutoAttack.MaxWeapons)return new Vector3(.5f,.5f,0);
        if(weaponCount<=1)return new Vector3(.25f,.30f,.45f);
        return weaponCount==2?new Vector3(.35f,.35f,.30f):new Vector3(.40f,.40f,.20f);
    }
    public static UpgradeCategory Next(int weaponCount,bool acquisitionAllowed,UpgradeCategory previous,int repeat,float roll)
    {
        Vector3 weights=Weights(weaponCount,acquisitionAllowed);
        if(repeat>=2)weights[(int)previous]=0;
        float point=Mathf.Clamp(roll,0f,.999999f)*(weights.x+weights.y+weights.z);
        if(point<weights.x)return UpgradeCategory.Common;
        if(point<weights.x+weights.y)return UpgradeCategory.WeaponUpgrade;
        return UpgradeCategory.WeaponAcquisition;
    }
    // Kept for old editor diagnostics; runtime uses the three-category scheduler above.
    public static bool IsCommon(int offered,bool previousCommon,int repeat,float roll)
    {
        if(offered==0)return true;
        if(offered==1)return false;
        if(repeat>=2)return !previousCommon;
        return roll<.5f;
    }
}
