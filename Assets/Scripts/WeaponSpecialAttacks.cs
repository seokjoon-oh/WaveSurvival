using System.Collections.Generic;
using UnityEngine;

public static class WeaponSpecialAttacks
{
    public static void Lightning(Vector3 origin,EnemyChase first,EquippedWeapon weapon,ClassSkillController.HitWindow charge)
    {
        var visited=new HashSet<EnemyChase>();
        var target=first;Vector3 from=origin;
        // Unique targets bound the chain even with unlimited upgrades.
        for(int hit=0;hit<weapon.ChainTargets && target!=null;hit++)
        {
            if(!target.IsAlive)break;
            visited.Add(target);Vector3 at=target.transform.position;
            WeaponLightningTrace.Show(from,at);
            int before=target.CurrentHealth;
            target.TakeDamage(weapon.Damage,0,DamageVisualKind.Heavy);
            if(target.CurrentHealth<before && charge!=null)charge.Record(target,!target.IsAlive);
            from=at;target=null;float nearest=weapon.ChainRange*weapon.ChainRange;
            foreach(var candidate in EnemyChase.Live)
            {
                if(candidate==null || !candidate.IsAlive || visited.Contains(candidate))continue;
                float distance=(candidate.transform.position-at).sqrMagnitude;
                if(distance<=nearest){nearest=distance;target=candidate;}
            }
        }
    }
}
