#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class ExpeditionValidation
{
    private static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
    [MenuItem("Tools/WaveSurvival/Validate Phase 6 Data")]
    public static void Validate()
    {
        if(EditorApplication.isPlaying){Debug.LogWarning("Stop Play mode before running this data check.");return;}
        GameObject owner=null,projectile=null;
        try
        {
            foreach(string atlas in new[]{"TerrainAtlas","EnemyAtlas","PlayerAtlas"})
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
                    Require(waves[i].pattern.Contains("M")== (i==2),"Miniboss must be in wave 3");
                    Require(waves[i].pattern.Contains("B")== (i==5),"Boss must be in wave 6");
                }
            }
            owner=new GameObject("Phase6 Temporary Test");owner.SetActive(false);
            projectile=new GameObject("Phase6 Temporary Projectile");projectile.SetActive(false);
            var bullet=projectile.AddComponent<Bullet>();var attack=owner.AddComponent<PlayerAutoAttack>();
            var serialized=new SerializedObject(attack);serialized.FindProperty("bulletPrefab").objectReferenceValue=bullet;serialized.ApplyModifiedPropertiesWithoutUndo();
            for(int kind=0;kind<4;kind++)
            {
                attack.ConfigureClass((SurvivorClassKind)kind,SurvivorClassDefinition.GunnerDefaults());
                var starter=attack.WeaponAt(0);starter.AddDamage(2);int damage=starter.Damage;
                for(int n=1;n<=3;n++)Require(attack.AcquireWeapon((SurvivorClassKind)((kind+n)%4),1),"Mixed acquisition failed");
                Require(attack.WeaponCount==4,"Four-slot limit failed");
                Require(ReferenceEquals(starter,attack.WeaponAt(0))&&starter.Choice==0&&starter.Damage==damage,"Starter/upgrade lost");
                Require(!attack.AcquireWeapon((SurvivorClassKind)kind,2),"Fifth weapon accepted");
                Require(attack.EvolutionFor(0)==null,"Premature evolution");
                for(int i=0;i<8;i++)starter.UpgradeRank();
                Require(starter.Rank==5,"Mastery cap failed");
                Require(attack.EvolutionFor(0)==null,"Missing partner gate");
                attack.WeaponAt(1).UpgradeRank();attack.WeaponAt(1).UpgradeRank();
                Require(attack.EvolutionFor(0)!=null,"Valid evolution unavailable");
                int oldDamage=starter.Damage;Require(attack.EvolveWeapon(0),"Evolution failed");
                Require(starter.Evolved&&starter.Damage==oldDamage+3&&attack.WeaponCount==4,"Evolution lost weapons or wrong stats");
                Require(!attack.EvolveWeapon(0),"Evolution applied twice");
                for(int choice=1;choice<=3;choice++)Require(WeaponBuild.Get((SurvivorClassKind)kind,choice)!=null,"Missing weapon definition");
            }
            Debug.Log("Phase 6 DATA CHECK PASSED: 4 starters retained, 4 mixed slots, evolution gates, 12 wave patterns, 3 atlases. Play/device checks still required.");
        }
        catch(Exception ex){Debug.LogException(ex);}
        finally{if(owner!=null)UnityEngine.Object.DestroyImmediate(owner);if(projectile!=null)UnityEngine.Object.DestroyImmediate(projectile);}
    }
}
#endif
