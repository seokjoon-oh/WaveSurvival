using UnityEngine;

// Unarmed body plus exactly one separately rotating representative weapon.
[DisallowMultipleComponent]
public class ClassWeaponVisual : MonoBehaviour
{
    [SerializeField] private SpriteRenderer bodyRenderer;
    private SpriteRenderer held;
    private PlayerAutoAttack attack;
    private PlayerFacing facing;
    private Vector3 restPosition,previousPosition;
    private float recoil,walkPhase;
    private Vector2 recoilDirection;
    private bool configured;
    private EquippedWeapon displayed;
    public void Configure(SurvivorClassKind selected)
    {
        if(bodyRenderer==null)
        {
            var body=transform.Find("Visual/Body");
            bodyRenderer=body!=null?body.GetComponent<SpriteRenderer>():GetComponent<SpriteRenderer>();
        }
        ExpeditionArt.Player(transform,selected);
        attack=GetComponent<PlayerAutoAttack>();
        facing=GetComponent<PlayerFacing>();
        if(facing==null)facing=gameObject.AddComponent<PlayerFacing>();
        if(held==null)
        {
            var go=new GameObject("Representative Held Weapon");go.transform.SetParent(transform,false);
            held=go.AddComponent<SpriteRenderer>();held.sortingOrder=17;
            if(bodyRenderer!=null)held.sortingLayerID=bodyRenderer.sortingLayerID;
        }
        held.enabled=true; displayed=null;configured=true;
        if(bodyRenderer!=null)restPosition=bodyRenderer.transform.localPosition;
        previousPosition=transform.position;RefreshHeld();
    }
    public void SetSlot(int index,int choice,int style,float size) { RefreshHeld(); }
    public void SetSlot(int index,SurvivorClassKind kind,int choice,int style,float size) { RefreshHeld(); }
    public void SetBuild(int choice) { RefreshHeld(); }
    public void SetSwordStyle(int style) { RefreshHeld(); }
    public void SetSize(float size) { RefreshHeld(); }
    public void Fire(Vector2 direction){FireSlot(0,direction);}
    public void FireSlot(int index,Vector2 direction)
    {
        if(!configured||attack==null||index!=attack.RepresentativeSlot)return;
        facing.SetAttack(direction);recoil=.12f;recoilDirection=direction.normalized;
    }
    private void RefreshHeld()
    {
        if(!configured||attack==null||held==null)return;
        var w=attack.WeaponAt(attack.RepresentativeSlot);
        held.enabled=w!=null;
        if(w==null)return;
        if(displayed!=w)
        {
            displayed=w;
            held.sprite=ExpeditionArt.Cell("WeaponAtlas",4,4,w.Choice,(int)w.Kind,1f);
        }
        // Display size stays readable while actual attack size grows without an upgrade cap.
        held.color=w.Evolved?new Color(.7f,1f,1f):Color.white;
    }
    private void LateUpdate()
    {
        if(!configured||bodyRenderer==null)return;
        RefreshHeld();
        var gm=GameManager.Instance;
        if(gm!=null && gm.IsGameplayBlocked){previousPosition=transform.position;return;}
        Vector2 aim=facing.Direction;
        if(Mathf.Abs(aim.x)>.05f)bodyRenderer.flipX=aim.x<0;
        bool moving=(transform.position-previousPosition).sqrMagnitude>.000001f;
        previousPosition=transform.position;
        if(moving)walkPhase+=Time.deltaTime*13f;
        recoil=Mathf.Max(0,recoil-Time.deltaTime);
        Vector3 bob=Vector3.up*(moving?Mathf.Abs(Mathf.Sin(walkPhase))*.045f:0f);
        if(bodyRenderer.transform!=transform)
            bodyRenderer.transform.localPosition=restPosition+bob-(Vector3)recoilDirection*(recoil/.12f)*.035f;
        if(held==null||displayed==null)return;
        bool left=bodyRenderer.flipX;
        Vector3 hand=bodyRenderer.transform.position+new Vector3(left?-.29f:.29f,-.035f,0);
        held.transform.position=hand+(Vector3)aim*(.20f-recoil/.12f*.055f);
        Vector3 scale=transform.lossyScale;
        float size=displayed.Kind==SurvivorClassKind.Gunner?.72f:.90f;
        held.transform.localScale=new Vector3(size/Mathf.Max(.001f,Mathf.Abs(scale.x)),size/Mathf.Max(.001f,Mathf.Abs(scale.y)),1);
        // Bow's firing axis is perpendicular to the bow's long axis.
        float spriteAngle=displayed.Kind==SurvivorClassKind.Archer && displayed.Choice!=3?-35f:
            displayed.Kind==SurvivorClassKind.Gunner?(displayed.Choice==0?30f:displayed.Choice==3?32f:42f):45f;
        held.flipY=left;
        held.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg-(left?-spriteAngle:spriteAngle));
        held.sortingOrder=aim.y>.35f?14:17;
    }
}
