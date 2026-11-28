#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class FeedbackPhase13Validation
{
    private const BindingFlags PrivateInstance=BindingFlags.Instance|BindingFlags.NonPublic;
    private static void Require(bool condition,string reason)
    { if(!condition)throw new InvalidOperationException(reason); }
    private static object Get(object obj,string name)=>obj.GetType().GetField(name,PrivateInstance).GetValue(obj);
    private static void Set(object obj,string name,object value)=>obj.GetType().GetField(name,PrivateInstance).SetValue(obj,value);
    private static void Build(LevelUpController controller,bool reroll)
        => typeof(LevelUpController).GetMethod("BuildChoices",PrivateInstance).Invoke(controller,new object[]{reroll});
    private static string Kind(object choice)=>choice.GetType().GetField("Kind").GetValue(choice).ToString();
    private static List<string> Keys(LevelUpController controller)
    {
        var result=new List<string>();
        foreach(var c in (IEnumerable)Get(controller,"choices"))
            result.Add(Kind(c)+":"+c.GetType().GetField("Slot").GetValue(c)+":"+
                c.GetType().GetField("Build").GetValue(c)+":"+c.GetType().GetField("WeaponKind").GetValue(c));
        return result;
    }
    [MenuItem("Tools/WaveSurvival/Validate Phase 13 Feedback")]
    public static void Validate()
    {
        if(EditorApplication.isPlaying){Debug.LogWarning("Stop Play mode before this data check.");return;}
        GameObject owner=null;
        var randomState=UnityEngine.Random.state;
        try
        {
            UnityEngine.Random.InitState(131128);
            var budget=new UpgradeRerollBudget();
            Require(budget.TrySpend(10) && budget.Remaining==1,"First reroll charge");
            Require(!budget.TrySpend(10) && budget.Remaining==1,"Same-frame duplicate charge");
            Require(budget.TrySpend(11) && !budget.TrySpend(12) && budget.Remaining==0,"Two-per-run limit");
            budget.Reset();Require(budget.Remaining==2 && budget.TrySpend(10),"New run resets budget");
            foreach(int region in new[]{0,1})
            {
                Require(CombatFeedbackPolicy.BossCruiseSpeed(region)>0,"Boss must pursue with positive speed");
                foreach(char role in new[]{'F','D','B','M'})
                    Require(CombatFeedbackPolicy.StartRange(role,region,EncounterPatterns.Kind.Dash)<
                        CombatFeedbackPolicy.DashReach(role,region),"Dash starts beyond its reach");
                Require(CombatFeedbackPolicy.StartRange('U',region,EncounterPatterns.Kind.ReturnDash)<7f,"Return dash reach");
            }
            Require(CombatFeedbackPolicy.SeparateFinalBoss("BNNDFE")=="NNDFEB","Final boss order/count");
            Require(CombatFeedbackPolicy.SeparateFinalBoss("MNNFD")=="MNNFD","Midboss encounter changed");
            Require(CombatFeedbackPolicy.SeparateFinalBoss("B")=="B","Boss-only sequence");
            // Check the corrected bow axis after Y-mirroring and rotation for both facings.
            for(int choice=0;choice<3;choice++)for(int side=0;side<2;side++)
            {
                bool left=side==1;float angle=CombatFeedbackPolicy.HeldSpriteAngle(SurvivorClassKind.Archer,choice);
                Vector2 axis=new Vector2(Mathf.Cos(145f*Mathf.Deg2Rad),Mathf.Sin(145f*Mathf.Deg2Rad));
                if(left)axis.y=-axis.y;
                Vector2 rotated=Quaternion.Euler(0,0,(left?180f:0f)-(left?-angle:angle))*(Vector3)axis;
                Require(Vector2.Dot(rotated,left?Vector2.left:Vector2.right)>.999f,"Bow firing axis reversed");
            }

            // Inactive fixtures: explicitly wire dependencies; no Awake/OnEnable assumptions.
            owner=new GameObject("Phase13 Validation Fixture");owner.SetActive(false);
            var controller=owner.AddComponent<LevelUpController>();
            var attack=owner.GetComponent<PlayerAutoAttack>();var xp=owner.GetComponent<PlayerExperience>();
            var health=owner.GetComponent<PlayerHealth>();
            owner.AddComponent<PlayerMovement>();owner.AddComponent<RiftGamble>();
            Set(controller,"attack",attack);Set(controller,"experience",xp);Set(controller,"health",health);
            Set(attack,"classConfigured",true);
            var weapons=(List<EquippedWeapon>)Get(attack,"weapons");
            var rewards=(Queue<UpgradeReward>)Get(xp,"rewards");rewards.Enqueue(new UpgradeReward("Validation",1));
            foreach(SurvivorClassKind kind in Enum.GetValues(typeof(SurvivorClassKind)))
            {
                attack.GetType().GetProperty("CurrentClass").GetSetMethod(true).Invoke(attack,new object[]{kind});
                weapons.Clear();weapons.Add(new EquippedWeapon(kind,3,.6f,7f,12f));
                controller.ResetForRun();Set(controller,"category",UpgradeCategory.WeaponAcquisition);
                for(int roll=0;roll<24;roll++)
                {
                    Build(controller,true);bool own=false;
                    foreach(var c in (IEnumerable)Get(controller,"choices"))if(Kind(c)=="Acquire")
                        own|=(SurvivorClassKind)c.GetType().GetField("WeaponKind").GetValue(c)==kind;
                    Require(own,"First new weapon offer must match class");
                    Require(!controller.IsCommonUpgradeScreen && xp.PendingUpgrades==1,"Reroll changed category/reward queue");
                    Require((int)Get(controller,"selectionsOffered")==0,"Reroll advanced category schedule");
                }
            }
            Set(controller,"category",UpgradeCategory.Common);Build(controller,true);var old=Keys(controller);
            Build(controller,true);var next=Keys(controller);
            Require(next.Exists(k=>!old.Contains(k)),"Reroll returned unchanged common choices");
            Require(controller.IsCommonUpgradeScreen && xp.PendingUpgrades==1,"Common reroll lost category/reward");
            rewards.Clear();rewards.Enqueue(new UpgradeReward("Boss Validation",2));
            foreach(bool common in new[]{false,true})
            {
                Set(controller,"category",common?UpgradeCategory.Common:UpgradeCategory.WeaponUpgrade);
                for(int i=0;i<20;i++)
                {
                    Build(controller,true);
                    foreach(var c in (IEnumerable)Get(controller,"choices"))
                        Require(Kind(c)!="Acquire" && Kind(c)!="Gamble" && Kind(c)!="Evolve","Boss doubled reward contains a nonrepeatable choice");
                    Require(xp.CurrentReward.Strength==2 && xp.PendingUpgrades==1,"Reroll altered boss reward");
                }
            }
            weapons.Clear();var bow=new EquippedWeapon(SurvivorClassKind.Archer,2,.6f,8,12);
            var staff=new EquippedWeapon(SurvivorClassKind.Mage,4,.5f,7,9);staff.UpgradeRank();
            weapons.Add(bow);weapons.Add(staff);
            attack.SelectRepresentative(0);Require(attack.RepresentativeSlot==0,"Pinned class weapon lost to stronger staff");
            attack.SelectRepresentative(-1);Require(attack.RepresentativeSlot==1,"Automatic selection lost strongest rank");
            attack.SelectRepresentative(0);attack.SelectRepresentative(3);Require(attack.RepresentativeSlot==0,"Empty slot changed display");
            Require(xp.PickupRadius>=1.8f,"Legacy serialized radius bypasses pickup minimum");
            Require(EquippedWeapon.ResolveDamage(10,1,3,.1f)==10,"Critical hits reintroduced");
            Debug.Log("Phase 13 DATA CHECK PASSED. Unity Play/mobile interaction checks remain required.");
        }
        catch(Exception exception){Debug.LogException(exception.InnerException??exception);}
        finally
        {
            if(owner!=null)UnityEngine.Object.DestroyImmediate(owner);
            UnityEngine.Random.state=randomState;
        }
    }
}
#endif
