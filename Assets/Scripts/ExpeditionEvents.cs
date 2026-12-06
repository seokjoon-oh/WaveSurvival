using System.Collections.Generic;
using UnityEngine;

// Only one hazard sequence at once. No hazards during rewards, pause or boss waves.
public class ExpeditionEvents : MonoBehaviour
{
    private WaveSpawner wave;
    private PlayerHealth hero;
    private CombatTrialDirector trials;
    private float next=9f,remaining;
    private readonly List<CombatTelegraph> tells=new List<CombatTelegraph>();
    private readonly List<Vector2> points=new List<Vector2>();
    private void Start(){wave=GetComponent<WaveSpawner>();trials=GetComponent<CombatTrialDirector>();var p=GameObject.FindGameObjectWithTag("Player");if(p!=null)hero=p.GetComponent<PlayerHealth>();}
    private void Update()
    {
        if(wave==null||hero==null)return;
        if(trials!=null&&trials.IsActive){Clear();next=9f;return;}
        if(!wave.CampaignEnabled||!wave.IsCombatActive||wave.LocalWave==WaveSpawner.CampaignMidbossWave||wave.LocalWave==WaveSpawner.CampaignWaveCount){Clear();next=9f;return;}
        if(GameManager.Instance!=null&&GameManager.Instance.IsGameplayBlocked)return;
        if(tells.Count>0)
        {
            remaining-=Time.deltaTime;foreach(var t in tells)if(t!=null)t.SetProgress(1f-remaining/1.3f);
            if(remaining>0)return;
            foreach(var point in points)if(Vector2.Distance(point,hero.transform.position)<=1.05f){hero.TakeDamage(1);break;}
            foreach(var t in tells)if(t!=null)t.Impact();tells.Clear();points.Clear();next=11f;return;
        }
        next-=Time.deltaTime;if(next>0||wave.LocalWave<2)return;
        int count=wave.RegionIndex==0?1:2;
        for(int i=0;i<count;i++)
        {
            Vector2 point=(Vector2)hero.transform.position+(i==0?Vector2.zero:Random.insideUnitCircle*4f);
            if(!TerrainCollision.IsFree(point,.3f))continue;
            points.Add(point);tells.Add(CombatTelegraph.WarningSector(point,Vector2.right,1.05f,360f,
                wave.RegionIndex==0?new Color(.5f,.85f,1f):wave.RegionIndex==2?new Color(1f,.20f,.46f):new Color(1f,.4f,.15f)));
        }
        remaining=1.3f;if(tells.Count==0)next=3f;
    }
    private void Clear(){foreach(var t in tells)if(t!=null)Destroy(t.gameObject);tells.Clear();points.Clear();}
    private void OnDisable(){Clear();}
}
