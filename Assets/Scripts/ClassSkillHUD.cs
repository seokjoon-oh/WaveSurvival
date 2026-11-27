using UnityEngine;

// The gauge now lives in ExpeditionHUD. Retain only the active-skill world cue.
[DisallowMultipleComponent]
public class ClassSkillHUD : MonoBehaviour
{
    private ClassSkillController skill;
    private SpriteRenderer aura;
    private void Start()
    {
        skill=GetComponent<ClassSkillController>();
        var obj=new GameObject("Active Skill Aura");obj.transform.SetParent(transform,false);obj.transform.localScale=Vector3.one*1.5f;
        aura=obj.AddComponent<SpriteRenderer>();aura.sprite=SurvivorSprites.Ring();aura.sortingOrder=3;aura.color=new Color(.45f,.75f,1f,.35f);aura.enabled=false;
    }
    private void LateUpdate()
    {
        if(aura!=null)aura.enabled=skill!=null&&skill.IsUsingSkill&&GameManager.Instance!=null&&!GameManager.Instance.IsGameplayBlocked;
    }
    private void OnDisable(){if(aura!=null)aura.enabled=false;}
    private void OnDestroy(){if(aura!=null)Destroy(aura.gameObject);}
}
