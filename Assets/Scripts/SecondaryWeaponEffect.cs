using System.Collections.Generic;
using UnityEngine;

// Retired compatibility type. No attack or rendering is created.
public class SecondaryWeaponEffect : MonoBehaviour
{
    public static LineRenderer MakeLine(GameObject go, Color color, float width) => null;
    public static SecondaryWeaponEffect Orb(SecondaryWeaponController owner, EnemyChase target, int damage) => null;
    public static SecondaryWeaponEffect Lightning(SecondaryWeaponController owner, List<Vector3> targets) => null;
    private void Awake() { Destroy(this); }
}
