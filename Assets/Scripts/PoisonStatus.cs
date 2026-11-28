using UnityEngine;

// One poison status per enemy: refresh duration, retain strongest tick, never stack instances.
[DisallowMultipleComponent]
public sealed class PoisonStatus : MonoBehaviour
{
    private EnemyChase enemy;
    private int tickDamage;
    private float remaining,untilTick=.5f;
    public static void Apply(EnemyChase target,int damage,float duration)
    {
        if(target==null || !target.IsAlive)return;
        var status=target.GetComponent<PoisonStatus>();
        if(status==null)status=target.gameObject.AddComponent<PoisonStatus>();
        if(status.remaining<=0){status.tickDamage=0;status.untilTick=.5f;}
        status.enemy=target;status.tickDamage=Mathf.Max(status.tickDamage,damage);
        status.remaining=Mathf.Max(status.remaining,duration);status.enabled=true;
    }
    private void Update()
    {
        if(enemy==null || !enemy.IsAlive){enabled=false;return;}
        if(GameManager.Instance!=null && GameManager.Instance.IsGameplayBlocked)return;
        float elapsed=Mathf.Min(Time.deltaTime,remaining);
        remaining-=elapsed;untilTick-=elapsed;
        while(untilTick<=.00001f && enemy.IsAlive)
        {enemy.TakeDamage(tickDamage,0,DamageVisualKind.Poison);untilTick+=.5f;}
        if(remaining<=0)enabled=false;
    }
}
