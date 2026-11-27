using System.Collections.Generic;
using UnityEngine;

// Three states: menu, first region (BattleLoop), second region. Menus never reset a combat track.
[DefaultExecutionOrder(200)]
[DisallowMultipleComponent]
public sealed class RegionMusic : MonoBehaviour
{
    [SerializeField] private AudioSource legacyMusic;
    [SerializeField] private AudioClip stageOneBattle;
    [SerializeField,Range(0,1)] private float volume=.30f;
    private readonly AudioSource[] tracks=new AudioSource[3];
    private readonly List<AudioSource> replaced=new List<AudioSource>();
    private SurvivorFrontEnd frontEnd;
    private PlayerAutoAttack attack;
    public static int SelectTrack(bool titleOpen,bool configured,int region) => titleOpen||!configured?0:region==0?1:2;
    private void Start()
    {
        var p=GameObject.FindGameObjectWithTag("Player");
        if(p!=null){frontEnd=p.GetComponent<SurvivorFrontEnd>();attack=p.GetComponent<PlayerAutoAttack>();}
        AudioClip battle=stageOneBattle;
        var sources=Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
        // Prefer the exact user-named clip, not any arbitrary looping ambience.
        if(battle==null&&legacyMusic!=null)battle=legacyMusic.clip;
        if(battle==null)battle=Resources.Load<AudioClip>("Expedition/Music/BattleLoop");
        if(battle==null)foreach(var source in sources)
            if(source.clip!=null&&source.clip.name=="BattleLoop"){battle=source.clip;break;}
        if(battle==null)foreach(var clip in Resources.FindObjectsOfTypeAll<AudioClip>())if(clip.name=="BattleLoop"){battle=clip;break;}
        if(battle==null)
        {
            battle=Resources.Load<AudioClip>("Expedition/Music/BattleFallback");
            Debug.LogWarning("BattleLoop를 찾지 못해 대체 전투곡을 사용합니다. Tools/WaveSurvival/Prepare BattleLoop Music을 실행하거나 RegionMusic의 Stage One Battle에 연결하세요.");
        }
        AudioClip[] clips={Resources.Load<AudioClip>("Expedition/Music/MossFortress"),battle,Resources.Load<AudioClip>("Expedition/Music/EmberFortress")};
        for(int i=0;i<3;i++)
        {
            var go=new GameObject("Managed Region Music "+i);go.transform.SetParent(transform,false);
            var source=go.AddComponent<AudioSource>();tracks[i]=source;source.playOnAwake=false;
            source.spatialBlend=0;source.loop=true;source.volume=0;source.clip=clips[i];
        }
        foreach(var source in sources)
        {
            string label=source.gameObject.name.ToLowerInvariant();
            bool managed=source==legacyMusic||(source.clip!=null&&source.clip.name=="BattleLoop")||source.loop&&(label.Contains("music")||label.Contains("bgm"));
            if(managed&&source.enabled){source.Stop();source.enabled=false;replaced.Add(source);}
        }
    }
    private void Update()
    {
        if(tracks[0]==null)return;
        int region=ArenaFloorVisual.Active!=null?ArenaFloorVisual.Active.Region:0;
        int selected=SelectTrack(frontEnd!=null&&frontEnd.IsTitleOpen,attack!=null&&attack.IsConfigured,region);
        var gm=GameManager.Instance;bool ended=gm!=null&&gm.IsGameOver;
        bool dim=gm!=null&&(gm.IsPaused||gm.IsChoosingUpgrade);
        float level=ended?0:volume*(dim?.35f:1f);
        for(int i=0;i<3;i++)
        {
            var source=tracks[i];float target=i==selected?level:0;
            if(target>0&&!source.isPlaying&&source.clip!=null)source.Play();
            source.volume=Mathf.MoveTowards(source.volume,target,Time.unscaledDeltaTime*volume/1.2f);
            if(target==0&&source.volume<=0&&source.isPlaying)source.Stop();
        }
    }
    private void OnDestroy(){foreach(var source in replaced)if(source!=null)source.enabled=true;}
}
