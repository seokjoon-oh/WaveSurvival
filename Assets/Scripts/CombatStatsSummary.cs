using System.Text;
using UnityEngine;

public static class CombatStatsSummary
{
    public static string Character(GameObject player)
    {
        var a=player.GetComponent<PlayerAutoAttack>(); var h=player.GetComponent<PlayerHealth>();
        var m=player.GetComponent<PlayerMovement>(); var xp=player.GetComponent<PlayerExperience>();
        if(a==null || !a.IsConfigured) return "직업 선택 후 능력치가 표시됩니다.";
        var c=a.CommonUpgrades;
        string passive=a.CurrentClass==SurvivorClassKind.Monk?(MonkMartialArts.Active!=null&&MonkMartialArts.Active.IsAwakened?"★ 극의 개방 완료!":"체술 극의: 무기 드롭 없음 · 4종 무술 Lv.12 극의 개방"):
            a.CurrentClass==SurvivorClassKind.Mage?"마력 탐구: 경험치 +25%":
            a.CurrentClass==SurvivorClassKind.Archer?"기동형: 빠른 이동 · 낮은 체력":
            a.CurrentClass==SurvivorClassKind.Knight?"강철 갑옷: 보호막 1 (10초 비피격 시 재생)":"균형형: 표준 체력·이동 속도";
        var b=new StringBuilder();
        b.Append("<b>현재 능력치</b>\n").Append(SurvivorClassDefinition.ClassName(a.CurrentClass)).Append("  Lv.").Append(xp!=null?xp.Level:1);
        b.Append("\n\n체력  ").Append(h.CurrentHealth).Append(" / ").Append(h.MaxHealth);
        if(h.ShieldCapacity>0)b.Append("\n보호막  ").Append(h.CurrentShield).Append(" / ").Append(h.ShieldCapacity);
        b.Append("\n이동 속도  ").Append(m.MoveSpeed.ToString("0.00"));
        if(xp!=null){b.Append("\n경험치 획득  ").Append(100+xp.ExperienceBonusPercent).Append("%");b.Append("\n획득 반경  ").Append(xp.PickupRadius.ToString("0.0"));}
        b.Append("\n\n<b>공통 강화 효과</b>\n공격력  +").Append(CombatNumbers.FromLegacy(c.Damage));
        b.Append("\n공격속도  +").Append((c.SpeedPower*100).ToString("0.#")).Append("%");
        b.Append("\n공격 크기  +").Append(c.Size*10).Append("%p");
        if(a.Skills!=null)b.Append("\n스킬 충전 효율  ").Append((a.Skills.ChargeMultiplier*100).ToString("0")).Append("%");
        var gamble=player.GetComponent<RiftGamble>();
        if(gamble!=null && gamble.Owned)b.Append("\n\n<b>균열의 도박</b>\n").Append(gamble.StatusText).Append("\n대성공 10% · 일반 80% · 대실패 10%");
        string relicLine=RiftRelicSystem.SummaryText();
        if(!string.IsNullOrEmpty(relicLine))b.Append("\n\n<b>균열 유물</b>\n<color=#FFD27D>").Append(relicLine).Append("</color>");
        string resLine=ElementalResonance.ActiveResonanceSummary(a);
        if(!string.IsNullOrEmpty(resLine))b.Append("\n\n<b>속성 공명</b>\n<color=#8CEBFF>").Append(resLine).Append("</color>");
        b.Append("\n\n<b>직업 특성</b>\n").Append(passive);

        if(a.Skills!=null)b.Append("\n\n").Append(a.Skills.BriefDescription);
        return b.ToString();
    }
    public static string Weapons(PlayerAutoAttack a)
    {
        if(a==null || !a.IsConfigured) return "";
        var b=new StringBuilder("<b>장착 무기 · 공통 강화가 포함된 수치</b>\n");
        for(int i=0;i<a.WeaponCount;i++) b.Append("\n").Append(i+1).Append(". ").Append(a.CurrentWeaponStats(i)).Append("\n");
        return b.ToString();
    }
}

