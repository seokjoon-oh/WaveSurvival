using UnityEngine;

// Weapon tuning uses stable class/choice keys; starters use their class definitions.
public sealed class WeaponBuild
{
    public readonly string name, description;
    public readonly float damage, interval, range, speed, reload, blast;
    public readonly int capacity, pellets, piercing;
    public readonly Color color;
    public WeaponBuild(string name, string description, float damage, float interval,
        float range, float speed, float reload, int capacity, int pellets, int piercing,
        float blast, Color color)
    {
        this.name = name; this.description = description; this.damage = damage;
        this.interval = interval; this.range = range; this.speed = speed; this.reload = reload;
        this.capacity = capacity; this.pellets = pellets; this.piercing = piercing;
        this.blast = blast; this.color = color;
    }
    private static System.Collections.Generic.Dictionary<string,WeaponBuild> lookup;
    public static WeaponBuild Get(SurvivorClassKind kind, int choice)
    {
        if(lookup==null)
        {
            lookup=new System.Collections.Generic.Dictionary<string,WeaponBuild>();
            // Migration map for the original twelve specialised definitions.
            for(int k=0;k<4;k++)for(int c=1;c<=3;c++)lookup.Add(k+":"+c,All[k*3+c-1]);
            for(int k=0;k<4;k++)lookup.Add(k+":4",NewWeapons[k]);
            for(int k=0;k<4;k++)lookup.Add(k+":5",ExpansionWeapons2[k]);
        }
        return lookup.TryGetValue((int)kind+":"+choice,out var value)?value:null;
    }
    private static readonly WeaponBuild[] NewWeapons = {
        new WeaponBuild("로켓 발사기","충돌 지점 폭발 · 피해 ×5\n폭발 반경 1.85 · 간격 ×4.2",5,4.2f,1,.65f,0,0,1,1,1.85f,new Color(1,.55f,.2f)),
        new WeaponBuild("맹독궁","최대 2명 관통 · 간격 ×1.35\n중독: 0.5초마다 피해 25%, 3초\n재적중 시 갱신 · 독 중첩 없음",1,1.35f,1,1,0,0,1,2,0,new Color(.5f,1,.35f)),
        new WeaponBuild("연쇄 번개","최대 3명 연쇄 · 간격 ×1.5\n연쇄 거리 3 · 대상당 1회 적중\n추가 공격 강화: 연쇄 대상 +1",1,1.5f,1,1,0,0,1,1,0,new Color(.5f,.85f,1)),
        new WeaponBuild("사신의 낫","매 공격 360도 회전 베기\n피해 ×1.5 · 간격 ×1.8\n사거리 ×1.25 · 연속 베기 가능",1.5f,1.8f,1.25f,1,0,0,1,1,0,new Color(.7f,1,.7f))
    };
    private static readonly WeaponBuild[] ExpansionWeapons2 = {
        new WeaponBuild("화염탄 발사기","2발 화염탄 · 충돌 폭발 반경 1.1\n피해 ×1.5 · 간격 ×1.65\n근중거리 광역 화염 사격",1.5f,1.65f,.9f,1.05f,0,0,2,1,1.1f,new Color(1f,.42f,.14f)),
        new WeaponBuild("빙결궁","얼음 화살 · 최대 3명 관통\n피해 ×1.4 · 간격 ×1.15\n강력한 밀치기 · 안정적 견제",1.4f,1.15f,1.1f,1.25f,0,0,1,3,0,new Color(.45f,.88f,1f)),
        new WeaponBuild("성좌 구체","초고위력 성좌 폭발 · 폭발 반경 2.3\n피해 ×4 · 간격 ×2.05\n파괴적인 보스용 광역 마력탄",4f,2.05f,1.1f,.95f,0,0,1,1,2.3f,new Color(.75f,.50f,1f)),
        new WeaponBuild("전투 도끼","초중량 광역 베기 · 사거리 ×1.3\n피해 ×3 · 간격 ×2.05\n느리지만 강력한 3타 도끼 일격",3f,2.05f,1.3f,1,0,0,1,1,0,new Color(1f,.72f,.32f))
    };
    // Reload/capacity fields stay for compatibility, but Phase 3 does not use ammunition.
    private static readonly WeaponBuild[] All = {
        new WeaponBuild("샷건", "4발 부채꼴 · 근접 집중 피해\n사거리 ×0.6 · 발사 간격 ×3.1\n적 한 마리당 탄환 소멸", 1,3.1f,.6f,.85f,0,0,4,1,0,new Color(1,.7f,.3f)),
        new WeaponBuild("저격총", "피해 ×6 · 초고위력 단일 명중\n사거리 ×1.6 · 발사 간격 ×4.6\n느린 연사 · 강력한 보스 저격",6,4.6f,1.6f,1.8f,0,0,1,1,0,new Color(.6f,.9f,1)),
        new WeaponBuild("기관총", "빠른 단발 연사 · 간격 ×0.75\n사거리 ×0.9\n과충전으로 순간 연사 강화",1,.75f,.9f,1.15f,0,0,1,1,0,new Color(1,.9f,.5f)),
        new WeaponBuild("산탄궁", "화살 3발 · 각각 최대 2명 명중\n사거리 ×0.8 · 발사 간격 ×1.65\n관통 강화로 명중 수 증가",1,1.65f,.8f,1,0,0,3,2,0,new Color(.7f,1,.4f)),
        new WeaponBuild("장궁", "피해 ×3 · 최대 4명 명중\n사거리 ×1.4 · 발사 간격 ×2.7\n느린 시위 · 묵직한 장거리 관통",3f,2.7f,1.4f,1.3f,0,0,1,4,0,new Color(.4f,1,.9f)),
        new WeaponBuild("속사궁", "발사 간격 ×0.62 · 최대 2명 명중\n사거리 ×0.85\n빠른 관통 화살 사격",1,.62f,.85f,1.1f,0,0,1,2,0,new Color(1,1,.5f)),
        new WeaponBuild("폭렬 마법", "피해 ×2 · 기본 폭발 반경 2\n발사 간격 ×1.45\n한 발로 넓은 범위 공격",2,1.45f,1,.8f,0,0,1,1,2,new Color(1,.5f,.25f)),
        new WeaponBuild("집중 마력탄", "피해 ×3 · 2명 관통 충돌 폭발\n사거리 ×1.4 · 발사 간격 ×1.65\n기본 폭발 반경 0.8 · 보스 집중 사격",3,1.65f,1.4f,1.85f,0,0,1,2,.8f,new Color(.4f,.9f,1)),
        new WeaponBuild("마력 연사", "기본 피해 ×0.5 (올림) · 간격 ×0.48\n기본 폭발 반경 0.65\n빠른 소형 폭발 연사",.5f,.48f,.9f,1.2f,0,0,1,1,.65f,new Color(.9f,.5f,1)),
        new WeaponBuild("카타나", "공격 간격 15% 감소\n기본 베기 각도 20도 감소\n세 번째 공격은 회전 베기",1,1,1,1,0,0,1,1,0,new Color(.7f,.9f,1)),
        new WeaponBuild("대검", "검 사거리 +25% · 피해 +400\n공격 간격 75% 증가\n느리지만 압도적인 중량 베기",1,1,1,1,0,0,1,1,0,new Color(1,.8f,.5f)),
        new WeaponBuild("레이피어", "세 번째 공격을 직선 찌르기로 변경\n첫 단계 사거리 ×1.8 · 피해 ×1.75\n좁고 긴 근접 범위의 다수 적 공격",1,1,1,1,0,0,1,1,0,new Color(.6f,1,.8f))
    };
}
