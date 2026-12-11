using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Phase 150: Clean visual weapon DPS contribution bar-chart card on the Game Over / Clear screen.
// Zero text/number truncation: supports 64-bit long damage values, auto-sized columns, and weapon icons.
public static class RunDpsReportUI
{
    public struct Entry
    {
        public string Name;
        public int Level;
        public long Damage;
        public Sprite Icon;
        public Color BarColor;
        public string TierTag;
        public bool UtilityOnly;
    }

    public static string FormatLong(long value)
    {
        if (value >= 100_000_000L) return (value / 100_000_000.0).ToString("0.00") + "억";
        if (value >= 10_000L) return (value / 10_000.0).ToString("0.0") + "만";
        return value.ToString("#,0");
    }

    public static GameObject BuildOrRefresh(Transform parent, GameObject existing, PlayerAutoAttack attack, TMP_FontAsset font)
    {
        if (existing != null) UnityEngine.Object.Destroy(existing);
        if (parent == null || attack == null || !attack.IsConfigured) return null;

        var entries = CollectEntries(attack, out long grandTotal, out float elapsedSec);
        if (entries.Count == 0) return null;

        var uiFont = SurvivorUIFont.Resolve(font);
        var card = new GameObject("Run DPS Report Card", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(parent, false);
        var cr = (RectTransform)card.transform;
        // Sits cleanly between Header (0.79..0.94) and RankSubmitRow (0.305..0.415).
        cr.anchorMin = new Vector2(0.14f, 0.43f);
        cr.anchorMax = new Vector2(0.86f, 0.78f);
        cr.offsetMin = cr.offsetMax = Vector2.zero;
        var bg = card.GetComponent<Image>();
        bg.color = new Color(0.08f, 0.09f, 0.13f, 0.94f);
        bg.raycastTarget = false;

        // Subtle gold border frame
        var border = new GameObject("Border", typeof(RectTransform), typeof(Image));
        border.transform.SetParent(card.transform, false);
        var br = (RectTransform)border.transform;
        br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one;
        br.offsetMin = new Vector2(-2f, -2f); br.offsetMax = new Vector2(2f, 2f);
        border.transform.SetAsFirstSibling();
        var bImg = border.GetComponent<Image>();
        bImg.color = new Color(0.76f, 0.62f, 0.34f, 0.75f);
        bImg.raycastTarget = false;

        // Header bar inside card
        long avgDps = elapsedSec > 1f ? (long)(grandTotal / elapsedSec) : grandTotal;
        MakeLabel("Title", card.transform, uiFont, new Vector2(0.025f, 0.85f), new Vector2(0.52f, 0.97f),
            "<color=#FFD27D><b>무기별 누적 피해 & DPS 리포트</b></color>", 16, TextAlignmentOptions.MidlineLeft);
        MakeLabel("Totals", card.transform, uiFont, new Vector2(0.50f, 0.85f), new Vector2(0.975f, 0.97f),
            $"<color=#D8E2F0>총 피해 <b>{FormatLong(grandTotal)}</b>  ·  평균 <b>{FormatLong(avgDps)}/s</b></color>", 15, TextAlignmentOptions.MidlineRight);

        // Divider line
        var div = new GameObject("Divider", typeof(RectTransform), typeof(Image));
        div.transform.SetParent(card.transform, false);
        var dr = (RectTransform)div.transform;
        dr.anchorMin = new Vector2(0.02f, 0.835f); dr.anchorMax = new Vector2(0.98f, 0.842f);
        dr.offsetMin = dr.offsetMax = Vector2.zero;
        div.GetComponent<Image>().color = new Color(0.76f, 0.62f, 0.34f, 0.35f);

        // Sort descending by damage
        entries.Sort((a, b) => b.Damage.CompareTo(a.Damage));
        long maxDmg = Math.Max(1L, entries[0].Damage);
        int count = Mathf.Min(5, entries.Count);
        float topY = 0.82f;
        float bottomY = 0.04f;
        float rowH = (topY - bottomY) / Mathf.Max(1, count);

        for (int i = 0; i < count; i++)
        {
            var e = entries[i];
            float y1 = topY - i * rowH;
            float y0 = y1 - rowH;

            var row = new GameObject("DpsRow_" + i, typeof(RectTransform), typeof(Image));
            row.transform.SetParent(card.transform, false);
            var rr = (RectTransform)row.transform;
            rr.anchorMin = new Vector2(0.02f, y0 + 0.008f);
            rr.anchorMax = new Vector2(0.98f, y1 - 0.008f);
            rr.offsetMin = rr.offsetMax = Vector2.zero;
            row.GetComponent<Image>().color = i % 2 == 0 ? new Color(0.11f, 0.13f, 0.18f, 0.65f) : new Color(0.09f, 0.10f, 0.14f, 0.45f);
            row.GetComponent<Image>().raycastTarget = false;

            // 1. Icon (x: 0.01..0.07)
            if (e.Icon != null)
            {
                var icGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                icGo.transform.SetParent(row.transform, false);
                var ir = (RectTransform)icGo.transform;
                ir.anchorMin = new Vector2(0.012f, 0.12f); ir.anchorMax = new Vector2(0.070f, 0.88f);
                ir.offsetMin = ir.offsetMax = Vector2.zero;
                var icImg = icGo.GetComponent<Image>();
                icImg.sprite = e.Icon;
                icImg.preserveAspect = true;
                icImg.raycastTarget = false;
            }

            // 2. Weapon Name + Tier + Lv (x: 0.08..0.34)
            string nameLine = $"{e.TierTag}<b>{e.Name}</b> <color=#B8C4D4>Lv.{e.Level}</color>";
            MakeLabel("Name", row.transform, uiFont, new Vector2(0.080f, 0.05f), new Vector2(0.345f, 0.95f),
                nameLine, 15, TextAlignmentOptions.MidlineLeft);

            // 3. Horizontal Bar Track + Fill (x: 0.355..0.695)
            var track = new GameObject("BarTrack", typeof(RectTransform), typeof(Image));
            track.transform.SetParent(row.transform, false);
            var tr = (RectTransform)track.transform;
            tr.anchorMin = new Vector2(0.355f, 0.26f); tr.anchorMax = new Vector2(0.695f, 0.74f);
            tr.offsetMin = tr.offsetMax = Vector2.zero;
            track.GetComponent<Image>().color = new Color(0.05f, 0.06f, 0.09f, 0.95f);
            track.GetComponent<Image>().raycastTarget = false;

            float fillRatio = e.UtilityOnly ? 0f : Mathf.Clamp01((float)((double)e.Damage / maxDmg));
            if (fillRatio > 0.005f)
            {
                var fill = new GameObject("BarFill", typeof(RectTransform), typeof(Image));
                fill.transform.SetParent(track.transform, false);
                var fr = (RectTransform)fill.transform;
                fr.anchorMin = Vector2.zero;
                fr.anchorMax = new Vector2(Mathf.Max(0.02f, fillRatio), 1f);
                fr.offsetMin = fr.offsetMax = Vector2.zero;
                fill.GetComponent<Image>().color = e.BarColor;
                fill.GetComponent<Image>().raycastTarget = false;
            }

            // 4. Right Stats: Damage + (%) + DPS/s (x: 0.705..0.988)
            string statStr;
            if (e.UtilityOnly)
            {
                statStr = "<color=#9EC8E8>보조 효과</color>";
            }
            else
            {
                double pct = grandTotal > 0 ? (e.Damage * 100.0 / grandTotal) : 0.0;
                long dps = elapsedSec > 1f ? (long)(e.Damage / elapsedSec) : e.Damage;
                statStr = $"<b>{FormatLong(e.Damage)}</b> <color=#FFD27D>({pct:0.0}%)</color> <color=#A6B8CC>· {FormatLong(dps)}/s</color>";
            }
            MakeLabel("Stats", row.transform, uiFont, new Vector2(0.705f, 0.05f), new Vector2(0.988f, 0.95f),
                statStr, 14, TextAlignmentOptions.MidlineRight);
        }

        return card;
    }

    private static List<Entry> CollectEntries(PlayerAutoAttack attack, out long grandTotal, out float elapsedSec)
    {
        var list = new List<Entry>(5);
        grandTotal = attack.TotalDamageDealt;
        elapsedSec = Mathf.Max(1f, attack.CombatElapsedSeconds > 0.5f ? attack.CombatElapsedSeconds : (Time.time - attack.RunStartedAt));

        if (attack.CurrentClass == SurvivorClassKind.Monk && MonkMartialArts.Active != null)
        {
            var m = MonkMartialArts.Active;
            var icon = ExpeditionArt.HeroFrame(SurvivorClassKind.Monk, 1, false, 0);
            string wakeTag = m.IsAwakened ? "<color=#FF6B4A>[극의]</color> " : "<color=#FFB347>[무술]</color> ";
            Color barMain = m.IsAwakened ? new Color(1f, 0.84f, 0.26f, 0.95f) : new Color(0.98f, 0.62f, 0.20f, 0.94f);
            list.Add(new Entry { Name = m.NameOf(MonkArtKind.Fist), Level = m.FistLevel, Damage = m.FistDamage, Icon = icon, BarColor = barMain, TierTag = wakeTag });
            if (m.KickLevel > 0) list.Add(new Entry { Name = m.NameOf(MonkArtKind.Kick), Level = m.KickLevel, Damage = m.KickDamage, Icon = icon, BarColor = new Color(1f, 0.48f, 0.16f, 0.94f), TierTag = wakeTag });
            if (m.PalmLevel > 0) list.Add(new Entry { Name = m.NameOf(MonkArtKind.Palm), Level = m.PalmLevel, Damage = m.PalmDamage, Icon = icon, BarColor = new Color(1f, 0.78f, 0.26f, 0.94f), TierTag = wakeTag });
            if (m.BodyLevel > 0) list.Add(new Entry { Name = m.NameOf(MonkArtKind.Body), Level = m.BodyLevel, Damage = m.CounterDamage, Icon = icon, BarColor = new Color(0.92f, 0.84f, 0.38f, 0.92f), TierTag = "<color=#FFE484>[순환]</color> ", UtilityOnly = m.CounterDamage <= 0 });
            if (m.UltDamage > 0) list.Add(new Entry { Name = m.IsAwakened ? "금염 파멸격" : "투기 해방", Level = 1, Damage = m.UltDamage, Icon = icon, BarColor = new Color(1f, 0.20f, 0.14f, 0.96f), TierTag = "<color=#FF5544>[궁극]</color> " });
            return list;
        }

        for (int i = 0; i < attack.WeaponCount; i++)
        {
            var w = attack.WeaponAt(i);
            if (w == null) continue;
            long dmg = attack.SlotDamage(i);
            string tag = w.IsGenesis ? "<color=#FFF0B2>[창세]</color> "
                : w.Transcendent ? "<color=#FFD27D>[초월]</color> "
                : w.BasicMastery ? "<color=#FFE878>[극의]</color> "
                : w.Evolved ? "<color=#7FFFA0>[진화]</color> "
                : "";
            Color col = w.IsGenesis ? new Color(1f, 0.94f, 0.64f, 0.98f)
                : w.Transcendent ? new Color(1f, 0.78f, 0.28f, 0.95f)
                : w.BasicMastery ? new Color(1f, 0.90f, 0.40f, 0.95f)
                : w.Evolved ? new Color(0.36f, 0.90f, 0.62f, 0.95f)
                : new Color(0.45f, 0.72f, 0.98f, 0.92f);

            list.Add(new Entry
            {
                Name = w.Name,
                Level = w.Rank,
                Damage = dmg,
                Icon = w.DisplaySprite,
                BarColor = col,
                TierTag = tag,
                UtilityOnly = false
            });
        }

        if (PassiveWeaponSystem.Active != null && PassiveWeaponSystem.Active.HasPassive)
        {
            var pas = PassiveWeaponSystem.Active;
            long pDmg = pas.TotalDamageDealt;
            list.Add(new Entry
            {
                Name = PassiveWeaponSystem.NameOf(pas.CurrentKind),
                Level = pas.Level,
                Damage = pDmg,
                Icon = null,
                BarColor = new Color(0.45f, 0.88f, 1f, 0.92f),
                TierTag = "<color=#7EE4FF>[패시브]</color> ",
                UtilityOnly = pDmg <= 0
            });
        }

        return list;
    }

    private static TMP_Text MakeLabel(string name, Transform parent, TMP_FontAsset font, Vector2 min, Vector2 max, string text, float maxFontSize, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero;
        var t = go.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.text = text;
        t.fontSize = maxFontSize;
        t.enableAutoSizing = true;
        t.fontSizeMin = 10;
        t.fontSizeMax = maxFontSize;
        t.alignment = align;
        t.color = Color.white;
        t.overflowMode = TextOverflowModes.Ellipsis;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }
}
