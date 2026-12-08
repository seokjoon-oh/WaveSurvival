using System;
using UnityEngine;

public enum SurvivorClassKind { Gunner = 0, Archer = 1, Mage = 2, Knight = 3, Monk = 4 }

[Serializable]
public class SurvivorClassDefinition
{
    [Min(1)] public int maxHealth = 5;
    [Min(0.1f)] public float moveSpeed = 5f;
    [Min(1)] public int damage = 1;
    [Min(0.1f)] public float attackInterval = 0.3f;
    [Min(0.5f)] public float attackRange = 7f;
    [Min(0.1f)] public float projectileSpeed = 9f;

    public void Validate()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        moveSpeed = Mathf.Max(0.1f, moveSpeed);
        damage = Mathf.Max(1, damage);
        attackInterval = Mathf.Max(0.1f, attackInterval);
        attackRange = Mathf.Max(0.5f, attackRange);
        projectileSpeed = Mathf.Max(0.1f, projectileSpeed);
    }

    public static SurvivorClassDefinition GunnerDefaults() => new SurvivorClassDefinition
    {
        maxHealth = 4, moveSpeed = 5f, damage = 1,
        attackInterval = 0.25f, attackRange = 7.8f, projectileSpeed = 12.5f
    };
    public static SurvivorClassDefinition ArcherDefaults() => new SurvivorClassDefinition
    {
        maxHealth = 3, moveSpeed = 6.25f, damage = 3,
        attackInterval = 0.55f, attackRange = 8.5f, projectileSpeed = 14f
    };
    public static SurvivorClassDefinition MageDefaults() => new SurvivorClassDefinition
    {
        maxHealth = 3, moveSpeed = 5.15f, damage = 3,
        attackInterval = 0.85f, attackRange = 7f, projectileSpeed = 9.5f
    };

    public static SurvivorClassDefinition KnightDefaults() => new SurvivorClassDefinition
    {
        maxHealth = 7, moveSpeed = 4f, damage = 3,
        attackInterval = 0.8f, attackRange = 1.8f, projectileSpeed = 9f
    };

    public static SurvivorClassDefinition MonkDefaults() => new SurvivorClassDefinition
    {
        maxHealth = 5, moveSpeed = 5.8f, damage = 1,
        attackInterval = 0.31f, attackRange = 2.45f, projectileSpeed = 12f
    };

    public static string ClassName(SurvivorClassKind kind)
    {
        return kind == SurvivorClassKind.Monk ? "무투가" : kind == SurvivorClassKind.Knight ? "검사" : kind == SurvivorClassKind.Archer ? "궁수" : kind == SurvivorClassKind.Mage ? "마법사" : "총사";
    }
    public static string WeaponName(SurvivorClassKind kind)
    {
        return kind == SurvivorClassKind.Monk ? "파열권" : kind == SurvivorClassKind.Knight ? "검" : kind == SurvivorClassKind.Archer ? "활" : kind == SurvivorClassKind.Mage ? "지팡이" : "권총";
    }
}
