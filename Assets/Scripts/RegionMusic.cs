using UnityEngine;

[DisallowMultipleComponent]
public sealed class RegionMusic : MonoBehaviour
{
    [SerializeField] private AudioSource legacyMusic;
    [SerializeField,Range(0,1)] private float volume=.30f;
    private readonly AudioSource[] tracks=new AudioSource[2];
    private int region;
    private void Start()
    {
        string[] names={"MossFortress","EmberFortress"};
        for(int i=0;i<2;i++)
        {
            var go=new GameObject("Region Music "+i);go.transform.SetParent(transform,false);
            var source=go.AddComponent<AudioSource>();tracks[i]=source;source.playOnAwake=false;
            source.spatialBlend=0;source.loop=true;source.volume=0;source.clip=Resources.Load<AudioClip>("Expedition/Music/"+names[i]);
            if(source.clip==null)Debug.LogError("Missing region music: "+names[i]);
        }
        if(legacyMusic!=null)legacyMusic.Stop();
        foreach(var source in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
        {
            string label=source.gameObject.name.ToLowerInvariant();
            if(source!=tracks[0]&&source!=tracks[1]&&source.loop&&(label.Contains("music")||label.Contains("bgm")))source.Stop();
        }
    }
    private void Update()
    {
        if(tracks[0]==null)return;
        region=ArenaFloorVisual.Active!=null?ArenaFloorVisual.Active.Region:0;
        var gm=GameManager.Instance;bool ended=gm!=null&&gm.IsGameOver;
        float level=ended?0:volume*(gm!=null&&gm.IsGameplayBlocked?.35f:1f);
        for(int i=0;i<2;i++)
        {
            var source=tracks[i];float target=i==region?level:0;
            if(target>0&&!source.isPlaying&&source.clip!=null)source.Play();
            source.volume=Mathf.MoveTowards(source.volume,target,Time.unscaledDeltaTime*volume/1.8f);
            if(target==0&&source.volume<=0&&source.isPlaying)source.Stop();
        }
    }
}
