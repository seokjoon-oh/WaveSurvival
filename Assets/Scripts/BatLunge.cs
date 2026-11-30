using UnityEngine;

[RequireComponent(typeof(EnemyChase))]
public class BatLunge : MonoBehaviour {
    [SerializeField] float cruise=3.5f, dashDistance=2.7f;
    Transform hero, body; PlayerHealth health; Vector3 size; Quaternion pose;
    int state; float t; Vector2 aim,start; bool hit;
    EnemyChase enemy;
    public bool CanReceiveSeparation => state == 0;
    public void ScaleCruiseSpeed(float multiplier) { cruise *= Mathf.Max(0.1f, multiplier); }
    void Awake(){ enemy=GetComponent<EnemyChase>(); }
    void Start(){
        var p=GameObject.FindGameObjectWithTag("Player"); if(!p)return;
        hero=p.transform;health=p.GetComponent<PlayerHealth>();body=transform.Find("Visual/Body");
        if(body){size=body.localScale;pose=body.localRotation;} t=Random.Range(0f,.4f);
    }
    void Next(int s){state=s;t=0;}
    void Update(){
        if(!hero || (enemy && !enemy.IsAlive) || (GameManager.Instance && GameManager.Instance.IsGameplayBlocked))return;
        var dt=Time.deltaTime;t+=dt; Vector2 here=transform.position, target=hero.position;
        float tilt=0,stretch=0;
        if(state==0){
            Move(Vector2.MoveTowards(here,target,cruise*dt));
            if(t>.65f && Vector2.Distance(here,target)<3.2f){start=transform.position;aim=(target-start).normalized;if(aim.sqrMagnitude<.01f)aim=Vector2.right;hit=false;Next(1);}
        }else if(state==1){
            tilt=-14;stretch=-.17f;if(t>=.5f)Next(2);
        }else if(state==2){
            Vector2 end=start+aim*dashDistance*Mathf.Clamp01(t/.34f);
            Move(end);end=transform.position;tilt=22;stretch=.2f;
            Vector2 seg=end-here;float k=Mathf.Clamp01(Vector2.Dot(target-here,seg)/Mathf.Max(.000001f,seg.sqrMagnitude));
            Vector2 segPt = here + k * seg;
            bool touched = health != null ? health.OverlapsBody(segPt, 0.12f) : Vector2.Distance(target, segPt) < .36f;
            if(!hit && touched){hit=true;if(health)health.TakeDamage(1);}
            if(t>=.34f)Next(3);
        }else if(t>.7f)Next(0);
        if(body){body.localRotation=pose*Quaternion.Euler(0,0,-aim.x*tilt);body.localScale=Vector3.Scale(size,new Vector3(1+stretch,1-stretch,1));}
    }
    void Move(Vector2 v){transform.position=TerrainCollision.Move(transform.position,new Vector3(v.x,v.y,transform.position.z),enemy!=null?enemy.CrowdRadius:.38f);}
}

