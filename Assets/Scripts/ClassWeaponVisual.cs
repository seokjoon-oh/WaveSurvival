using UnityEngine;

// Unarmed body plus exactly one separately rotating representative weapon.
[DisallowMultipleComponent]
public class ClassWeaponVisual : MonoBehaviour
{
    [SerializeField] private SpriteRenderer bodyRenderer;
    private SpriteRenderer held;
    private SpriteRenderer transcendentAura;
    private SpriteRenderer silhouetteOutline;
    private SurvivorClassKind activeHeroKind;
    private int currentDir8 = 1; // 0=S, 1=SE, 2=E, 3=NE, 4=N, 5=NW, 6=W, 7=SW
    private float animTimer;
    private PlayerAutoAttack attack;
    private PlayerFacing facing;
    private Vector3 restPosition, restScale, previousPosition, shadowBaseScale;
    private Transform groundShadow;
    private float recoil, walkPhase, dustCooldown;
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
        var hp = GetComponent<PlayerHealth>();
        if (hp != null) hp.ConfigureHitbox(selected);
        attack=GetComponent<PlayerAutoAttack>();
        facing=GetComponent<PlayerFacing>();
        if(facing==null)facing=gameObject.AddComponent<PlayerFacing>();
        if(held==null)
        {
            var go=new GameObject("Representative Held Weapon");go.transform.SetParent(transform,false);
            held=go.AddComponent<SpriteRenderer>();held.sortingOrder=17;
            if(bodyRenderer!=null)held.sortingLayerID=bodyRenderer.sortingLayerID;
        }
        var oldHb = transform.Find("Hitbox Ring");
        if (oldHb != null) Destroy(oldHb.gameObject);
        var oldInd = transform.Find("Hitbox Indicator");
        if (oldInd != null) Destroy(oldInd.gameObject);
        if (silhouetteOutline == null && bodyRenderer != null)
        {
            var ol = new GameObject("Silhouette Outline");
            ol.transform.SetParent(bodyRenderer.transform, false);
            ol.transform.localPosition = Vector3.zero;
            ol.transform.localRotation = Quaternion.identity;
            ol.transform.localScale = Vector3.one;
            silhouetteOutline = ol.AddComponent<SpriteRenderer>();
            silhouetteOutline.sortingLayerID = bodyRenderer.sortingLayerID;
            silhouetteOutline.sortingOrder = bodyRenderer.sortingOrder - 1;
            silhouetteOutline.color = new Color(0.35f, 0.95f, 1f, 0.88f);
        }
        if (silhouetteOutline != null)
        {
            silhouetteOutline.enabled = CombatFeedbackFX.ShowHitbox;
            silhouetteOutline.sprite = ExpeditionArt.HeroOutlineFrame(selected, 1, false, 0);
        }
        if (transcendentAura == null)
        {
            var au = new GameObject("Transcendent Aura");
            au.transform.SetParent(transform, false);
            au.transform.localScale = Vector3.one * 1.48f;
            transcendentAura = au.AddComponent<SpriteRenderer>();
            transcendentAura.sprite = SurvivorSprites.Ring();
            transcendentAura.color = new Color(1f, 0.84f, 0.28f, 0.55f);
            transcendentAura.sortingOrder = 13;
            transcendentAura.enabled = false;
        }
        held.enabled=true; displayed=null;configured=true;
        activeHeroKind = selected;
        currentDir8 = 1;
        animTimer = 0f;
        if (bodyRenderer != null)
        {
            restPosition = bodyRenderer.transform.localPosition;
            restScale = bodyRenderer.transform.localScale;
            bodyRenderer.flipX = false;
        }
        groundShadow = DynamicMotionFX.AttachShadow(transform, 0.92f, 0.34f, -0.58f, 11);
        if (groundShadow != null) shadowBaseScale = groundShadow.localScale;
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
        if (silhouetteOutline != null) silhouetteOutline.enabled = CombatFeedbackFX.ShowHitbox;
        var w = attack.WeaponAt(attack.RepresentativeSlot);
        bool showFloating = w != null && (w.Evolved || activeHeroKind == SurvivorClassKind.Gunner);
        held.enabled = showFloating;
        if (transcendentAura != null)
        {
            bool hasTrans = attack.HasAnyTranscendent || attack.IsBasicMasteryAwakened;
            transcendentAura.enabled = hasTrans;
            if (hasTrans)
            {
                float p = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
                transcendentAura.transform.Rotate(0f, 0f, 90f * Time.deltaTime);
                transcendentAura.transform.localScale = Vector3.one * (1.42f + p * 0.14f);
                transcendentAura.color = new Color(1f, 0.84f, 0.28f, 0.42f + p * 0.25f);
            }
        }
        if (!showFloating) { displayed = null; return; }
        var targetHeld = w.DisplaySprite;
        if (displayed != w || held.sprite != targetHeld)
        {
            displayed = w;
            held.sprite = targetHeld;
        }
        // Display size stays readable while actual attack size grows without an upgrade cap.
        if (w.Transcendent)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
            held.color = Color.Lerp(new Color(1f, 0.94f, 0.72f), Color.white, pulse);
        }
        else if (w.Evolved)
            held.color = Color.white;
        else
            held.color = w.Definition.Tint;
        if (transcendentAura != null)
        {
            bool hasTrans = attack.HasAnyTranscendent || attack.IsBasicMasteryAwakened;
            transcendentAura.enabled = hasTrans;
            if (hasTrans)
            {
                float p = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
                transcendentAura.transform.Rotate(0f, 0f, 90f * Time.deltaTime);
                transcendentAura.transform.localScale = Vector3.one * (1.42f + p * 0.14f);
                transcendentAura.color = new Color(1f, 0.84f, 0.28f, 0.42f + p * 0.25f);
            }
        }
    }
    private static Vector2 GlovePoint(SurvivorClassKind kind)
    {
        if(kind==SurvivorClassKind.Archer)return new Vector2(.68f,.45f);
        if(kind==SurvivorClassKind.Mage)return new Vector2(.66f,.47f);
        if(kind==SurvivorClassKind.Knight)return new Vector2(.635f,.495f);
        return new Vector2(.68f,.485f);
    }
    private static Vector3 SpritePoint(SpriteRenderer renderer,Vector2 point)
    {
        var sprite=renderer.sprite;
        Vector3 local=new Vector3((point.x*sprite.rect.width-sprite.pivot.x)/sprite.pixelsPerUnit,
            (point.y*sprite.rect.height-sprite.pivot.y)/sprite.pixelsPerUnit,0);
        if(renderer.flipX)local.x=-local.x;
        if(renderer.flipY)local.y=-local.y;
        return local;
    }
    private void LateUpdate()
    {
        if(!configured||bodyRenderer==null)return;
        RefreshHeld();
        var gm=GameManager.Instance;
        bool blocked=gm!=null && gm.IsGameplayBlocked;
        if(blocked)previousPosition=transform.position;
        Vector2 aim = facing.Direction;
        Vector3 moveDelta = transform.position - previousPosition;
        bool moving = moveDelta.sqrMagnitude > 0.000001f;
        previousPosition = transform.position;

        // Pick exact 1 of 8 facing directions from movement (or aim when standing still).
        Vector2 dirVec = moving ? new Vector2(moveDelta.x, moveDelta.y) : aim;
        if (dirVec.sqrMagnitude > 0.0001f)
        {
            float deg = Mathf.Atan2(dirVec.y, dirVec.x) * Mathf.Rad2Deg;
            float shifted = Mathf.Repeat(deg + 90f + 22.5f, 360f);
            currentDir8 = Mathf.FloorToInt(shifted / 45f) % 8;
        }

        if (!blocked)
        {
            animTimer += Time.deltaTime * (moving ? 12.5f : 5.5f);
            recoil = Mathf.Max(0, recoil - Time.deltaTime);
        }

        bodyRenderer.flipX = false;
        int frameIdx = Mathf.FloorToInt(animTimer);
        var heroSp = ExpeditionArt.HeroFrame(activeHeroKind, currentDir8, moving, frameIdx);
        if (heroSp != null && bodyRenderer.sprite != heroSp) bodyRenderer.sprite = heroSp;
        if (silhouetteOutline != null && silhouetteOutline.enabled)
        {
            var olSp = ExpeditionArt.HeroOutlineFrame(activeHeroKind, currentDir8, moving, frameIdx);
            if (olSp != null && silhouetteOutline.sprite != olSp) silhouetteOutline.sprite = olSp;
        }

        if (bodyRenderer.transform != transform)
        {
            bodyRenderer.transform.localPosition = restPosition - (Vector3)recoilDirection * (recoil / .12f) * .03f;
            bodyRenderer.transform.localRotation = Quaternion.identity;
            if (restScale.sqrMagnitude > 0.0001f) bodyRenderer.transform.localScale = restScale;
        }
        if (groundShadow != null && shadowBaseScale.sqrMagnitude > 0.0001f)
            groundShadow.localScale = shadowBaseScale;

        if (held == null || displayed == null) return;
        bool left = aim.x < -0.05f;
        Vector3 hand = bodyRenderer.transform.position + new Vector3(left ? -0.34f : 0.34f, -0.05f, 0f);
        held.transform.position = hand + (Vector3)aim * (0.24f - recoil / .12f * .055f);
        Vector3 scale=transform.lossyScale;
        float size=displayed.Kind==SurvivorClassKind.Gunner?.72f:.90f;
        held.transform.localScale=new Vector3(size/Mathf.Max(.001f,Mathf.Abs(scale.x)),size/Mathf.Max(.001f,Mathf.Abs(scale.y)),1);
        // Bow's firing axis is perpendicular to the bow's long axis.
        float spriteAngle=displayed.Definition.SpriteAngle;
        held.flipY=left;
        held.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg-(left?-spriteAngle:spriteAngle));
        if(displayed.Definition.AlignGrip &&
            held.sprite!=null && bodyRenderer.sprite!=null)
        {
            Vector3 glove=bodyRenderer.transform.TransformPoint(SpritePoint(bodyRenderer,GlovePoint(attack.CurrentClass)));
            Vector3 gripOffset=held.transform.TransformVector(SpritePoint(held,displayed.Definition.Grip));
            // Recompute after rotation/scale/mirroring. Body recoil and bob already move the glove.
            held.transform.position=glove-gripOffset;
        }
        held.sortingOrder=aim.y>.35f?14:17;
    }
}

