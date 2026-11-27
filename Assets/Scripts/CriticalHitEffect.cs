using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Created only by accepted critical damage. Rapid hits on one enemy share one readable caption.
public sealed class CriticalHitEffect : MonoBehaviour
{
    private static readonly Dictionary<int,CriticalHitEffect> active=new Dictionary<int,CriticalHitEffect>();
    private int key,total,tier;
    private float age,lastHit;
    private TMP_Text label;
    private SpriteRenderer ring;
    private LineRenderer[] sparks;
    private Material ink;
    public static void Show(EnemyChase enemy,int damage,int criticalTier)
    {
        if(enemy==null||damage<=0||criticalTier<=0)return;
        int id=enemy.GetInstanceID();
        if(!active.TryGetValue(id,out var effect)||effect==null)
        {
            effect=new GameObject("Critical Hit").AddComponent<CriticalHitEffect>();
            effect.key=id;active[id]=effect;effect.Build();
        }
        bool merge=Time.time-effect.lastHit<.08f;
        effect.total=merge?effect.total+damage:damage;effect.tier=criticalTier;
        effect.age=0;effect.lastHit=Time.time;effect.transform.position=enemy.transform.position;
        effect.label.text=(criticalTier>1?"치명타 "+criticalTier+"단계":"치명타")+"\n"+effect.total;
        effect.Draw();
    }
    private void Build()
    {
        var go=new GameObject("Gold Number");go.transform.SetParent(transform,false);
        label=go.AddComponent<TextMeshPro>();label.font=SurvivorUIFont.Resolve(null);label.fontSize=3.4f;
        label.alignment=TextAlignmentOptions.Center;label.rectTransform.sizeDelta=new Vector2(3f,1.2f);
        label.GetComponent<MeshRenderer>().sortingOrder=50;
        var ringObject=new GameObject("Gold Ring");ringObject.transform.SetParent(transform,false);
        ring=ringObject.AddComponent<SpriteRenderer>();ring.sprite=SurvivorSprites.Ring();ring.sortingOrder=38;
        ink=new Material(Shader.Find("Sprites/Default"));sparks=new LineRenderer[6];
        for(int i=0;i<sparks.Length;i++)
        {
            var spark=new GameObject("Spark");spark.transform.SetParent(transform,false);
            var line=spark.AddComponent<LineRenderer>();sparks[i]=line;line.sharedMaterial=ink;
            line.useWorldSpace=false;line.positionCount=2;line.sortingOrder=39;line.startWidth=.045f;line.endWidth=.012f;
        }
    }
    private void Update()
    {
        var gm=GameManager.Instance;if(gm!=null&&gm.IsGameOver){Destroy(gameObject);return;}
        if(gm!=null&&gm.IsGameplayBlocked)return;
        age+=Time.deltaTime;if(age>.55f){Destroy(gameObject);return;}Draw();
    }
    private void Draw()
    {
        float t=Mathf.Clamp01(age/.55f);Color gold=tier>1?new Color(1,.48f,.12f):new Color(1,.84f,.2f);
        gold.a=1-t;label.color=gold;label.transform.localPosition=Vector3.up*(.8f+t*.7f);
        label.transform.localScale=Vector3.one*(1+.15f*Mathf.Exp(-age*25));
        ring.color=new Color(gold.r,gold.g,gold.b,gold.a*.45f);ring.transform.localScale=Vector3.one*(.45f+t*.7f);
        for(int i=0;i<sparks.Length;i++)
        {
            float a=i*Mathf.PI*2/sparks.Length;Vector3 dir=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
            sparks[i].SetPosition(0,dir*(.15f+t*.5f));sparks[i].SetPosition(1,dir*(.40f+t*.7f));
            sparks[i].startColor=sparks[i].endColor=gold;
        }
    }
    private void OnDestroy(){if(active.TryGetValue(key,out var effect)&&effect==this)active.Remove(key);if(ink!=null)Destroy(ink);}
}
