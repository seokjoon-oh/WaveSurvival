using UnityEngine;

// Equipment is shown in the HUD. The hero atlas already includes a held weapon;
// rendering four additional weapon sprites over that body obscures hit feedback.
[DisallowMultipleComponent]
public class ClassWeaponVisual : MonoBehaviour
{
    [SerializeField] private SpriteRenderer bodyRenderer;
    private bool configured;
    public void Configure(SurvivorClassKind selected)
    {
        if(bodyRenderer==null)
        {
            var body=transform.Find("Visual/Body");
            bodyRenderer=body!=null?body.GetComponent<SpriteRenderer>():GetComponent<SpriteRenderer>();
        }
        ExpeditionArt.Player(transform,selected);configured=true;
    }
    // Retained for scene/prefab and combat-code compatibility. No stacked weapon art.
    public void SetSlot(int index,int choice,int style,float size) { }
    public void SetSlot(int index,SurvivorClassKind kind,int choice,int style,float size) { }
    public void SetBuild(int choice) { }
    public void SetSwordStyle(int style) { }
    public void SetSize(float size) { }
    public void Fire(Vector2 direction){FireSlot(0,direction);}
    public void FireSlot(int index,Vector2 direction)
    {
        // Only the primary weapon changes facing; simultaneous secondary attacks do not jitter the hero.
        if(configured&&index==0&&bodyRenderer!=null&&Mathf.Abs(direction.x)>.1f)bodyRenderer.flipX=direction.x<0;
    }
}
