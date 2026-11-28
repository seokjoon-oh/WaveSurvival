using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class GateFeedback : MonoBehaviour
{
    public AudioClip deathSound;
    private static GateFeedback instance;
    private struct Pop { public Vector3 pos; public float born; public Color col; public string text; public bool hurt; public float emphasis; }
    private readonly List<Pop> pops = new List<Pop>(64);
    private AudioSource audioOut;
    private Camera cam;
    private float nextSound;
    private GUIStyle hitStyle, hurtStyle;
    private static readonly Vector2[] OutlineOffsets = {
        new Vector2(-1,-1),new Vector2(-1,1),new Vector2(1,-1),new Vector2(1,1)
    };
    private void Awake()
    {
        instance = this; cam = Camera.main; audioOut = GetComponent<AudioSource>();
        audioOut.playOnAwake = false; audioOut.spatialBlend = 0;
    }
    private void OnDestroy() { if (instance == this) instance = null; }
    public static void Hurt(Vector3 at, int n)
    { if (n > 0 && instance) instance.Add(at,"-"+n,new Color(1f,.48f,.55f),true); }
    public static void Hit(Vector3 at, int n, DamageVisualKind kind=DamageVisualKind.Normal)
    {
        if(n<=0 || !instance)return;
        var color=kind==DamageVisualKind.Poison?new Color(.55f,1,.4f):kind==DamageVisualKind.Skill?new Color(1,.6f,.25f):
            kind==DamageVisualKind.Heavy?new Color(1,.87f,.45f):Color.white;
        float emphasis=kind==DamageVisualKind.Poison?.8f:kind==DamageVisualKind.Skill?1.3f:kind==DamageVisualKind.Heavy?1.15f:1f;
        instance.Add(at,CombatNumbers.Format(n),color,false,emphasis);
    }
    public static void Kill(Vector3 at, int gold)
    {
        if (!instance) return;
        if (gold > 0) instance.Add(at+Vector3.up*.32f,"+"+gold+" G",new Color(1f,.8f,.23f),false);
        if (instance.deathSound && Time.unscaledTime >= instance.nextSound)
        {
            instance.audioOut.pitch = Random.Range(.91f,1.09f);
            instance.audioOut.PlayOneShot(instance.deathSound,.5f);
            instance.nextSound = Time.unscaledTime+.055f;
        }
    }
    private void Add(Vector3 at, string text, Color color, bool hurt,float emphasis=1f)
    {
        if (pops.Count >= 64)
        {
            int expendable = pops.FindIndex(pop => !pop.hurt);
            pops.RemoveAt(expendable >= 0 ? expendable : 0);
        }
        pops.Add(new Pop { pos = at + Vector3.up*(hurt ? .85f : .4f)+Vector3.right*(hurt?0:((pops.Count%5)-2)*.10f), born = Time.time, text = text, col = color, hurt = hurt, emphasis=emphasis });
    }
    private void Update()
    {
        for (int i = pops.Count - 1; i >= 0; i--)
            if (Time.time-pops[i].born > (pops[i].hurt ? 1f : .8f)) pops.RemoveAt(i);
    }
    private void OnGUI()
    {
        if (cam == null) cam = Camera.main;
        if (!cam || Event.current.type != EventType.Repaint) return;
        var gm = GameManager.Instance;
        if (gm != null && (gm.IsChoosingClass || gm.IsChoosingUpgrade || gm.IsPaused || gm.IsGameOver)) return;
        if (hitStyle == null)
        {
            hitStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            hurtStyle = new GUIStyle(hitStyle);
        }
        int size = Mathf.Clamp(Mathf.RoundToInt(Screen.height*.033f),16,48);
        hitStyle.fontSize = size; hurtStyle.fontSize = Mathf.RoundToInt(size*1.25f);
        // Player damage is drawn after enemy numbers so it stays readable during a crowd hit.
        for (int pass = 0; pass < 2; pass++) foreach (var pop in pops)
        {
            if (pop.hurt != (pass == 1)) continue;
            float age = Mathf.Clamp01((Time.time-pop.born)/(pop.hurt ? 1f : .8f));
            Vector3 point = cam.WorldToScreenPoint(pop.pos + Vector3.up*age*.75f);
            if (point.z <= 0) continue;
            var rect = new Rect(point.x-130,Screen.height-point.y-40,260,80);
            Color color = pop.col; color.a = Mathf.Clamp01((1f-age)*4f);
            var style = pop.hurt ? hurtStyle : hitStyle;
            style.fontSize=Mathf.RoundToInt(size*(pop.hurt?1.25f:pop.emphasis)*(1f+.18f*Mathf.Max(0,1-age*6f)));
            style.normal.textColor = new Color(0,0,0,color.a);
            float thickness = Mathf.Max(1f,size*.065f);
            foreach (var offset in OutlineOffsets)
                GUI.Label(new Rect(rect.x+offset.x*thickness,rect.y+offset.y*thickness,rect.width,rect.height),pop.text,style);
            style.normal.textColor = color; GUI.Label(rect,pop.text,style);
        }
    }
}
