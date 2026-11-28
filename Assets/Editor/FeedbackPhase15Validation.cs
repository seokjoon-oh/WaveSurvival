#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class FeedbackPhase15Validation
{
    private static void Require(bool condition, string reason)
    { if (!condition) throw new InvalidOperationException(reason); }

    [MenuItem("Tools/WaveSurvival/Validate Phase 15 Improvements")]
    public static void Validate()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Stop Play mode before this data check."); return; }
        GameObject owner = null, projectile = null, enemyObj = null;
        try
        {
            // 1. Midboss + Final boss separation
            Require(CombatFeedbackPolicy.SeparateCampaignBosses("MNNFD") == "NNFDM", "Midboss must be separated to solo phase");
            Require(CombatFeedbackPolicy.SeparateCampaignBosses("BNNFD") == "NNFDB", "Final boss must be separated to solo phase");
            Require(CombatFeedbackPolicy.SeparateFinalBoss("MNNFD") == "MNNFD", "Phase 13 compatibility method altered");

            // 2. WeaponUpgradeRule checks across all 20 weapons
            var chain = new EquippedWeapon(SurvivorClassKind.Mage, 3, 1f, 7, 8); chain.Specialize(4);
            Require(WeaponUpgradeRule.Allows(chain, WeaponUpgradeRule.StatKind.Spread), "Chain Lightning must allow Spread");
            Require(!WeaponUpgradeRule.Allows(chain, WeaponUpgradeRule.StatKind.Caliber), "Chain Lightning must not duplicate Caliber");
            Require(!WeaponUpgradeRule.Allows(chain, WeaponUpgradeRule.StatKind.ProjectileSpeed), "Chain Lightning must not allow ProjectileSpeed");

            var sniper = new EquippedWeapon(SurvivorClassKind.Gunner, 1, .42f, 7, 9); sniper.Specialize(2);
            Require(!WeaponUpgradeRule.Allows(sniper, WeaponUpgradeRule.StatKind.Spread), "Sniper must not allow Spread");
            Require(WeaponUpgradeRule.IndividualAttackSteps(sniper) == 4, "Sniper heavy scaling");

            var katana = new EquippedWeapon(SurvivorClassKind.Knight, 3, .8f, 1.8f, 9); katana.Specialize(1);
            var rapier = new EquippedWeapon(SurvivorClassKind.Knight, 3, .8f, 1.8f, 9); rapier.Specialize(3);
            var scythe = new EquippedWeapon(SurvivorClassKind.Knight, 3, .8f, 1.8f, 9); scythe.Specialize(4);
            Require(!WeaponUpgradeRule.Allows(katana, WeaponUpgradeRule.StatKind.Thrust), "Katana must not allow Thrust");
            Require(WeaponUpgradeRule.Allows(rapier, WeaponUpgradeRule.StatKind.Thrust), "Rapier must allow Thrust");
            Require(!WeaponUpgradeRule.Allows(scythe, WeaponUpgradeRule.StatKind.Caliber), "Reaper must not allow unused Caliber");
            Require(!WeaponUpgradeRule.Allows(scythe, WeaponUpgradeRule.StatKind.Thrust), "Reaper must not allow Thrust");

            // 3. VolleyHitTracker diminishing returns
            enemyObj = new GameObject("Phase15 Enemy"); enemyObj.SetActive(false);
            var enemy = enemyObj.AddComponent<EnemyChase>();
            var shotgunTracker = VolleyHitTracker.Rent(true, 4);
            Require(Mathf.Approximately(shotgunTracker.NextDamageMultiplier(enemy), 1f), "Shotgun hit 1");
            Require(Mathf.Approximately(shotgunTracker.NextDamageMultiplier(enemy), 0.85f), "Shotgun hit 2");
            Require(Mathf.Approximately(shotgunTracker.NextDamageMultiplier(enemy), 0.70f), "Shotgun hit 3");
            Require(Mathf.Approximately(shotgunTracker.NextDamageMultiplier(enemy), 0.55f), "Shotgun hit 4");
            for (int i = 0; i < 4; i++) shotgunTracker.ReleaseUser();

            var normalTracker = VolleyHitTracker.Rent(false, 2);
            Require(Mathf.Approximately(normalTracker.NextDamageMultiplier(enemy), 1f), "Normal hit 1");
            Require(Mathf.Approximately(normalTracker.NextDamageMultiplier(enemy), 0.50f), "Normal hit 2");
            normalTracker.ReleaseUser(); normalTracker.ReleaseUser();

            // 4. CrowdMass priority ordering
            enemy.ConfigureEncounter('N', 0); float mNormal = enemy.CrowdMass;
            enemy.ConfigureEncounter('D', 0); float mDash = enemy.CrowdMass;
            enemy.ConfigureEncounter('H', 0); float mHeavy = enemy.CrowdMass;
            enemy.ConfigureEncounter('B', 0); float mBoss = enemy.CrowdMass;
            Require(mBoss > mHeavy && mHeavy > mDash && mDash > mNormal, "CrowdMass priority ordering invalid");

            // 5. Weapon Replacement Option A (once per run, 50% inheritance, starter & evolved locked)
            owner = new GameObject("Phase15 Player"); owner.SetActive(false);
            projectile = new GameObject("Phase15 Bullet"); projectile.SetActive(false);
            var attack = owner.AddComponent<PlayerAutoAttack>();
            var serialized = new SerializedObject(attack);
            serialized.FindProperty("bulletPrefab").objectReferenceValue = projectile.AddComponent<Bullet>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            attack.ConfigureClass(SurvivorClassKind.Gunner, SurvivorClassDefinition.GunnerDefaults());
            Require(!attack.CanOfferReplacement, "Cannot replace before 4 slots");
            Require(attack.AcquireWeapon(SurvivorClassKind.Gunner, 1), "Slot 2");
            Require(attack.AcquireWeapon(SurvivorClassKind.Archer, 1), "Slot 3");
            Require(attack.AcquireWeapon(SurvivorClassKind.Mage, 1), "Slot 4");
            Require(attack.CanOfferReplacement, "Replacement must open at 4 slots");
            Require(!attack.CanReplaceSlot(0), "Starter slot 0 must not be replaceable");
            var slot1 = attack.WeaponAt(1);
            slot1.AddDamage(4); slot1.UpgradeRank(); slot1.UpgradeRank(); slot1.UpgradeRank(); slot1.UpgradeRank(); // Rank 5
            Require(attack.ReplaceWeapon(1, SurvivorClassKind.Gunner, 4), "Replace slot 1 with Rocket");
            Require(attack.WeaponAt(1).AttackType == WeaponAttackType.Rocket, "Replaced weapon type");
            Require(attack.WeaponAt(1).Rank == 3, "Expected 50% rank inheritance (1 + (5-1)/2 = 3)");
            Require(attack.ReplacementsRemaining == 0 && !attack.CanOfferReplacement, "Once-per-run replacement limit");

            // 6. Boss distinct signature patterns
            Require(EncounterPatterns.Choose('M', 1, 2) == EncounterPatterns.Kind.FlameZone, "Region 1 midboss flame zone");
            Require(EncounterPatterns.Choose('B', 0, 3) == EncounterPatterns.Kind.SpiralNova, "Region 0 boss spiral nova");
            Require(EncounterPatterns.Choose('B', 1, 3) == EncounterPatterns.Kind.FlameZone, "Region 1 boss flame zone");
            Require(EncounterPatterns.Choose('B', 0, 4) == EncounterPatterns.Kind.ShockwaveRing, "Region 0 boss shockwave ring");
            Require(EncounterPatterns.Choose('B', 1, 4) == EncounterPatterns.Kind.CrossBeam, "Region 1 boss cross beam");
            Require(!WeaponUpgradeRule.Allows(sniper, WeaponUpgradeRule.StatKind.ProjectileSpeed), "Filler ProjectileSpeed must be excluded");

            Debug.Log("Phase 15 DATA CHECK PASSED. Unity compile, Play mode, WebGL frame-time, and mobile touch checks remain required.");
        }
        catch (Exception e) { Debug.LogException(e); }
        finally
        {
            if (owner != null) UnityEngine.Object.DestroyImmediate(owner);
            if (projectile != null) UnityEngine.Object.DestroyImmediate(projectile);
            if (enemyObj != null) UnityEngine.Object.DestroyImmediate(enemyObj);
        }
    }
}
#endif
