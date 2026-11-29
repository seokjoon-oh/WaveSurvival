#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class FeedbackPhase14Validation
{
    private const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
    private static void Require(bool condition,string reason){if(!condition)throw new InvalidOperationException(reason);}
    private static object Get(object o,string name)=>o.GetType().GetField(name,Private).GetValue(o);
    private static void Set(object o,string name,object value)=>o.GetType().GetField(name,Private).SetValue(o,value);
    private static object Field(object o,string name)=>o.GetType().GetField(name).GetValue(o);
    private static void Build(LevelUpController c,bool reroll)=>typeof(LevelUpController).GetMethod("BuildChoices",Private).Invoke(c,new object[]{reroll});
    private static void BindGamble(RiftGamble value)=>typeof(RiftGamble).GetProperty("Active").GetSetMethod(true).Invoke(null,new object[]{value});
    [MenuItem("Tools/WaveSurvival/Validate Phase 14 Feedback")]
    public static void Validate()
    {
        if(EditorApplication.isPlaying){Debug.LogWarning("Stop Play mode first.");return;}
        GameObject owner=null,projectile=null,enemyObject=null;
        var oldGamble=RiftGamble.Active;var randomState=UnityEngine.Random.state;
        try
        {
            BindGamble(null);UnityEngine.Random.InitState(141128);
            Require(WeaponDatabase.All.Count>=20,"Expected at least 20 definitions");
            var ids=new HashSet<string>();
            foreach(var definition in WeaponDatabase.All)
            {
                Require(ids.Add(definition.Id),"Duplicate weapon ID");
                Require(WeaponDatabase.Get(definition.Kind,definition.Choice)==definition,"Lookup differs");
                Require(definition.Sprite!=null,"Missing sprite: "+definition.Id);
                var w=new EquippedWeapon(definition.Kind,3,.6f,7,9);w.Specialize(definition.Choice);
                Require(w.Choice==definition.Choice && w.Damage>0 && w.Interval>0,"Invalid weapon "+definition.Id);
                Require(w.RollHit().CriticalTier==0,"Critical hit returned");
            }
            Require(WeaponDatabase.Get(SurvivorClassKind.Gunner,9)==null,"Invalid choice accepted");
            foreach(int count in new[]{1,2,3,4})foreach(bool allowed in new[]{false,true})
            foreach(UpgradeCategory previous in Enum.GetValues(typeof(UpgradeCategory)))
                for(int sample=0;sample<1000;sample++)
                {
                    var type=UpgradeScreenSchedule.Next(count,allowed,previous,2,sample/1000f);
                    Require(type!=previous,"Third consecutive category");
                    Require((allowed && count<4) || type!=UpgradeCategory.WeaponAcquisition,"Unavailable acquisition scheduled");
                }
            Require(CombatNumbers.FromLegacy(7)==700 && CombatNumbers.FromLegacy(2160)==216000,"HP conversion");
            Require(CombatNumbers.LegacyCeil(300,1.5f)==500,"Legacy melee rounding changed");
            var common=new WeaponUpgradeProfile();
            var bow=new EquippedWeapon(SurvivorClassKind.Archer,2,.65f,8.5f,14,common);
            Require(bow.Damage==200,"Base damage unit");common.Damage++;
            Require(bow.Damage==300,"Common +100");bow.AddDamage(2);Require(bow.Damage==500,"Local +200");
            common.Size++;bow.AddSize();Require(Mathf.Approximately(bow.Size,1.25f),"Common/local size split");
            var rocket=new EquippedWeapon(SurvivorClassKind.Gunner,1,.42f,7,9);rocket.Specialize(4);
            Require(rocket.AttackType==WeaponAttackType.Rocket && rocket.Damage==300 && Mathf.Approximately(rocket.Blast,1.7f),"Rocket configuration");
            var poison=new EquippedWeapon(SurvivorClassKind.Archer,2,.65f,8,14);poison.Specialize(4);
            Require(poison.PoisonDamage==50 && poison.PoisonDuration==3,"Poison configuration");poison.AddCaliber();
            Require(poison.PoisonDamage==60 && poison.PoisonDuration==3.5f,"Poison upgrade");
            var chain=new EquippedWeapon(SurvivorClassKind.Mage,3,.98f,7,8);chain.Specialize(4);chain.AddSpread();chain.AddCaliber();
            Require(chain.ChainTargets==5,"Chain upgrades");
            var scythe=new EquippedWeapon(SurvivorClassKind.Knight,3,.8f,1.8f,9);scythe.Specialize(4);
            Require(scythe.Damage==500 && scythe.AttackType==WeaponAttackType.Reaper,"Scythe configuration");

            owner=new GameObject("Phase14 Validation Player");owner.SetActive(false);
            projectile=new GameObject("Phase14 Validation Bullet");projectile.SetActive(false);
            var controller=owner.AddComponent<LevelUpController>();var attack=owner.GetComponent<PlayerAutoAttack>();
            var xp=owner.GetComponent<PlayerExperience>();var hp=owner.GetComponent<PlayerHealth>();
            var movement=owner.AddComponent<PlayerMovement>();var gamble=owner.AddComponent<RiftGamble>();
            Set(controller,"attack",attack);Set(controller,"experience",xp);Set(controller,"health",hp);Set(controller,"movement",movement);
            Set(attack,"bulletPrefab",projectile.AddComponent<Bullet>());
            var queue=(Queue<UpgradeReward>)Get(xp,"rewards");queue.Enqueue(new UpgradeReward("Test",1));
            foreach(SurvivorClassKind kind in Enum.GetValues(typeof(SurvivorClassKind)))
            {
                attack.ConfigureClass(kind,kind==SurvivorClassKind.Knight?SurvivorClassDefinition.KnightDefaults():kind==SurvivorClassKind.Archer?SurvivorClassDefinition.ArcherDefaults():kind==SurvivorClassKind.Mage?SurvivorClassDefinition.MageDefaults():SurvivorClassDefinition.GunnerDefaults());
                Set(controller,"category",UpgradeCategory.WeaponAcquisition);
                for(int reroll=0;reroll<25;reroll++)
                {
                    Build(controller,true);int own=0;var seen=new HashSet<string>();
                    foreach(var choice in (IEnumerable)Get(controller,"choices"))
                    {
                        Require(Field(choice,"Kind").ToString()=="Acquire","Acquisition mixed with upgrades");
                        var wk=(SurvivorClassKind)Field(choice,"WeaponKind");int build=(int)Field(choice,"Build");
                        Require(attack.CanAcquire(wk,build),"Owned/invalid acquisition offered");
                        Require(seen.Add(wk+":"+build),"Duplicate acquisition card");if(wk==kind)own++;
                        var text=(string)typeof(LevelUpController).GetMethod("CardText",Private).Invoke(controller,new object[]{choice,1});
                        Require(!string.IsNullOrEmpty(text),"Missing acquisition description");
                    }
                    Require(own>=1 && seen.Count==3,"Own-class guarantee or three choices missing");
                    Require(xp.PendingUpgrades==1 && controller.RerollsRemaining==2,"Build consumed reward or reroll budget");
                }
                var starter=attack.WeaponAt(0);starter.AddDamage(2);int damage=starter.Damage;
                var other=(SurvivorClassKind)(((int)kind+1)%4);
                Require(attack.AcquireWeapon(other,0),"Other-class starter unavailable");
                Require(attack.CurrentClass==kind && ReferenceEquals(starter,attack.WeaponAt(0)) && starter.Damage==damage,"Acquisition changed class/starter");
                Require(!attack.AcquireWeapon(other,0),"Duplicate weapon accepted");
                Require(attack.AcquireWeapon(kind,4) && attack.AcquireWeapon(other,4),"New weapons unavailable");
                Require(!attack.CanAcquire(kind,1),"Fifth weapon allowed");
                Set(controller,"category",UpgradeCategory.WeaponAcquisition);Build(controller,true);
                Require(controller.CurrentCategory!=UpgradeCategory.WeaponAcquisition,"Full slots still offer acquisition");
            }
            queue.Clear();queue.Enqueue(new UpgradeReward("Boss",2));
            foreach(var category in new[]{UpgradeCategory.Common,UpgradeCategory.WeaponUpgrade,UpgradeCategory.WeaponAcquisition})
            {
                Set(controller,"category",category);
                for(int i=0;i<30;i++)
                {
                    Build(controller,true);
                    foreach(var choice in (IEnumerable)Get(controller,"choices"))
                    {
                        string kind=Field(choice,"Kind").ToString();
                        Require(kind!="Acquire" && kind!="Evolve" && kind!="Gamble","Nonrepeatable doubled reward");
                        if(controller.IsCommonUpgradeScreen)Require(kind!="Spread","Common multishot still offered");
                        string text=(string)typeof(LevelUpController).GetMethod("CardText",Private).Invoke(controller,new object[]{choice,1});
                        Require(!text.Contains("분산 사격 · 연속 베기"),"Generic local upgrade label");
                    }
                    Require(xp.PendingUpgrades==1 && xp.CurrentReward.Strength==2,"Boss queue changed");
                }
            }
            enemyObject=new GameObject("Phase14 Validation Enemy");enemyObject.SetActive(false);
            var enemy=enemyObject.AddComponent<EnemyChase>();enemy.ApplyWaveStats(7,1,1);
            Require(enemy.CurrentHealth==700 && enemy.MaxHealth==700 && enemy.HealthRatio==1,"Enemy runtime HP scaling");
            enemy.ApplyWaveStats(7,1,1);Require(enemy.MaxHealth==700,"HP scaled twice");
            PoisonStatus.Apply(enemy,50,3);PoisonStatus.Apply(enemy,40,3);
            Require(enemy.GetComponents<PoisonStatus>().Length==1,"Poison stacked components");
            Require((int)Get(enemy.GetComponent<PoisonStatus>(),"tickDamage")==50,"Weaker poison overwrote stronger tick");
            Debug.Log("Phase 14 DATA CHECK PASSED. Compile/Play, mobile input, TTK and frame-time checks remain required.");
        }
        catch(Exception e){Debug.LogException(e.InnerException??e);}
        finally
        {
            if(owner!=null)UnityEngine.Object.DestroyImmediate(owner);
            if(projectile!=null)UnityEngine.Object.DestroyImmediate(projectile);
            if(enemyObject!=null)UnityEngine.Object.DestroyImmediate(enemyObject);
            BindGamble(oldGamble!=null?oldGamble:null);UnityEngine.Random.state=randomState;
        }
    }
}
#endif
