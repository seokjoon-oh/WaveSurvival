using System.Collections.Generic;
using UnityEngine;
[RequireComponent(typeof(AudioSource))]
public class GateFeedback : MonoBehaviour {
    public AudioClip deathSound;
    static GateFeedback instance;
    struct Pop { public Vector3 pos; public float born; public Color col; public string text; }
    readonly List<Pop> pops=new List<Pop>(64);
    AudioSource audioOut; Camera cam; float nextSound;
    void Awake(){instance=this;cam=Camera.main;audioOut=GetComponent<AudioSource>();audioOut.playOnAwake=false;audioOut.spatialBlend=0;}
    void OnDestroy(){if(instance==this)instance=null;}
    public static void Hurt(Vector3 at,int n){if(n>0 && instance)instance.Add(at,"-"+n,new Color(1,.29f,.3f));}
    public static void Hit(Vector3 at,int n){if(n>0 && instance)instance.Add(at,n.ToString(),Color.white);}
    public static void Kill(Vector3 at,int gold){
        if(!instance)return;
        if(gold>0)instance.Add(at+Vector3.up*.32f,"+"+gold+" G",new Color(1,.8f,.23f));
        if(instance.deathSound && Time.unscaledTime>=instance.nextSound){instance.audioOut.pitch=Random.Range(.91f,1.09f);instance.audioOut.PlayOneShot(instance.deathSound,.5f);instance.nextSound=Time.unscaledTime+.055f;}
    }
    void Add(Vector3 p,string s,Color c){if(pops.Count>=64)pops.RemoveAt(0);pops.Add(new Pop{pos=p+Vector3.up*.4f,born=Time.unscaledTime,text=s,col=c});}
    void Update(){for(int i=pops.Count-1;i>=0;i--)if(Time.unscaledTime-pops[i].born>.8f)pops.RemoveAt(i);}
    void OnGUI(){if(!cam || Event.current.type!=EventType.Repaint)return;
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,fontSize=Mathf.Clamp(Mathf.RoundToInt(Screen.height*.033f),16,48)};
        foreach(var p in pops){float a=(Time.unscaledTime-p.born)/.8f;Vector3 pt=cam.WorldToScreenPoint(p.pos+Vector3.up*a*.75f);if(pt.z<=0)continue;
        var r=new Rect(pt.x-85,Screen.height-pt.y-26,170,52);Color c=p.col;c.a=Mathf.Clamp01((1-a)*4);
        style.normal.textColor=new Color(0,0,0,c.a);GUI.Label(new Rect(r.x+2,r.y+2,r.width,r.height),p.text,style);
        style.normal.textColor=c;GUI.Label(r,p.text,style);}}
}
