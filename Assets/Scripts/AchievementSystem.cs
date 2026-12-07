using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Phase 135b: 20 all-hidden achievements with 5x4 pixel-art badge atlas, localStorage backup, and Steam-style golden toast.
public static class AchievementSystem
{
    public struct AchievementInfo
    {
        public string Id;
        public string Title;
        public string Description;
        public int IconIndex;

        public AchievementInfo(string id, string title, string description, int iconIndex = -1)
        {
            Id = id;
            Title = title;
            Description = description;
            IconIndex = iconIndex;
        }
    }

    private const string PrefKey = "WS_Achievements_V1";

    public static readonly AchievementInfo[] All =
    {
        new AchievementInfo("first_evo", "첫 시너지 진화", "1+1 시너지 진화 무기를 처음으로 완성"),
        new AchievementInfo("evo_5", "진화 수집가", "서로 다른 1+1 진화 무기 5종 해금"),
        new AchievementInfo("evo_20", "진화 마스터", "1+1 시너지 진화 무기 24종 모두 해금"),
        new AchievementInfo("first_transcend", "극의의 시작", "직업 극의 초월 무기를 처음으로 합체"),
        new AchievementInfo("all_transcend", "4직업 초월 정복", "4개 직업의 초월 무기 4종을 모두 해금", 4),
        new AchievementInfo("all_evo_transcend", "전설의 대장장이", "1+1 진화 24종과 초월 4종(총 28종)을 모두 해금", 2),
        new AchievementInfo("first_passive", "보조 병기 가동", "3진화 완성 후 4번 슬롯 패시브 무기 첫 획득", 5),
        new AchievementInfo("relic_3", "유물 사냥꾼", "한 판에서 보스 균열 유물 3개 이상 보유", 6),
        new AchievementInfo("resonance_1", "원소의 지배자", "속성 공명 반응(열충격·부식·과전도·균열붕괴) 첫 발동", 7),
        new AchievementInfo("clear_stage1", "이끼 낀 성채 정복", "1지역 보스 '그란딘' 처치", 8),
        new AchievementInfo("clear_stage2", "잿불 지하성 정복", "2지역 보스 '발라크' 처치", 9),
        new AchievementInfo("clear_stage3", "만년설의 요새 정복", "3지역 보스 '브로키스' 처치", 9),
        new AchievementInfo("frost_no_freeze", "얼지 않는 심장", "단 한 번도 빙결(4스택)에 걸리지 않고 3지역 보스 '브로키스' 처치", 18),
        new AchievementInfo("frost_pillar_breaker", "고드름 분쇄자", "고드름 기둥을 단 한 번도 폭발시키지 않고 3지역 보스 '브로키스' 처치", 15),
        new AchievementInfo("monk_golden_flame", "금염의 극의", "무투가로 4종 무술 모두 Lv.12 달성 (극의 개방)", 7),
        new AchievementInfo("monk_clear_stage3", "맨손의 정복자", "무투가로 3지역 '만년설의 요새' 클리어", 9),
        new AchievementInfo("endless_w1", "무한 균열 입문", "공허의 무한 균열 1웨이브 클리어", 10),
        new AchievementInfo("endless_w3", "균열의 생존자", "공허의 무한 균열 3웨이브 클리어 (2보스 러시 돌파)", 11),
        new AchievementInfo("endless_w6", "심연의 정복자", "공허의 무한 균열 6웨이브 클리어 (3보스 러시 돌파)", 12),
        new AchievementInfo("kills_1000", "학살자", "한 판에서 몬스터 1,000마리 이상 처치", 13),
        new AchievementInfo("level_50", "레벨의 정점", "한 판에서 플레이어 Lv.50 달성 (초월 궁극기 해금)", 14),
        new AchievementInfo("trial_clear", "돌발 시련 돌파", "돌발 미니 이벤트 첫 성공", 15),
        new AchievementInfo("gamble_jackpot", "운명의 도박사", "균열의 도박에서 '대성공(10%)' 당첨", 16),
        new AchievementInfo("basic_mastery", "초심의 극의", "진화·초월 없이 기본 무기 4종 Lv.10 히든 각성 달성", 17),
        new AchievementInfo("genesis_weapon", "창세의 계승자", "진화 없이 4직업 시작 무기 Lv.12로 '창세의 원초병기' 각성", 3),
        new AchievementInfo("no_hit_boss", "무결점 사냥꾼", "단 한 번도 피격되지 않고 보스 웨이브 클리어", 18),
        new AchievementInfo("codex_all", "도감의 완성자", "통합 도감 47종(진화 24 · 초월 4 · 패시브 10 · 유물 9) 모두 완성", 19),
        new AchievementInfo("no_hit_campaign", "노피격 정복자", "단 한 번도 피격되지 않고 1~3지역 캠페인 전체 클리어", 18),
        new AchievementInfo("gamble_endless3", "불멸의 도박왕", "균열의 도박을 보유한 채 공허의 무한 균열 3웨이브 돌파", 16),
        new AchievementInfo("endless_w10", "공허의 전설", "공허의 무한 균열 10웨이브 클리어", 12),
        new AchievementInfo("platinum_all", "균열의 밤 완전 정복", "모든 도전과제(27종)를 전부 달성한 진정한 마스터", 3),
    };

