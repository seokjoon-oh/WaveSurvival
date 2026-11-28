using System.Collections.Generic;
using UnityEngine;

// One motor owns each campaign enemy. Every attack step locks its geometry before the tell.
[DisallowMultipleComponent]
public class ExpeditionEnemyMotor : MonoBehaviour
{
    private enum State { Pursue, Tell, Dash, Leap, Recover }
    private State state;
    private static readonly HashSet<ExpeditionEnemyMotor> attacking=new HashSet<ExpeditionEnemyMotor>();
    private Vector2 chainOrigin;
    private float flankSide;
    private EnemyChase enemy;
    private PlayerHealth hero;
    private char role;
    private int region,cycle,remaining,chainIndex;
    private float clock,warning,dashDuration,routeAt;
    private bool dashHit;
    private Vector2 origin,aim,destination,waypoint;
    private EncounterPatterns.Kind pattern;
    private readonly List<Vector2> centers=new List<Vector2>();
    private readonly List<Vector2> rays=new List<Vector2>();
    private readonly List<CombatTelegraph> tells=new List<CombatTelegraph>();
    private SpriteRenderer art;
    private Vector3 neutralScale,neutralPosition,lastPosition;
    private float radius,arc,dashWidth;
    public bool IsWinding => state!=State.Pursue;
    public bool CanReceiveCrowdPush => state==State.Pursue || state==State.Recover;
    private bool Boss => role=='B'||role=='M';
    private bool Enraged => Boss&&enemy.HealthRatio<=.5f;
    private Vector2 Pos => transform.position;
    public void Configure(char value,int stage=0)
    {
        role=value;region=stage;enemy=GetComponent<EnemyChase>();enemy.UseExpeditionMotor(Boss);
        foreach(var m in GetComponents<MonoBehaviour>())
            if(m is ArenaBoss||m is BatLunge||m is EnemyCombatPattern)m.enabled=false;
        // Old procedural boss blade must not survive alongside the new atlas character.
        var blade=transform.Find("Gate blade");if(blade!=null)blade.gameObject.SetActive(false);
        state=State.Pursue;clock=Random.Range(.7f,1.8f);
    }
    private void Start()
    {
        var p=GameObject.FindGameObjectWithTag("Player");if(p!=null)hero=p.GetComponent<PlayerHealth>();
        var t=transform.Find("Visual/Body");art=t!=null?t.GetComponent<SpriteRenderer>():GetComponent<SpriteRenderer>();
        if(art!=null){neutralScale=art.transform.localScale;neutralPosition=art.transform.localPosition;}
        lastPosition=transform.position;
    }
    private void Update()
    {
        if(enemy==null||!enemy.IsAlive||hero==null||hero.CurrentHealth<=0){Clear();return;}
        if(GameManager.Instance!=null&&GameManager.Instance.IsGameplayBlocked)return;
        clock-=Time.deltaTime;
        if(state==State.Tell)
        {
            foreach(var tell in tells)if(tell!=null)tell.SetProgress(1-clock/warning);
            if(clock<=0)Resolve();return;
        }
        if(state==State.Leap)
        {
            float progress=Mathf.Clamp01(1-clock/dashDuration);
            Vector2 to=Vector2.Lerp(origin,destination,progress);
            transform.position=new Vector3(to.x,to.y,transform.position.z);
            if(clock<=0)
            {
                if(Vector2.Distance(hero.transform.position,destination)<=radius)hero.TakeDamage(Boss?2:1);
                EndStep();
            }
            return;
        }
        if(state==State.Dash)
        {
            Vector2 from=Pos;
            // Straight-line blocked travel: no untelegraphed wall sliding during a dash.
            Vector2 intended=Vector2.Lerp(origin,destination,Mathf.Clamp01(1-clock/dashDuration));
            Vector2 to=StraightMove(from,intended);
            transform.position=new Vector3(to.x,to.y,transform.position.z);
            if(!dashHit&&CombatTelegraph.ContainsCapsule(hero.transform.position,from,to,dashWidth))
            {dashHit=true;hero.TakeDamage(1);}
            if(clock<=0 || Vector2.Distance(to,intended)>.02f)EndStep();return;
        }
        if(state==State.Recover)
        {
            if(clock<=0){state=State.Pursue;clock=Boss?.45f:Random.Range(.65f,1.2f);}return;
        }
        Vector2 delta=(Vector2)hero.transform.position-Pos;float distance=delta.magnitude;
        var nextPattern=EncounterPatterns.Choose(role,region,cycle);
        // A close enemy uses a readable melee tell instead of firing a dash through zero distance.
        if((Boss && distance<2.3f) || (!Boss && distance<1.25f))
            nextPattern=EncounterPatterns.Kind.Slash;
        else if(Boss && nextPattern==EncounterPatterns.Kind.Slash && distance>3.3f)
            nextPattern=EncounterPatterns.Kind.Dash;
        float trigger=CombatFeedbackPolicy.StartRange(role,region,nextPattern);
        float preferredStop=role=='E'?4.8f:role=='N'?1.0f:Boss?3.2f:4.5f;
        float stop=Mathf.Min(preferredStop,trigger-.2f);
        Vector2 target=hero.transform.position;
        if(role=='E')
        {
            Vector2 radial=delta.sqrMagnitude>.001f?delta.normalized:Vector2.right;
            Vector2 tangent=new Vector2(-radial.y,radial.x)*(GetEntityId().GetHashCode()%2==0?1:-1);
            target=Pos+(distance>5.5f?radial:distance<3.4f?-radial:tangent)*2f;
        }
        else if(region==1&&role=='N'&&distance>2f)
            target+=new Vector2(-delta.y,delta.x).normalized*(GetEntityId().GetHashCode()%2==0?1.3f:-1.3f);
        if(distance>stop||role=='E')MoveToward(target);
        // Trigger distance follows the selected attack, including short-range dash variants.
        if(clock<=0&&distance<=trigger)
        {
            if(EncounterPatterns.IsDash(nextPattern) && nextPattern!=EncounterPatterns.Kind.FlankDash &&
                Vector2.Distance(Pos,StraightMove(Pos,(Vector2)hero.transform.position)) < distance-.45f)
            { if(distance<=stop)MoveToward(target); clock=.15f; return; }
            if(!ReserveAttack()){clock=.2f;return;}
            chainOrigin=Pos;flankSide=Random.value<.5f?-1:1;
            pattern=nextPattern;cycle++;
            remaining=EncounterPatterns.Repeats(role,region,pattern,Enraged);chainIndex=0;BeginStep();
        }
    }
    private bool ReserveAttack()
    {
        if(Boss)return true;
        attacking.RemoveWhere(m=>m==null||!m.isActiveAndEnabled||m.enemy==null||!m.enemy.IsAlive);
        if(attacking.Count >= (region==1?4:3))return false;
        if(role=='E')foreach(var other in attacking)if(other.role=='E')return false;
        attacking.Add(this);return true;
    }
    private void MoveToward(Vector2 target)
    {
        if(Time.time>=routeAt){waypoint=TerrainCollision.NextWaypoint(Pos,target,enemy.CrowdRadius);routeAt=Time.time+.4f;}
        Vector2 step=Vector2.MoveTowards(Pos,waypoint,enemy.MoveSpeed*(Boss?1.15f:1f)*Time.deltaTime);
        transform.position=TerrainCollision.Move(transform.position,new Vector3(step.x,step.y,transform.position.z),enemy.CrowdRadius);
    }
    private Vector2 StraightMove(Vector2 from,Vector2 to)
    {
        int count=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(from,to)/.1f));Vector2 safe=from;
        for(int i=1;i<=count;i++)
        {
            Vector2 p=Vector2.Lerp(from,to,(float)i/count);
            if(!TerrainCollision.IsFree(p,enemy.CrowdRadius))break;safe=p;
        }
        return safe;
    }
    private Vector2 Ray(float degrees) => Quaternion.Euler(0,0,degrees)*(Vector3)aim;
    private void BeginStep()
    {
        Clear();state=State.Tell;origin=Pos;
        aim=((Vector2)hero.transform.position-origin).normalized;if(aim.sqrMagnitude<.01f)aim=Vector2.right;
        warning=EncounterPatterns.Warning(role,region,pattern);clock=warning;
        Color color=Boss?new Color(1,.38f,.12f):role=='D'?new Color(1,.7f,.2f):new Color(1,.55f,.32f);
        if(EncounterPatterns.IsDash(pattern))
        {
            float reach=CombatFeedbackPolicy.DashReach(role,region);
            destination=StraightMove(origin,origin+aim*Mathf.Min(reach,Vector2.Distance(origin,hero.transform.position)+1.2f));
            if(pattern==EncounterPatterns.Kind.ReturnDash)
            {
                if(chainIndex==0)destination=StraightMove(origin,origin+aim*Mathf.Min(7f,Vector2.Distance(origin,hero.transform.position)+1.8f));
                else destination=StraightMove(origin,chainOrigin);
            }
            else if(pattern==EncounterPatterns.Kind.FlankDash)
            {
                Vector2 side=new Vector2(-aim.y,aim.x)*flankSide;
                destination=chainIndex==0?StraightMove(origin,origin+side*2.3f+aim*.7f):StraightMove(origin,origin+aim*Mathf.Min(7f,Vector2.Distance(origin,hero.transform.position)+1.1f));
            }
            dashWidth=Boss?.58f:role=='D'?.46f:.40f;
            tells.Add(CombatTelegraph.WarningCapsule(origin,destination,dashWidth,color));
        }
        else if(pattern==EncounterPatterns.Kind.Leap)
        {
            destination=StraightMove(origin,Vector2.MoveTowards(origin,hero.transform.position,Boss?7f:5.5f));
            radius=Boss?(Enraged?2.0f:1.7f):1.35f;
            tells.Add(CombatTelegraph.WarningSector(destination,Vector2.right,radius,360,new Color(.95f,.65f,.15f)));
        }
        else if(pattern==EncounterPatterns.Kind.Slash)
        {
            radius=Boss?2.65f:1.45f;arc=Boss?(region==1?160f:130f):(region==1?120f:95f);
            tells.Add(CombatTelegraph.WarningSector(origin,aim,radius,arc,color));
        }
        else if(pattern==EncounterPatterns.Kind.Fan||pattern==EncounterPatterns.Kind.Nova)
        {
            if(pattern==EncounterPatterns.Kind.Fan)
            {
                int half=Boss?(region==1?3:2):1;
                for(int i=-half;i<=half;i++)rays.Add(Ray(i*19f+(chainIndex%2==1?12f:0f)));
            }
            else
            {
                int count=region==1?(Enraged?20:16):12;
                float gap=chainIndex*35f;
                for(int i=0;i<count;i++){float a=i*360f/count;if(Mathf.Abs(Mathf.DeltaAngle(gap,a))>=30f)rays.Add(Ray(a));}
            }
            foreach(var ray in rays)tells.Add(CombatTelegraph.WarningCapsule(origin,origin+ray*4.5f,.08f,color));
        }
        else
        {
            radius=Boss?(pattern==EncounterPatterns.Kind.Cross?1.15f:Enraged?2.1f:1.8f):(region==1?1.5f:1.25f);
            Vector2 point=hero.transform.position;
            centers.Add(point);
            if(pattern==EncounterPatterns.Kind.Cross)
            {
                Vector2 side=new Vector2(-aim.y,aim.x);
                centers.Add(point+side*3.2f);centers.Add(point-side*3.2f);
                if(role=='B'){centers.Add(point+aim*3.2f);centers.Add(point-aim*3.2f);}
            }
            foreach(var p in centers)tells.Add(CombatTelegraph.WarningSector(p,Vector2.right,radius,360,color));
        }
    }
    private void Resolve()
    {
        if(EncounterPatterns.IsDash(pattern))
        {state=State.Dash;dashDuration=Boss?.48f:.36f;clock=dashDuration;dashHit=false;return;}
        if(pattern==EncounterPatterns.Kind.Leap)
        {state=State.Leap;dashDuration=.45f;clock=dashDuration;return;}
        if(pattern==EncounterPatterns.Kind.Slash)
        {
            if(CombatTelegraph.ContainsSector(hero.transform.position,origin,aim,radius,arc))hero.TakeDamage(1);
        }
        else if(rays.Count>0)
            foreach(var ray in rays)EnemyProjectile.Fire(origin,ray,hero,region==1?5.8f:4.6f);
        else foreach(var p in centers)
            if(Vector2.Distance(hero.transform.position,p)<=radius){hero.TakeDamage(Boss?2:1);break;}
        EndStep();
    }
    private void EndStep()
    {
        foreach(var t in tells)if(t!=null)t.Impact();tells.Clear();centers.Clear();rays.Clear();
        remaining--;chainIndex++;
        if(remaining>0){BeginStep();return;}
        attacking.Remove(this);state=State.Recover;clock=Boss?(Enraged?.85f:1.15f):role=='D'?1.1f:.85f;
    }
    private void LateUpdate()
    {
        if(art==null||hero==null||(GameManager.Instance!=null&&GameManager.Instance.IsGameplayBlocked))return;
        bool moving=(transform.position-lastPosition).sqrMagnitude>.00001f;lastPosition=transform.position;
        float t=state==State.Tell?Mathf.Clamp01(1-clock/warning):0;
        float stretch=state==State.Dash?.16f:-t*.08f;
        float height=state==State.Leap?1.4f*Mathf.Sin(Mathf.Clamp01(1-clock/dashDuration)*Mathf.PI):0;
        art.transform.localScale=Vector3.Scale(neutralScale,new Vector3(1+stretch,1-stretch,1));
        if(art.transform!=transform)art.transform.localPosition=neutralPosition+Vector3.up*(height+(moving?.045f*Mathf.Abs(Mathf.Sin(Time.time*11)):0));
        art.flipX=hero.transform.position.x<transform.position.x;
    }
    private void Clear(){foreach(var t in tells)if(t!=null)Destroy(t.gameObject);tells.Clear();centers.Clear();rays.Clear();}
    private void OnDisable(){attacking.Remove(this);Clear();}
}

