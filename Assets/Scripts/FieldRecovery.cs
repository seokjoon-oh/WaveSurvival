using System.Collections.Generic;
using UnityEngine;

// A field pickup, not a permanent item/inventory system. Owned by the current player/run.
[DisallowMultipleComponent]
public class FieldRecovery : MonoBehaviour
{
    public const float DropChance = .01f;
    public const float DropCooldown = 20f;
    public const float Lifetime = 45f;
    public const int MaximumOnField = 2;
    private readonly List<RecoveryPickup> drops = new List<RecoveryPickup>();
    private PlayerHealth health;
    private float sinceDrop = DropCooldown;
    private int region = -1;
    private void Awake() { health=GetComponent<PlayerHealth>(); region=ArenaFloorVisual.Active!=null?ArenaFloorVisual.Active.Region:0; }
    private void Update()
    {
        var gm=GameManager.Instance;
        if(gm!=null && gm.IsGameOver){ Clear(); return; }
        if(gm!=null && gm.IsGameplayBlocked)return;
        int current=ArenaFloorVisual.Active!=null?ArenaFloorVisual.Active.Region:0;
        if(region!=current){ Clear(); region=current; }
        sinceDrop+=Time.deltaTime;
    }
    public static bool Eligible(float roll, float elapsed, int count) => roll<DropChance && elapsed>=DropCooldown && count<MaximumOnField;
    public static void TryDrop(Vector3 position)
    {
        var xp=PlayerExperience.Active; if(xp==null)return;
        var source=xp.GetComponent<FieldRecovery>(); if(source!=null) source.TrySpawn(position);
    }
    private void TrySpawn(Vector3 position)
    {
        drops.RemoveAll(p=>p==null);
        var gm=GameManager.Instance;
        if(health==null || health.CurrentHealth<=0 || (gm!=null && gm.IsGameplayBlocked) ||
            !Eligible(Random.value,sinceDrop,drops.Count))return;
        Vector2 point=position; bool found=TerrainCollision.IsFree(point,.5f);
        for(int ring=1;ring<=4 && !found;ring++)for(int i=0;i<12 && !found;i++)
        {
            float a=i*Mathf.PI*2f/12f; var test=(Vector2)position+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*ring*.5f;
            if(TerrainCollision.IsFree(test,.5f)){point=test;found=true;}
        }
        if(!found)return;
        var go=new GameObject("Field Recovery +1"); go.transform.position=point;
        var pickup=go.AddComponent<RecoveryPickup>(); pickup.Initialize(this,health);
        drops.Add(pickup); sinceDrop=0f;
    }
    public void Forget(RecoveryPickup pickup){ drops.Remove(pickup); }
    private void Clear(){foreach(var p in drops)if(p!=null)Destroy(p.gameObject);drops.Clear();}
    private void OnDestroy(){Clear();}
}
