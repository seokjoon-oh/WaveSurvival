using UnityEngine;
[DisallowMultipleComponent]
public class PlayerHitAudio : MonoBehaviour
{
    [SerializeField] private AudioClip hurtClip;
    private AudioSource source;
    private AudioClip fallback;
    private void Awake()
    {
        source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0f;
        if(hurtClip==null)
        {
            const int rate=22050;int count=(int)(rate*.16f);var samples=new float[count];
            var random=new System.Random(7183);
            for(int i=0;i<count;i++)
            {
                float t=(float)i/rate,decay=Mathf.Exp(-t*28),attack=Mathf.Min(1,t/.004f);
                samples[i]=attack*decay*(.48f*Mathf.Sin(2*Mathf.PI*(200*t-260*t*t))+.15f*((float)random.NextDouble()*2-1));
            }
            fallback=AudioClip.Create("Short player hurt",count,1,rate,false);fallback.SetData(samples,0);hurtClip=fallback;
        }
    }
    public void Play(){if(source!=null&&hurtClip!=null){source.pitch=Random.Range(.96f,1.04f);source.PlayOneShot(hurtClip,.75f);}}
    private void OnDestroy(){if(fallback!=null)Destroy(fallback);}
}
