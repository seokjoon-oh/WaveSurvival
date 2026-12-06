using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The same four fixed horizontal slots in ESC and the level-up screen.
public sealed class WeaponStatsGrid
{
    private PlayerAutoAttack currentAttack;
    private TMP_Text selectionHeading;
    private Image automaticImage;
    private readonly Button[] selectors=new Button[PlayerAutoAttack.MaxWeapons];
    private readonly TMP_Text[] names=new TMP_Text[PlayerAutoAttack.MaxWeapons];
    private readonly TMP_Text[] details=new TMP_Text[PlayerAutoAttack.MaxWeapons];
    private readonly Image[] icons=new Image[PlayerAutoAttack.MaxWeapons];
    private readonly Image[] accents=new Image[PlayerAutoAttack.MaxWeapons];
    private readonly EquippedWeapon[] shown=new EquippedWeapon[PlayerAutoAttack.MaxWeapons];
    private readonly string[] oldNames=new string[PlayerAutoAttack.MaxWeapons];
    private readonly string[] oldDetails=new string[PlayerAutoAttack.MaxWeapons];
    public WeaponStatsGrid(Transform parent,TMP_FontAsset font,Vector2 min,Vector2 max)
    {
        var area=Rect("Four Weapon Stats",parent,min,max);
        selectionHeading=Text("Heading",area,font,new Vector2(0,.89f),new Vector2(.79f,1),16);
        var autoRect=Rect("Automatic Display",area,new Vector2(.81f,.88f),Vector2.one);
        automaticImage=autoRect.gameObject.AddComponent<Image>();SurvivorUITheme.ApplyButton(automaticImage,SurvivorUITheme.ButtonIron);
        var autoButton=autoRect.gameObject.AddComponent<Button>();autoButton.targetGraphic=automaticImage;
        var nav=autoButton.navigation;nav.mode=UnityEngine.UI.Navigation.Mode.None;autoButton.navigation=nav;
        autoButton.gameObject.SetActive(false);
        var autoLabel=Text("Label",autoRect,font,Vector2.zero,Vector2.one,16);autoLabel.text="자동 선택";autoLabel.alignment=TextAlignmentOptions.Center;
        for(int i=0;i<PlayerAutoAttack.MaxWeapons;i++)
        {
            float left=i*.253f;
            var card=Rect("Weapon Slot "+(i+1),area,new Vector2(left,0),new Vector2(left+.241f,.86f));
            var background=card.gameObject.AddComponent<Image>();SurvivorUITheme.ApplyPanel(background,SurvivorUITheme.StonePanel);background.raycastTarget=true;
            selectors[i]=card.gameObject.AddComponent<Button>();selectors[i].targetGraphic=background;
            var navigation=selectors[i].navigation;navigation.mode=Navigation.Mode.None;selectors[i].navigation=navigation;
            int index=i;selectors[i].onClick.AddListener(()=>
            {});
            accents[i]=Rect("Accent",card,new Vector2(0,.985f),Vector2.one).gameObject.AddComponent<Image>();
            accents[i].raycastTarget=false;
            icons[i]=Rect("Icon",card,new Vector2(.06f,.74f),new Vector2(.28f,.96f)).gameObject.AddComponent<Image>();
            icons[i].preserveAspect=true;icons[i].raycastTarget=false;
            names[i]=Text("Name",card,font,new Vector2(.32f,.73f),new Vector2(.96f,.96f),18);
            details[i]=Text("Stats",card,font,new Vector2(.07f,.035f),new Vector2(.95f,.71f),17);
        }
    }
    public void Refresh(PlayerAutoAttack attack)
    {
        currentAttack=attack;
        if(attack!=null && attack.CurrentClass==SurvivorClassKind.Monk && MonkMartialArts.Active!=null)
        {
            var m=MonkMartialArts.Active;
            selectionHeading.text=m.IsAwakened?"<color=#FF6E52><b>★★★ 극의 개방 완료! (금염 파멸격 해금)</b></color>":$"무투가 고정 무술 4종 · 극의 개방 진행 {m.MaxedArtCount} / 4 (모두 Lv.{MonkMartialArts.MaxArtLevel})";
            automaticImage.color=SurvivorUITheme.ButtonIron;
            string[] descs={"전방 고속 연속 찌르기","넓은 회전 발차기 · 넉백","전방 관통 기공 파동","적 처치 시 투기 폭발·회복"};
            for(int i=0;i<PlayerAutoAttack.MaxWeapons;i++)
            {
                var art=(MonkArtKind)i; int lv=m.LevelOf(art); bool maxed=lv>=MonkMartialArts.MaxArtLevel;
                selectors[i].interactable=false;
                accents[i].color=m.IsAwakened?new Color(1f,.28f,.16f):maxed?new Color(1f,.78f,.24f):lv>0?new Color(.95f,.56f,.18f):new Color(.23f,.26f,.30f);
                icons[i].enabled=true; icons[i].sprite=MonkVisualFX.ArtIcon(art); icons[i].color=lv<=0?new Color(.45f,.45f,.48f,.55f):Color.white; shown[i]=null;
                string lvTag=lv<=0?"<color=#8C96A0>미해금</color>":maxed?"<color=#FFD27D>Lv.12 MAX ★</color>":$"Lv.{lv} / {MonkMartialArts.MaxArtLevel}";
                string mTitle=m.NameOf(art)+"\n<size=85%>"+lvTag+"</size>";
                string mBody=lv<=0?"<color=#9AA6B2>레벨업으로 해금</color>\n"+descs[i]:descs[i]+(i==3?$"\n처치 {m.KillProgress} / {m.CurrentKillsRequired} (쿨 {MonkMartialArts.HealCooldownFor(lv):0}초)":"");
                if(oldNames[i]!=mTitle){names[i].text=mTitle;oldNames[i]=mTitle;}
                if(oldDetails[i]!=mBody){details[i].text=mBody;oldDetails[i]=mBody;}
            }
            return;
        }
        bool automatic=attack!=null && attack.IsRepresentativeAutomatic;
        selectionHeading.text="장착 무기 현황 · 총 4칸 (최고 등급 무기 자동 표시)";
        automaticImage.color=automatic?SurvivorUITheme.ButtonGold:SurvivorUITheme.ButtonIron;
        var pas=PassiveWeaponSystem.Active;
        for(int i=0;i<PlayerAutoAttack.MaxWeapons;i++)
        {
            var w=attack!=null?attack.WeaponAt(i):null;
            if(i==3 && w==null && pas!=null && pas.HasPassive)
            {
                selectors[i].interactable=false;
                accents[i].color=new Color(.52f,.38f,.78f);
                icons[i].enabled=true;
                icons[i].color=PassiveWeaponSystem.ColorOf(pas.CurrentKind);
                icons[i].sprite=PassiveWeaponSystem.IconSprite;
                shown[i]=null;
                string pTitle=PassiveWeaponSystem.NameOf(pas.CurrentKind)+"\n<size=85%>패시브 · "+(pas.IsMaxLevel?"Lv.5 MAX":"Lv."+pas.Level)+"</size>";
                string pBody="<color=#7FFFA0>★ 4번 슬롯 전용 보조 병기</color>\n"+PassiveWeaponSystem.SummaryOf(pas.CurrentKind,pas.Level);
                if(oldNames[i]!=pTitle){names[i].text=pTitle;oldNames[i]=pTitle;}
                if(oldDetails[i]!=pBody){details[i].text=pBody;oldDetails[i]=pBody;}
                continue;
            }
            selectors[i].interactable=w!=null;
            bool representative=w!=null&&i==attack.RepresentativeSlot;
            accents[i].color=representative?new Color(.85f,.69f,.36f):new Color(.23f,.29f,.31f);
            icons[i].enabled=w!=null;
            icons[i].color=w!=null?(w.Evolved?Color.white:w.Definition.Tint):Color.white;
            var targetSprite=w!=null?w.DisplaySprite:null;
            if(shown[i]!=w || icons[i].sprite!=targetSprite)
            {
                shown[i]=w;
                icons[i].sprite=targetSprite;
            }
            string title=w==null?"":w.Name+"\n<size=85%>Lv."+w.Rank+(w.Transcendent?" · 초월":w.Evolved?" · 진화":"")+"</size>";
            string body=w==null?"":Stats(w,attack.IntervalFor(w),attack.TravelSpeed(w));
            if(oldNames[i]!=title){names[i].text=title;oldNames[i]=title;}
            if(oldDetails[i]!=body){details[i].text=body;oldDetails[i]=body;}
        }
    }
    public static string Stats(EquippedWeapon w,float interval,float speed)
    {
        string trait=w.Choice>=4?w.Build.description.Split('\n')[0]:w.Kind==SurvivorClassKind.Knight?(w.Choice==3?"3타 직선 찌르기":w.Choice==2?"넓은 회전 베기":"3타 회전 베기"):
            w.Kind==SurvivorClassKind.Archer?"다수 적 관통":w.Kind==SurvivorClassKind.Mage?"명중 지점 폭발":w.Choice==1?"근접 부채꼴 사격":w.Choice==2?"고위력 단일 사격":"단일 대상 연사";
        string traitText=w.Evolved?"<color=#7FFFA0>★ "+EvolutionCodex.EffectSummary(w.EvolutionName)+"</color>":"<color=#B9C7C5>"+trait+"</color>";
        string body=traitText+"\n피해  "+CombatNumbers.Format(w.Damage)+"\n간격  "+interval.ToString("0.000")+"초";
        if(w.AttackType==WeaponAttackType.ChainLightning)
            return body+"\n사거리  "+w.Range.ToString("0.0")+"\n연쇄  "+w.ChainTargets+"명\n연쇄 거리  "+w.ChainRange.ToString("0.0");
        if(w.AttackType==WeaponAttackType.PoisonArrow)
            return body+"\n독  "+w.PoisonDamage+" / 0.5초\n지속  "+w.PoisonDuration.ToString("0.0")+"초\n관통  "+w.Piercing+"명";
        if(w.AttackType==WeaponAttackType.Rocket)
            return body+"\n사거리  "+w.Range.ToString("0.0")+"\n발사  "+w.Projectiles+"발\n폭발 반경  "+w.Blast.ToString("0.0");
        if(w.Kind==SurvivorClassKind.Knight)
            return body+"\n도달  "+w.MeleeReach.ToString("0.0")+(w.Choice==3?"\n연속 찌르기  ":"\n연속 베기  ")+(1+w.Spread)+"회\n공격 크기  "+(w.Size*100).ToString("0")+"%";
        body+="\n사거리  "+w.Range.ToString("0.0")+"\n발사  "+w.Projectiles+"발 · 탄속 "+speed.ToString("0.0");
        return body+(w.Kind==SurvivorClassKind.Archer?"\n관통  "+w.Piercing+"명":w.Kind==SurvivorClassKind.Mage?"\n폭발 반경  "+w.Blast.ToString("0.0"):"\n탄두 강화  +"+w.Caliber);
    }
    private static RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max)
    {
        var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);
        var r=(RectTransform)go.transform;r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;return r;
    }
    private static TMP_Text Text(string name,Transform parent,TMP_FontAsset font,Vector2 min,Vector2 max,int size)
    {
        var t=Rect(name,parent,min,max).gameObject.AddComponent<TextMeshProUGUI>();
        t.font=font;t.fontSize=size;SurvivorUITheme.ApplyTextShadow(t);t.alignment=TextAlignmentOptions.TopLeft;
        t.raycastTarget=false;t.enableAutoSizing=true;t.fontSizeMin=12;t.fontSizeMax=size;
        return t;
    }
}

