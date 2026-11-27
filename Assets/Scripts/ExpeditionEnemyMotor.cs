using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class ExpeditionEnemyMotor : MonoBehaviour
{
    private EnemyChase enemy;
    private PlayerHealth hero;
    private char role;
    private float clock=1.4f, windup=1.2f;
    private int cycle;
    private bool winding;
    private int resolvedFrame=-1;
    private SpriteRenderer art;
    private Vector3 neutralScale,neutralPosition,lastPosition;
    private Vector2 origin,aim;
    private readonly List<Vector2> points=new List<Vector2>();
    private readonly List<CombatTelegraph> tells=new List<CombatTelegraph>();
    public bool IsWinding => winding || Time.frameCount==resolvedFrame;
    public void Configure(char value)
    {
        role=value;enemy=GetComponent<EnemyChase>();enemy.UseExpeditionMotor(role=='B'||role=='M');
        foreach(var m in GetComponents<MonoBehaviour>())
            if(m is ArenaBoss||m is BatLunge||m is EnemyCombatPattern)m.enabled=false;
    }
    private void Start()
    {
        var p=GameObject.FindGameObjectWithTag("Player");if(p!=null)hero=p.GetComponent<PlayerHealth>();
        var t=transform.Find("Visual/Body");art=t!=null?t.GetComponent<SpriteRenderer>():null;
        if(art!=null){neutralScale=art.transform.localScale;neutralPosition=art.transform.localPosition;}
        lastPosition=transform.position;
    }
    private void LateUpdate()
    {
        if(art==null||hero==null||(GameManager.Instance!=null&&GameManager.Instance.IsGameplayBlocked))return;
        bool moving=(transform.position-lastPosition).sqrMagnitude>.00001f;lastPosition=transform.position;
        float pulse=winding?.07f*Mathf.Sin((1f-clock/windup)*Mathf.PI):0;
        art.transform.localScale=Vector3.Scale(neutralScale,new Vector3(1+pulse,1-pulse,1));
        art.transform.localPosition=neutralPosition+Vector3.up*(moving?.035f*Mathf.Abs(Mathf.Sin(Time.time*10)):0);
        art.flipX=hero.transform.position.x<transform.position.x;
    }
    private void Update()
    {
        if(enemy==null||!enemy.IsAlive||hero==null||hero.CurrentHealth<=0){Clear();return;}
        if(GameManager.Instance!=null&&GameManager.Instance.IsGameplayBlocked)return;
        clock-=Time.deltaTime;
        if(winding)
        {
            foreach(var t in tells)if(t!=null)t.SetProgress(1f-clock/windup);
            if(clock<=0)Resolve();return;
        }
        Vector2 offset=hero.transform.position-transform.position;float distance=offset.magnitude;
        float stop=role=='N'||role=='E'?5.5f:role=='F'?2.5f:3.0f;
        if(distance>stop)
            transform.position+=(Vector3)(offset.normalized*enemy.MoveSpeed*Time.deltaTime);
        else if((role=='N'||role=='E')&&distance<3f)
            transform.position-=(Vector3)(offset.normalized*enemy.MoveSpeed*.5f*Time.deltaTime);
        if(clock<=0&&distance<9f)Begin();
    }
    private void Begin()
    {
        Clear();winding=true;origin=transform.position;
        aim=((Vector2)hero.transform.position-origin).normalized;if(aim.sqrMagnitude<.01f)aim=Vector2.right;
        windup=role=='F'?.85f:role=='B'?1.25f:1.1f;clock=windup;
        Color color=role=='B'?new Color(1f,.35f,.18f):new Color(1f,.7f,.25f);
        if(role=='F')
        {
            Vector3 to=TerrainCollision.Move(transform.position,transform.position+(Vector3)aim*3.6f,enemy.CrowdRadius);
            points.Add(to);tells.Add(CombatTelegraph.WarningCapsule(transform.position,to,.5f,color));
        }
        else if(role=='N'||role=='E'||(role=='B'&&cycle%3==0))
        {
            for(int i=-1;i<=1;i++)
            {Vector3 dir=Quaternion.Euler(0,0,i*22f)*(Vector3)aim;tells.Add(CombatTelegraph.WarningCapsule(transform.position,transform.position+dir*5,.09f,color));}
        }
        else
        {
            points.Add(hero.transform.position);
            if(role=='M'||role=='B')
            {Vector2 side=new Vector2(-aim.y,aim.x);points.Add((Vector2)hero.transform.position+side*3.3f);points.Add((Vector2)hero.transform.position-side*3.3f);}
            float radius=role=='B'?1.45f:1.15f;
            foreach(var point in points)tells.Add(CombatTelegraph.WarningSector(point,Vector2.right,radius,360,color));
        }
    }
    private void Resolve()
    {
        resolvedFrame=Time.frameCount;
        if(role=='F')
        {
            Vector3 to=TerrainCollision.Move(transform.position,points[0],enemy.CrowdRadius);
            if(CombatTelegraph.ContainsCapsule(hero.transform.position,origin,to,.5f))hero.TakeDamage(1);
            transform.position=to;
        }
        else if(role=='N'||role=='E'||(role=='B'&&cycle%3==0))
        {
            for(int i=-1;i<=1;i++)EnemyProjectile.Fire(origin,Quaternion.Euler(0,0,i*22f)*(Vector3)aim,hero,4.8f);
        }
        else foreach(var point in points)
            if(Vector2.Distance(hero.transform.position,point)<=(role=='B'?1.45f:1.15f)){hero.TakeDamage(role=='M'||role=='B'?2:1);break;}
        foreach(var t in tells)if(t!=null)t.Impact();tells.Clear();points.Clear();
        winding=false;cycle++;clock=role=='B'?1.5f:role=='F'?2.2f:2.7f;
    }
    private void Clear(){foreach(var t in tells)if(t!=null)Destroy(t.gameObject);tells.Clear();points.Clear();}
    private void OnDisable(){Clear();winding=false;}
}
