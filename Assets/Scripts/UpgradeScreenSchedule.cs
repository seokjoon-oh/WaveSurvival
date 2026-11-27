public static class UpgradeScreenSchedule
{
    // First screen teaches tomes; second teaches weapons. Then 50/50, at most two alike.
    public static bool IsCommon(int offered,bool previousCommon,int repeat,float roll)
    {
        if(offered==0)return true;
        if(offered==1)return false;
        if(repeat>=2)return !previousCommon;
        return roll<.5f;
    }
}
