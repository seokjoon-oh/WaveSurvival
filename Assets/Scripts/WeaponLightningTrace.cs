using UnityEngine;

public sealed class WeaponLightningTrace : MonoBehaviour
{
    private static Material material;
    private LineRenderer line;
    private float age;
    public static void Show(Vector3 from,Vector3 to)
    {
        var trace=new GameObject("Chain Lightning").AddComponent<WeaponLightningTrace>();
        trace.line=trace.gameObject.AddComponent<LineRenderer>();
        if(material==null)material=new Material(Shader.Find("Sprites/Default"));
        var l=trace.line;l.sharedMaterial=material;l.useWorldSpace=true;l.positionCount=5;
        l.startWidth=.07f;l.endWidth=.025f;l.sortingOrder=24;
        Vector3 side=Vector3.Cross((to-from).normalized,Vector3.forward)*.12f;
        for(int i=0;i<5;i++)l.SetPosition(i,Vector3.Lerp(from,to,i/4f)+(i==0||i==4?Vector3.zero:side*(i%2==0?-1:1)));
    }
    private void Update()
    {
        if(GameManager.Instance!=null && GameManager.Instance.IsGameplayBlocked)return;
        age+=Time.deltaTime;float alpha=Mathf.Clamp01(1-age/.18f);
        line.startColor=new Color(.65f,.9f,1,alpha);line.endColor=new Color(.3f,.6f,1,alpha);
        if(age>=.18f)Destroy(gameObject);
    }
}
