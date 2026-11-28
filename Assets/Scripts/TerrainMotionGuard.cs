using UnityEngine;
[DefaultExecutionOrder(500)]
public class TerrainMotionGuard : MonoBehaviour
{
    private Vector3 previous;
    private EnemyChase enemy;
    private Transform hero;
    private ArenaBoss boss;
    private ExpeditionEnemyMotor expedition;
    private Vector2 waypoint;
    private float routeAt;
    private void Start(){previous=transform.position;enemy=GetComponent<EnemyChase>();boss=GetComponent<ArenaBoss>();expedition=GetComponent<ExpeditionEnemyMotor>();var p=GameObject.FindGameObjectWithTag("Player");if(p!=null)hero=p.transform;}
    private void LateUpdate()
    {
        if(enemy==null||!enemy.IsAlive)return;
        if(GameManager.Instance!=null&&GameManager.Instance.IsGameplayBlocked){previous=transform.position;return;}
        Vector3 intended=transform.position;
        float radius=Mathf.Clamp(enemy.CrowdRadius,.25f,.9f);
        Vector3 resolved=TerrainCollision.Move(previous,intended,radius);
        if(expedition==null && hero!=null&&(enemy.CanReceiveSeparation||(boss!=null&&boss.enabled&&boss.IsApproaching))&&(!TerrainCollision.ClearSegment(previous,hero.position,radius)))
        {
            if(Time.time>=routeAt||Vector2.Distance(previous,waypoint)<.2f)
            {waypoint=TerrainCollision.NextWaypoint(previous,hero.position,radius);routeAt=Time.time+.4f;}
            Vector2 step=Vector2.MoveTowards(previous,waypoint,Mathf.Max(Vector2.Distance(previous,intended), enemy.MoveSpeed*Time.deltaTime));
            resolved=TerrainCollision.Move(previous,new Vector3(step.x,step.y,intended.z),radius);
        }
        transform.position=resolved;previous=resolved;
    }
}

