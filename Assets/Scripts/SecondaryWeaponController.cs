using UnityEngine;

// Retired Phase 4 component. Kept only so existing scene references remain valid.
public enum SecondaryWeaponKind { None, OrbitBlade, ArcaneOrb, LightningCharm }
[DisallowMultipleComponent]
public class SecondaryWeaponController : MonoBehaviour
{
    public const int MaxLevel = 5;
    public SecondaryWeaponKind Kind => SecondaryWeaponKind.None;
    public int Level => 0;
    public bool HasWeapon => false;
    public string Status => "";
    public bool CombatActive => false;
    public bool CanAttack => false;
    public static string NameFor(SecondaryWeaponKind kind) => "";
    public static string StatsFor(SecondaryWeaponKind kind, int level) => "";
    public static int DamageAt(SecondaryWeaponKind kind, int level) => 0;
    public static float IntervalAt(SecondaryWeaponKind kind, int level) => 0f;
    public static int CountAt(SecondaryWeaponKind kind, int level) => 0;
    public bool CanUpgrade(SecondaryWeaponKind kind) => false;
    public bool AcquireOrUpgrade(SecondaryWeaponKind kind) => false;
    public void ResetForRun() { enabled = false; }
    private void Awake() { enabled = false; }
}