    private static HashSet<string> unlocked;
    private static readonly Queue<int> toastQueue = new Queue<int>();
    private static AchievementToastRunner toastRunner;

    private static void EnsureLoaded()
    {
        if (unlocked == null)
            unlocked = PersistentStorage.LoadMergedStringSet(PrefKey);
    }

    public static int TotalCount => All.Length;

    public static Sprite IconFor(int index)
    {
        if (index < 0 || index >= All.Length) return null;
        int cell = All[index].IconIndex >= 0 ? All[index].IconIndex : index;
        if (cell < 0 || cell >= 20) cell = 2;
        return ExpeditionArt.Cell("AchievementAtlas", 5, 4, cell % 5, cell / 5, 1f);
    }

    public static int UnlockedCount
    {
        get
        {
            EnsureLoaded();
            int n = 0;
            for (int i = 0; i < All.Length; i++)
                if (unlocked.Contains(All[i].Id)) n++;
            return n;
        }
    }

    public static bool IsUnlocked(string id)
    {
        EnsureLoaded();
        return !string.IsNullOrEmpty(id) && unlocked.Contains(id);
    }

    public static void Unlock(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        EnsureLoaded();
        if (!unlocked.Add(id)) return;
        PersistentStorage.SaveStringSet(PrefKey, unlocked);

        for (int i = 0; i < All.Length; i++)
        {
            if (All[i].Id == id)
            {
                toastQueue.Enqueue(i);
                EnsureToastRunner();
                break;
            }
        }

        if (id != "platinum_all" && !unlocked.Contains("platinum_all"))
        {
            bool allOthers = true;
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].Id == "platinum_all" || All[i].Id == "genesis_weapon" || All[i].Id == "basic_mastery") continue;
                if (!unlocked.Contains(All[i].Id)) { allOthers = false; break; }
            }
            if (allOthers) Unlock("platinum_all");
        }
    }

    public static void CheckCodexMilestones()
    {
        int evoOnly = 0;
        int transcendOnly = 0;
        for (int i = 0; i < EvolutionCodex.Recipes.Length; i++)
        {
            var r = EvolutionCodex.Recipes[i];
            if (!EvolutionCodex.IsUnlocked(r.EvolutionName)) continue;
            if (r.IsTranscendent) transcendOnly++;
            else evoOnly++;
        }
        if (evoOnly >= 1) Unlock("first_evo");
        if (evoOnly >= 5) Unlock("evo_5");
        if (evoOnly >= 24) Unlock("evo_20");
        if (transcendOnly >= 1) Unlock("first_transcend");
        if (transcendOnly >= 4) Unlock("all_transcend");
        if (evoOnly >= 24 && transcendOnly >= 4) Unlock("all_evo_transcend");
        if (EvolutionCodex.TotalUnlockedCount >= 47) Unlock("codex_all");
    }

    private static void EnsureToastRunner()
    {
        if (toastRunner != null) return;
        var go = new GameObject("Achievement Toast Runner");
        Object.DontDestroyOnLoad(go);
        toastRunner = go.AddComponent<AchievementToastRunner>();
    }

    private sealed class AchievementToastRunner : MonoBehaviour
    {
        private Image iconImage;
        private TextMeshProUGUI titleText;
        private TextMeshProUGUI descText;
        private CanvasGroup group;
        private float timer;
        private bool showing;

        private void Awake()
        {
            var c = gameObject.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 115;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;

            var panelGo = new GameObject("Toast", typeof(RectTransform));
            panelGo.transform.SetParent(transform, false);
            var panelRect = (RectTransform)panelGo.transform;
            panelRect.anchorMin = new Vector2(0.30f, 0.865f);
            panelRect.anchorMax = new Vector2(0.70f, 0.975f);
            panelRect.offsetMin = panelRect.offsetMax = Vector2.zero;

            var bg = panelGo.AddComponent<Image>();
            bg.color = new Color(0.11f, 0.09f, 0.06f, 0.96f);
            bg.raycastTarget = false;
            var ol = panelGo.AddComponent<Outline>();
            ol.effectColor = new Color(1f, 0.84f, 0.30f, 0.96f);
            ol.effectDistance = new Vector2(2f, -2f);
            group = panelGo.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            group.alpha = 0f;

            var iconGo = new GameObject("Icon", typeof(RectTransform));
            iconGo.transform.SetParent(panelGo.transform, false);
            var ir = (RectTransform)iconGo.transform;
            ir.anchorMin = new Vector2(0.025f, 0.10f);
            ir.anchorMax = new Vector2(0.165f, 0.90f);
            ir.offsetMin = ir.offsetMax = Vector2.zero;
            iconImage = iconGo.AddComponent<Image>();
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;

            var font = SurvivorUIFont.Resolve(null);
            var tGo = new GameObject("Title", typeof(RectTransform));
            tGo.transform.SetParent(panelGo.transform, false);
            var tr = (RectTransform)tGo.transform;
            tr.anchorMin = new Vector2(0.185f, 0.48f);
            tr.anchorMax = new Vector2(0.97f, 0.94f);
            tr.offsetMin = tr.offsetMax = Vector2.zero;
            titleText = tGo.AddComponent<TextMeshProUGUI>();
            titleText.font = font;
            titleText.fontSize = 18;
            titleText.enableAutoSizing = true;
            titleText.fontSizeMin = 13;
            titleText.fontSizeMax = 18;
            titleText.alignment = TextAlignmentOptions.Left;
            titleText.raycastTarget = false;

            var dGo = new GameObject("Desc", typeof(RectTransform));
            dGo.transform.SetParent(panelGo.transform, false);
            var dr = (RectTransform)dGo.transform;
            dr.anchorMin = new Vector2(0.185f, 0.06f);
            dr.anchorMax = new Vector2(0.97f, 0.48f);
            dr.offsetMin = dr.offsetMax = Vector2.zero;
            descText = dGo.AddComponent<TextMeshProUGUI>();
            descText.font = font;
            descText.fontSize = 13;
            descText.enableAutoSizing = true;
            descText.fontSizeMin = 10;
            descText.fontSizeMax = 13;
            descText.color = new Color(0.88f, 0.85f, 0.78f);
            descText.alignment = TextAlignmentOptions.Left;
            descText.raycastTarget = false;

            MobileSafeArea.Attach(c);
        }

        private void Update()
        {
            if (!showing)
            {
                if (toastQueue.Count == 0) return;
                int idx = toastQueue.Dequeue();
                var next = All[idx];
                var sp = IconFor(idx);
                iconImage.sprite = sp;
                iconImage.enabled = sp != null;
                titleText.text = $"<color=#FFD27D><b>★ 도전과제 달성 · {next.Title}</b></color>";
                descText.text = next.Description;
                showing = true;
                timer = 3.2f;
                CombatFeedbackFX.PlayRelicChime();
            }

            timer -= Time.unscaledDeltaTime;
            if (timer <= 0f)
            {
                showing = false;
                group.alpha = 0f;
                return;
            }
            float alpha = timer > 2.9f ? (3.2f - timer) / 0.3f : timer < 0.45f ? timer / 0.45f : 1f;
            group.alpha = Mathf.Clamp01(alpha);
        }
    }
}
