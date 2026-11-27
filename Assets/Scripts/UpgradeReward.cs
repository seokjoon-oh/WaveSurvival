using UnityEngine;
public readonly struct UpgradeReward
{
    public readonly string Source;
    public readonly int Strength;
    public UpgradeReward(string source,int strength){Source=source;Strength=Mathf.Max(1,strength);}
}
