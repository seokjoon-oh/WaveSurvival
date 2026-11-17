using UnityEngine;
using UnityEngine.SceneManagement;
[RequireComponent(typeof(AudioSource))]
public class GateOpening : MonoBehaviour {
    public Texture2D storyboard;
    public Font koreanFont;
    public AudioClip openingMusic;
    public string gameScene = "SampleScene";
    const float Beat=5f;
    float t; bool leaving; AudioSource music;
    readonly string[] titles={"검은 성문","마지막 수호기사","균열의 문지기"};
    readonly string[] captions={"검은 성문이 열리자,\n성채의 수호자들이 적으로 돌아섰다.","모두가 떠난 성채에 기사 하나가 남았다.\n그의 손끝에서 오래된 포탑이 다시 빛났다.","성문 앞에서 문지기가 눈을 떴다.\n기사는 마지막 방어선을 향해 걸었다."};
    void Start(){Time.timeScale=1; music=GetComponent<AudioSource>();music.playOnAwake=false;music.loop=false;music.spatialBlend=0;music.clip=openingMusic;if(openingMusic)music.Play();}
    void Update(){t+=Time.unscaledDeltaTime;if(music)music.volume=.7f*Mathf.Clamp01((Beat*3-t)/1.2f);if(t>=Beat*3 || Input.GetKeyDown(KeyCode.Space)) Go();}
    void Go(){if(leaving)return;leaving=true;if(!Application.CanStreamedLevelBeLoaded(gameScene)){Debug.LogError("Opening: Add "+gameScene+" to the build scene list.");return;}SceneManager.LoadScene(gameScene);}
    void Box(Rect r,Color c){GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);}
    void Label(Rect r,string s,int size,Color color){var style=new GUIStyle(GUI.skin.label){fontSize=size,font=koreanFont,alignment=TextAnchor.MiddleLeft};style.normal.textColor=color;GUI.color=Color.white;GUI.Label(r,s,style);}
    void OnGUI(){
        int i=Mathf.Clamp((int)(t/Beat),0,2);float x=Mathf.Clamp01((t-i*Beat)/Beat);
        var matrix=GUI.matrix;var col=GUI.color;
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        Box(new Rect(0,0,Screen.width,Screen.height),Color.black);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,new Vector3(scale,scale,1));
        Box(new Rect(0,0,1280,720),new Color(.035f,.06f,.09f));
        float zoom=1-.055f*x;
        GUI.color=Color.white;
        if(storyboard)GUI.DrawTextureWithTexCoords(new Rect(0,0,720,720),storyboard,new Rect((i+(1-zoom)/2)/3f,(1-zoom)/2,zoom/3f,zoom));
        Color gold=new Color(1,.77f,.33f);
        Box(new Rect(758,192,54,3),gold);
        Label(new Rect(758,125,500,55),"WAVE SURVIVAL    /    PROLOGUE   0"+(i+1),20,gold);
        Label(new Rect(754,218,515,94),titles[i],52,Color.white);
        Label(new Rect(758,333,520,145),captions[i],25,new Color(.82f,.87f,.91f));
        for(int j=0;j<3;j++)Box(new Rect(758+j*62,573,52,4),j<=i?gold:Color.gray);
        float fade=Mathf.Clamp01(Mathf.Min(x,1-x)*9);
        Box(new Rect(0,0,1280,720),new Color(0,0,0,1-fade));
        Label(new Rect(1000,640,270,50),"SPACE  /  건너뛰기",19,Color.white);
        GUI.matrix=matrix;GUI.color=col;
    }
}
