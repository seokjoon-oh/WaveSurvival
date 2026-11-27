#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class ExpeditionValidation
{
    private static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
    [MenuItem("Tools/WaveSurvival/Validate Phase 7 Data")]
    public static void Validate()
    {
        if(EditorApplication.isPlaying){Debug.LogWarning("Stop Play mode before running this data check.");return;}
        GameObject owner=null,projectile=null;
        try
        {
            foreach(string atlas in new[]{"TerrainAtlas","EnemyAtlas","PlayerAtlas","WeaponAtlas","PropsAtlas"})
                Require(Resources.Load<Texture2D>("Expedition/"+atlas)!=null,"Missing art: "+atlas);
            var method=typeof(WaveSpawner).GetMethod("Campaign",BindingFlags.Static|BindingFlags.NonPublic);
            Require(method!=null,"Campaign method missing");
            for(int region=0;region<2;region++)
            {
                var waves=(WaveSpawner.WaveTuning[])method.Invoke(null,new object[]{region});
                Require(waves.Length==6,"Expected six waves per region");
                for(int i=0;i<6;i++)
                {
                    Require(waves[i].normalHealth>0&&waves[i].interval>=.1f,"Invalid wave balance");
                    Require(waves[i].pattern.Contains("M")== (i==2),"Miniboss placement");
                    Require(waves[i].pattern.Contains("B")== (i==5),"Boss placement");
                }
            }
            owner=new GameObject("Phase7 Temporary Test");owner.SetActive(false);
            projectile=new GameObject("Phase7 Temporary Projectile");projectile.SetActive(false);
            var bullet=projectile.AddComponent<Bullet>();var attack=owner.AddComponent<PlayerAutoAttack>();
            var serialized=new SerializedObject(attack);serialized.FindProperty("bulletPrefab").objectReferenceValue=bullet;serialized.ApplyModifiedPropertiesWithoutUndo();
            for(int kind=0;kind<4;kind++)
            {
                attack.ConfigureClass((SurvivorClassKind)kind,SurvivorClassDefinition.GunnerDefaults());
                var starter=attack.WeaponAt(0);
                Require(starter.Spread==0&&starter.Rank==1,"New run must reset shared upgrades");
                attack.AddSpread();attack.IncreaseAttackDamage(2);attack.ImproveAttackSpeed(.15f);attack.ImproveMastery();
                for(int n=1;n<=3;n++)Require(attack.AcquireWeapon((SurvivorClassKind)((kind+n)%4),1),"Mixed acquisition failed");
                Require(ReferenceEquals(starter,attack.WeaponAt(0))&&starter.Choice==0,"Starter replaced");
                Require(attack.WeaponCount==4&&!attack.AcquireWeapon((SurvivorClassKind)kind,2),"Four-slot limit");
                for(int slot=0;slot<4;slot++)
                {
                    var w=attack.WeaponAt(slot);
                    Require(w.Spread==1&&w.DamageLevel==2&&w.SpeedLevel==1&&w.Rank==2,"Late weapon did not inherit upgrades");
                }
                starter.Timer=.31f;attack.WeaponAt(1).Timer=.72f;
                attack.AddSpread();
                Require(Mathf.Approximately(starter.Timer,.31f)&&Mathf.Approximately(attack.WeaponAt(1).Timer,.72f),"Cooldowns accidentally shared");
                float beforeInterval=starter.Interval;
                for(int n=0;n<100;n++)
                {
                    attack.AddSpread();attack.IncreaseAttackDamage(1);attack.AddCaliber();
                    attack.IncreaseAttackSize();attack.ImproveThrust();attack.ImproveMastery();attack.ImproveAttackSpeed(.15f);
                }
                for(int slot=0;slot<4;slot++)
                {
                    var w=attack.WeaponAt(slot);
                    Require(w.Spread==102&&w.DamageLevel==102&&w.Caliber==100&&w.SizeLevel==100&&w.Rank==102&&w.SpeedLevel==101,"Upgrade capped or multiplied per slot");
                    if(w.Kind==SurvivorClassKind.Knight)Require(w.ThrustLevel>=100,"Thrust capped");
                    Require(w.Interval>0&&!float.IsNaN(w.Interval),"Invalid interval");
                }
                Require(starter.Interval<beforeInterval,"High-level speed improvement stopped");
                Require(attack.EvolutionFor(0)!=null,"Mixed-class evolution unavailable");
                int oldDamage=starter.Damage;
                Require(attack.EvolveWeapon(0)&&starter.Damage==oldDamage+3,"Evolution damage");
                Require(attack.WeaponCount==4&&!attack.EvolveWeapon(0),"Evolution consumed equipment or repeated");
                attack.AddSpread();for(int slot=0;slot<4;slot++)Require(attack.WeaponAt(slot).Spread==103,"Post-evolution shared upgrade disconnected");
            }
            var skills=owner.GetComponent<ClassSkillController>();if(skills==null)skills=owner.AddComponent<ClassSkillController>();
            float initial=skills.ChargeMultiplier;for(int i=0;i<100;i++)skills.ImproveChargeRate();
            Require(Mathf.Approximately(skills.ChargeMultiplier,initial+15f),"Skill charge level capped");
            Debug.Log("Phase 7 DATA CHECK PASSED: shared upgrades, late acquisition, 100-level stress, reset, independent cooldowns, evolution, 12 waves, 5 atlases. Play/device checks still required.");
        }
        catch(Exception ex){Debug.LogException(ex);}
        finally{if(owner!=null)UnityEngine.Object.DestroyImmediate(owner);if(projectile!=null)UnityEngine.Object.DestroyImmediate(projectile);}
    }
}
#endif
