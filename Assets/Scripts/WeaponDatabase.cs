using System.Collections.Generic;
using UnityEngine;

public enum WeaponAttackType { Projectile, Melee, Rocket, PoisonArrow, ChainLightning, Reaper }

// Stable (class, choice) IDs preserve the original sixteen weapons and save/scene references.
public sealed class WeaponDefinition
{
    public readonly SurvivorClassKind Kind;
    public readonly int Choice, AtlasColumn;
    public readonly WeaponAttackType AttackType;
    public string Id => Kind.ToString()+"_"+Choice;
    public WeaponBuild Build => WeaponBuild.Get(Kind,Choice);
    public string Name => Build!=null?Build.name:SurvivorClassDefinition.WeaponName(Kind);
    public string Description => Build!=null?Build.description:"직업 기본 무기 · 기존 강화와 함께 사용";
    public Color Tint => Color.white;
    public float SpriteAngle => Choice>=4?0f:CombatFeedbackPolicy.HeldSpriteAngle(Kind,AtlasColumn);
    public Vector2 Grip => Choice>=4?NewGrip:Kind==SurvivorClassKind.Archer && AtlasColumn==1?new Vector2(.36f,.46f):
        Kind==SurvivorClassKind.Archer && AtlasColumn==2?new Vector2(.42f,.46f):new Vector2(.39f,.49f);
    public Vector2 NewGrip => Kind==SurvivorClassKind.Gunner?new Vector2(.45f,.39f):Kind==SurvivorClassKind.Archer?new Vector2(.484f,.50f):Kind==SurvivorClassKind.Mage?new Vector2(.484f,.53f):new Vector2(.406f,.55f);
    public bool AlignGrip => Choice>=4 || Kind==SurvivorClassKind.Archer && AtlasColumn!=3;
    internal WeaponDefinition(SurvivorClassKind kind,int choice,WeaponAttackType type,int atlas)
    {Kind=kind;Choice=choice;AttackType=type;AtlasColumn=atlas;}
    public Sprite Sprite => Choice==5?ExpeditionArt.Cell("WeaponExpansionAtlas2",2,2,(int)Kind%2,(int)Kind/2,1f):Choice>=4?ExpeditionArt.Cell("WeaponExpansionAtlas",2,2,(int)Kind%2,(int)Kind/2,1f):ExpeditionArt.Cell("WeaponAtlas",4,4,AtlasColumn,(int)Kind,1f);
}

public static class WeaponDatabase
{
    private static readonly List<WeaponDefinition> entries=Create();
    public static IReadOnlyList<WeaponDefinition> All => entries;
    private static List<WeaponDefinition> Create()
    {
        var result=new List<WeaponDefinition>();
        for(int kind=0;kind<4;kind++)for(int choice=0;choice<4;choice++)
            result.Add(new WeaponDefinition((SurvivorClassKind)kind,choice,
                kind==3?WeaponAttackType.Melee:WeaponAttackType.Projectile,choice));
        result.Add(new WeaponDefinition(SurvivorClassKind.Gunner,4,WeaponAttackType.Rocket,2));
        result.Add(new WeaponDefinition(SurvivorClassKind.Archer,4,WeaponAttackType.PoisonArrow,0));
        result.Add(new WeaponDefinition(SurvivorClassKind.Mage,4,WeaponAttackType.ChainLightning,2));
        result.Add(new WeaponDefinition(SurvivorClassKind.Knight,4,WeaponAttackType.Reaper,2));
        result.Add(new WeaponDefinition(SurvivorClassKind.Gunner,5,WeaponAttackType.Projectile,0));
        result.Add(new WeaponDefinition(SurvivorClassKind.Archer,5,WeaponAttackType.Projectile,1));
        result.Add(new WeaponDefinition(SurvivorClassKind.Mage,5,WeaponAttackType.Projectile,2));
        result.Add(new WeaponDefinition(SurvivorClassKind.Knight,5,WeaponAttackType.Melee,3));
        return result;
    }
    public static WeaponDefinition Get(SurvivorClassKind kind,int choice)
    {foreach(var item in entries)if(item.Kind==kind && item.Choice==choice)return item;return null;}
}
