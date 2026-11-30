#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

public static class ExpeditionValidation
{
    private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    // Edit-mode fixtures are inactive: do not depend on Awake/OnEnable to bind the singleton.
    // Keep this test-only access in Editor; the runtime component needs no changes.
    private static void BindGambleForValidation(RiftGamble value)
    {
        var property=typeof(RiftGamble).GetProperty(nameof(RiftGamble.Active),
            System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static);
        var setter=property==null?null:property.GetSetMethod(true);
        Require(setter!=null,"RiftGamble.Active setter missing");
        setter.Invoke(null,new object[]{value});
    }
    [MenuItem("Tools/WaveSurvival/Validate Phase 12 Data")]
    public static void Validate()
    {
        if(EditorApplication.isPlaying){Debug.LogWarning("Stop Play mode before this data check.");return;}
        GameObject owner=null,projectile=null;
        var previousGamble=RiftGamble.Active;
        try
        {
            BindGambleForValidation(null);
            foreach(string atlas in new[]{"TerrainAtlas","EnemyAtlas","PlayerAtlas","WeaponAtlas","PropsAtlas","PlayerUnarmedAtlas","PatternEnemyAtlas","EmberHuntersAtlas"})
                Require(Resources.Load<Texture2D>("Expedition/"+atlas)!=null,"Missing art "+atlas);
            var common=new WeaponUpgradeProfile();
            var sword=new EquippedWeapon(SurvivorClassKind.Knight,3,.8f,1.8f,9f,common);
            var bow=new EquippedWeapon(SurvivorClassKind.Archer,2,.65f,8.5f,14f,common);
            common.Spread++;common.Damage++;
            Require(sword.Spread==1 && bow.Spread==1,"Common bonus failed");
            int bowBefore=bow.Damage;
            sword.AddDamage(2);sword.AddSpread();sword.UpgradeRank();
            Require(bow.Damage==bowBefore && bow.Rank==1 && bow.Spread==1,"Individual upgrade leaked");
            Require(sword.Damage==600 && sword.Spread==2 && sword.Rank==2,"Individual stats not applied");
            var late=new EquippedWeapon(SurvivorClassKind.Mage,3,1f,7f,8f,common);
            Require(late.DamageLevel==1 && late.Spread==1 && late.Rank==1,"Late acquisition inherited individual upgrades");
            sword.Timer=.4f;bow.Timer=.8f;common.Spread++;
            Require(Mathf.Approximately(sword.Timer,.4f) && Mathf.Approximately(bow.Timer,.8f),"Timers shared");
            float old=sword.Interval;
            for(int i=0;i<100;i++){sword.AddSize();sword.AddSpread();sword.ImproveSpeed(.25f);sword.UpgradeRank();}
            Require(sword.Rank==102 && sword.Spread==103 && sword.SizeLevel==100 && bow.Rank==1,"Upgrade cap/leak");
            Require(sword.Interval>0 && sword.Interval<old,"Invalid cooldown");
            Require(sword.Interval<.04f,"Old 40 ms floor still active");
            float bowSpeed=bow.Speed;common.ProjectileSpeedBonus+=.15f;
            Require(Mathf.Approximately(bow.Speed,bowSpeed*1.15f),"Common projectile speed");
            var laterBow=new EquippedWeapon(SurvivorClassKind.Archer,2,.65f,8.5f,14f,common);
            Require(Mathf.Approximately(laterBow.Speed,bow.Speed),"Late projectile speed inheritance");
            bow.AddProjectileSpeed(.25f);
            Require(Mathf.Approximately(bow.Speed,14f*1.4f) && Mathf.Approximately(laterBow.Speed,14f*1.15f),"Local projectile speed leaked");
            Require(RepresentativeWeapon.Better(sword,bow),"Upgraded weapon must be representative");
            var tie=new EquippedWeapon(SurvivorClassKind.Archer,2,.65f,8.5f,14f,common);
            Require(!RepresentativeWeapon.Better(tie,laterBow),"Display tie must remain stable");
            tie.Evolve("Test evolution");Require(RepresentativeWeapon.Better(tie,laterBow),"Equal-rank evolution preference");
            Require(!RepresentativeWeapon.Better(tie,sword),"Rank precedes evolution");
            Require(WaveSpawner.CampaignWaveCount==8 && WaveSpawner.CampaignMidbossWave==4,"Campaign wave positions");
            Require(WaveSpawner.CampaignBossHealth('B',0,180)==720 && WaveSpawner.CampaignBossHealth('B',1,180)==2160,"Boss HP x4");
            Require(WaveSpawner.CampaignBossHealth('M',0,180)==400 && WaveSpawner.CampaignBossHealth('M',1,180)==1040,"Miniboss HP x4");
            Require(EquippedWeapon.ResolveDamage(10,0,1.5f,0)==10,"Zero crit");
            Require(EquippedWeapon.ResolveDamage(10,1,1.5f,.99f)==10,"Legacy guaranteed crit ignored");
            Require(EquippedWeapon.ResolveDamage(10,1.5f,1.5f,.1f)==10,"Legacy overcrit ignored");
            Require(EquippedWeapon.ResolveDamage(10,1.5f,1.5f,.9f)==10,"Legacy critical roll ignored");
            foreach(SurvivorClassKind kind in Enum.GetValues(typeof(SurvivorClassKind)))
                for(int build=0;build<=3;build++)
                {
                    var testProfile=new WeaponUpgradeProfile();
                    testProfile.CriticalChance=100;testProfile.CriticalDamage=100;
                    var testWeapon=new EquippedWeapon(kind,10,.6f,7f,9f,testProfile);
                    testWeapon.Specialize(build);testWeapon.AddCriticalChance();testWeapon.AddCriticalDamage();
                    for(int hit=0;hit<20;hit++)
                    {
                        var result=testWeapon.RollHit();
                        Require(result.CriticalTier==0 && result.Amount==testWeapon.Damage,"No critical hits for any class/build");
                    }
                }
            Require(new DamageRoll(10,99).CriticalTier==0,"Legacy direct construction cannot emit critical metadata");
            Require(UpgradeScreenSchedule.IsCommon(0,false,0,.9f),"First screen");
            Require(!UpgradeScreenSchedule.IsCommon(1,true,1,.1f),"Second screen");
            Require(!UpgradeScreenSchedule.IsCommon(4,true,2,.1f),"Common streak guard");
            Require(UpgradeScreenSchedule.IsCommon(4,false,2,.9f),"Weapon streak guard");
            Require(FieldRecovery.Eligible(.009f,20,1),"Valid recovery roll");
            Require(!FieldRecovery.Eligible(.01f,20,1),"Probability boundary");
            Require(!FieldRecovery.Eligible(0,19.9f,1),"Recovery cooldown");
            Require(!FieldRecovery.Eligible(0,20,2),"Recovery field cap");
            var none=DamageRoll.Resolve(1,0,1.5f,.5f);
            var crit=DamageRoll.Resolve(1,1,1f,.5f);
            var over=DamageRoll.Resolve(10,1.5f,1.5f,.1f);
            Require(none.CriticalTier==0 && none.Amount==1,"Normal hit metadata");
            Require(crit.CriticalTier==0 && crit.Amount==1,"Legacy critical metadata disabled");
            Require(over.CriticalTier==0 && over.Amount==10,"Overcrit metadata");
            var critProfile=new WeaponUpgradeProfile();
            var critWeapon=new EquippedWeapon(SurvivorClassKind.Gunner,1,.42f,7,9,critProfile);
            critProfile.CriticalChance++;critWeapon.AddCriticalChance();
            Require(Mathf.Approximately(critWeapon.CriticalChance,0f),"Legacy upgrades cannot enable crit");
            for(int i=0;i<9;i++)critProfile.CriticalChance++;
            Require(critWeapon.CriticalChance==0,"Legacy stacked crit ignored");
            Require(EncounterPatterns.Choose('B',0,1)==EncounterPatterns.Kind.Fan && EncounterPatterns.Choose('B',1,1)==EncounterPatterns.Kind.Cross,"Regional boss distinction");
            Require(EncounterPatterns.Repeats('B',1,EncounterPatterns.Kind.Dash,true)==4,"Enraged second-region dash chain");
            Require(EncounterPatterns.Repeats('D',1,EncounterPatterns.Kind.Dash,false)==2,"Second-region lancer double dash");
            Require(EncounterPatterns.Warning('F',1,EncounterPatterns.Kind.Dash)>=.6f,"Readable warning duration");
            Require(CombatTrialDirector.EventWave(2) && CombatTrialDirector.EventWave(6) && !CombatTrialDirector.EventWave(4) && !CombatTrialDirector.EventWave(8),"Trials avoid boss waves");
            foreach(var track in new[]{"MossFortress","EmberFortress","BattleFallback"})Require(Resources.Load<AudioClip>("Expedition/Music/"+track)!=null,"Missing music "+track);
            Require(EncounterPatterns.Choose('U',1,0)==EncounterPatterns.Kind.ReturnDash,"Return duelist");
            Require(EncounterPatterns.Choose('V',1,0)==EncounterPatterns.Kind.FlankDash,"Flank hound");
            Require(EncounterPatterns.Choose('J',1,0)==EncounterPatterns.Kind.Leap,"Landing brute");
            Require(EncounterPatterns.Repeats('J',1,EncounterPatterns.Kind.Leap,false)==1,"Single landing");
            Require(CombatTrialDirector.TrialCount==4,"Four trials");
            Require(RiftGamble.Outcome(0)==0 && RiftGamble.Outcome(.099f)==0 && RiftGamble.Outcome(.1f)==1 && RiftGamble.Outcome(.899f)==1 && RiftGamble.Outcome(.9f)==2,"10/80/10 boundaries");
            Require(RegionMusic.SelectTrack(true,false,0)==0 && RegionMusic.SelectTrack(false,true,0)==1 && RegionMusic.SelectTrack(false,true,1)==2,"Menu/region music split");
            var progression=new EquippedWeapon(SurvivorClassKind.Gunner,10,.6f,7f,9f);
            progression.AddCriticalDamage();Require(Mathf.Approximately(progression.CriticalMultiplier,1f),"Legacy multiplier upgrade ignored");
            owner=new GameObject("Phase12 Temporary Player");owner.SetActive(false);
            projectile=new GameObject("Phase12 Temporary Projectile");projectile.SetActive(false);
            var gamble=owner.AddComponent<RiftGamble>();
            BindGambleForValidation(gamble);
            Require(ReferenceEquals(RiftGamble.Active,gamble),"Validation gamble binding failed");
            Require(!gamble.RollForWave(1,0,0),"Unowned gamble must not roll");
            gamble.Acquire();Require(!gamble.HasResult,"Acquisition must wait for next wave");
            Require(gamble.RollForWave(2,.5f,0) && !gamble.RollForWave(2,0,3),"Roll once per wave");
            gamble.ClearWave();Require(gamble.Owned && !gamble.HasResult,"Wave end removes effect, preserves ownership");
            Require(gamble.RollForWave(102,.95f,2) && gamble.Result==2,"Region transition roll");
            Require(gamble.RollForWave(103,.5f,5),"Condensed power normal roll rejected");
            Require(Mathf.Approximately(RiftGamble.DamageScale,1.20f) && Mathf.Approximately(RiftGamble.SizeScale,.85f),"Condensed power normal result");
            Require(gamble.RollForWave(104,.01f,5),"Condensed power jackpot roll rejected");
            Require(Mathf.Approximately(RiftGamble.DamageScale,1.20f) && Mathf.Approximately(RiftGamble.SizeScale,1f),"Condensed power jackpot");
            Require(gamble.RollForWave(105,.95f,5),"Condensed power misfortune roll rejected");
            Require(Mathf.Approximately(RiftGamble.DamageScale,1f) && Mathf.Approximately(RiftGamble.SizeScale,.85f),"Condensed power misfortune");
            gamble.ResetForRun();Require(!gamble.Owned && !gamble.HasResult,"Run resets gamble");
            var xp=owner.AddComponent<PlayerExperience>();
            xp.GrantReward("중간보스",1);xp.GrantReward("보스",2);xp.GrantReward("이벤트",1);
            Require(xp.PendingUpgrades==3 && xp.CurrentReward.Strength==1,"Reward queue count/order");
            xp.ConsumeUpgrade();Require(xp.CurrentReward.Strength==2,"Boss reward strength");
            xp.ConsumeUpgrade();xp.ConsumeUpgrade();Require(xp.PendingUpgrades==0 && !xp.ConsumeUpgrade(),"Reward consumption exactly once");
            var health=owner.AddComponent<PlayerHealth>();health.SetStartingHealth(7);health.IncreaseShield(2);
            Require(health.ShieldCapacity==2 && health.CurrentShield==2,"Shield upgrade");
            health.SetStartingHealth(5);Require(health.ShieldCapacity==0 && health.CurrentShield==0,"Shield run reset");
            var attack=owner.AddComponent<PlayerAutoAttack>();var bullet=projectile.AddComponent<Bullet>();
            var serialized=new SerializedObject(attack);serialized.FindProperty("bulletPrefab").objectReferenceValue=bullet;serialized.ApplyModifiedPropertiesWithoutUndo();
            attack.ConfigureClass(SurvivorClassKind.Gunner,SurvivorClassDefinition.GunnerDefaults());
            var starter=attack.WeaponAt(0);attack.AddSpread();starter.AddDamage(2);starter.UpgradeRank();
            Require(attack.AcquireWeapon(SurvivorClassKind.Archer,1),"Mixed acquisition");
            Require(ReferenceEquals(starter,attack.WeaponAt(0)) && starter.Choice==0,"Starter replaced");
            attack.WeaponAt(1).UpgradeRank();attack.WeaponAt(1).UpgradeRank();
            attack.SelectRepresentative(-1);
            Require(attack.RepresentativeSlot==1,"Representative slot did not follow upgrades");
            Require(attack.WeaponAt(1).Rank==3 && attack.WeaponAt(1).Spread==1 && attack.WeaponAt(1).DamageLevel==0,"Acquisition inheritance");
            Require(attack.AcquireWeapon(SurvivorClassKind.Gunner,1),"Synergy pair acquisition");
            for(int i=0;i<4;i++)attack.WeaponAt(2).UpgradeRank();
            Require(attack.EvolveWeapon(2) && !attack.EvolveWeapon(1) && attack.WeaponCount==2,"1+1=1 fusion evolution");
            attack.ConfigureClass(SurvivorClassKind.Gunner,SurvivorClassDefinition.GunnerDefaults());
            Require(attack.WeaponCount==1 && attack.WeaponAt(0).Rank==1 && attack.WeaponAt(0).Spread==0,"Run reset");
            Debug.Log("Phase 12 DATA CHECK PASSED. Unity Play/device interaction and UI checks are still required.");
        }
        catch(Exception e){Debug.LogException(e);}
        finally
        {
            try
            {
                if(owner!=null)UnityEngine.Object.DestroyImmediate(owner);
                if(projectile!=null)UnityEngine.Object.DestroyImmediate(projectile);
            }
            finally { BindGambleForValidation(previousGamble!=null?previousGamble:null); }
        }
    }
}
#endif
