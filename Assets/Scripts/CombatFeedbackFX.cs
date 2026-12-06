using UnityEngine;
using UnityEngine.UI;

// Synthesized WebGL-safe audio (dark-fantasy BGM loop, hit/kill SFX, Evolution fanfare,
// Boss warning horn, Awakening chime, Relic chime) plus red screen-edge damage vignette & light pillars.
public sealed class CombatFeedbackFX : MonoBehaviour
{
    private const string BgmPrefKey = "WaveSurvival.BgmEnabled";
    private const string HitboxPrefKey = "WaveSurvival.ShowHitbox";
    private const string OpacityPrefKey = "WaveSurvival.EffectOpacity";
    private static CombatFeedbackFX instance;
    private static bool? bgmEnabledCache;
    private static bool? showHitboxCache;
    private static int? opacityStepCache;

    private AudioSource sfx;
    private AudioClip evoClip, bossClip, awakeClip, relicClip;
    private AudioClip hitClip, heavyHitClip, killClip, bossKillClip;
    private Image vignetteImg;
    private float flashAlpha;
    private float nextHitSfxAt, nextKillSfxAt;

    public static bool BgmEnabled
    {
        get
        {
            if (!bgmEnabledCache.HasValue)
                bgmEnabledCache = PersistentStorage.GetString(BgmPrefKey, "1") != "0";
            return bgmEnabledCache.Value;
        }
        set
        {
            bgmEnabledCache = value;
            PersistentStorage.SetString(BgmPrefKey, value ? "1" : "0");
        }
    }

    public static bool ShowHitbox
    {
        get
        {
            if (!showHitboxCache.HasValue)
                showHitboxCache = PersistentStorage.GetString(HitboxPrefKey, "0") == "1";
            return showHitboxCache.Value;
        }
        set
        {
            showHitboxCache = value;
            PersistentStorage.SetString(HitboxPrefKey, value ? "1" : "0");
        }
    }

    // 0 = 100% (상), 1 = 55% (중, 기본), 2 = 25% (하), 3 = 5% (초투명)
    public static int EffectOpacityStep
    {
        get
        {
            if (!opacityStepCache.HasValue)
            {
                string raw = PersistentStorage.GetString(OpacityPrefKey, "1");
                opacityStepCache = int.TryParse(raw, out int v) ? Mathf.Clamp(v, 0, 3) : 1;
            }
            return opacityStepCache.Value;
        }
        set
        {
            int clamped = ((value % 4) + 4) % 4;
            opacityStepCache = clamped;
            PersistentStorage.SetString(OpacityPrefKey, clamped.ToString());
        }
    }

    public static float EffectAlpha => EffectOpacityStep == 0 ? 1f : EffectOpacityStep == 1 ? 0.55f : EffectOpacityStep == 2 ? 0.25f : 0.05f;

    public static string EffectOpacityLabel => EffectOpacityStep == 0 ? "100% (상)" : EffectOpacityStep == 1 ? "55% (중)" : EffectOpacityStep == 2 ? "25% (하)" : "5% (초투명)";

    private static CombatFeedbackFX Ensure()
    {
        if (instance != null) return instance;
        var go = new GameObject("Combat Feedback FX");
        instance = go.AddComponent<CombatFeedbackFX>();
        instance.Build();
        return instance;
    }

    public static void EnsureBgm() { /* RegionMusic manages all BGM tracks using BgmEnabled */ }

    private void Build()
    {
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.spatialBlend = 0f;

        evoClip = SynthChord(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.72f, 0.24f, true);
        bossClip = SynthHorn(110f, 0.85f, 0.30f);
        awakeClip = SynthChord(new[] { 587.33f, 739.99f, 880f, 1174.66f }, 0.68f, 0.22f, true);
        relicClip = SynthChord(new[] { 659.25f, 880f, 1318.5f }, 0.55f, 0.20f, true);
        hitClip = SynthPercussion(210f, 95f, 0.055f, 0.16f, 0.25f);
        heavyHitClip = SynthPercussion(165f, 62f, 0.085f, 0.24f, 0.35f);
        killClip = SynthPop(540f, 860f, 0.095f, 0.18f);
        bossKillClip = SynthChord(new[] { 196f, 293.66f, 392f, 587.33f }, 0.78f, 0.28f, true);

        var canvasGo = new GameObject("Damage Vignette Canvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 65;

        var imgGo = new GameObject("Vignette");
        imgGo.transform.SetParent(canvasGo.transform, false);
        var rt = imgGo.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        vignetteImg = imgGo.AddComponent<Image>();
        vignetteImg.sprite = BuildVignetteSprite();
        vignetteImg.color = new Color(0.95f, 0.12f, 0.14f, 0f);
        vignetteImg.raycastTarget = false;
    }

    private static Sprite BuildVignetteSprite()
    {
        const int sz = 64;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[sz * sz];
        float half = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - half) / half, dy = (y - half) / half;
                float edge = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
                float a = Mathf.Clamp01((edge - 0.58f) / 0.42f);
                a = a * a;
                px[y * sz + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        tex.SetPixels32(px); tex.Apply(false, false);
        return Sprite.Create(tex, new Rect(0, 0, sz, sz), Vector2.one * 0.5f, sz);
    }

    private static AudioClip SynthChord(float[] freqs, float duration, float vol, bool arpeggio)
    {
        const int rate = 22050;
        int samples = Mathf.Max(1, Mathf.RoundToInt(rate * duration));
        var data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)rate;
            float sum = 0f;
            for (int f = 0; f < freqs.Length; f++)
            {
                float start = arpeggio ? f * 0.065f : 0f;
                if (t < start) continue;
                float lt = t - start;
                float env = Mathf.Exp(-lt * 4.2f) * Mathf.Clamp01(lt / 0.012f);
                sum += (Mathf.Sin(2f * Mathf.PI * freqs[f] * lt) + 0.35f * Mathf.Sin(4f * Mathf.PI * freqs[f] * lt)) * env;
            }
            data[i] = Mathf.Clamp(sum * (vol / Mathf.Max(1, freqs.Length)), -0.9f, 0.9f);
        }
        var clip = AudioClip.Create("SynthChord", samples, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip SynthHorn(float baseFreq, float duration, float vol)
    {
        const int rate = 22050;
        int samples = Mathf.Max(1, Mathf.RoundToInt(rate * duration));
        var data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)rate;
            float env = Mathf.Clamp01(t / 0.06f) * Mathf.Clamp01((duration - t) / 0.22f);
            float pulse = (t > 0.36f && t < 0.44f) ? 0.25f : 1f;
            float wave = Mathf.Sin(2f * Mathf.PI * baseFreq * t)
                + 0.55f * Mathf.Sin(2f * Mathf.PI * baseFreq * 1.5f * t)
                + 0.28f * Mathf.Sin(2f * Mathf.PI * baseFreq * 2f * t);
            data[i] = Mathf.Clamp(wave * 0.42f * env * pulse * vol, -0.9f, 0.9f);
        }
        var clip = AudioClip.Create("BossHorn", samples, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip SynthPercussion(float startFreq, float endFreq, float duration, float vol, float noiseMix)
    {
        const int rate = 22050;
        int samples = Mathf.Max(1, Mathf.RoundToInt(rate * duration));
        var data = new float[samples];
        float phase = 0f;
        uint seed = 0x51A7BEEFu;
        for (int i = 0; i < samples; i++)
        {
            float u = i / (float)samples;
            float freq = Mathf.Lerp(startFreq, endFreq, u);
            phase += 2f * Mathf.PI * freq / rate;
            float env = Mathf.Exp(-u * 6.5f) * Mathf.Clamp01(u * 25f);
            seed = seed * 1664525u + 1013904223u;
            float noise = ((seed >> 16) / 32768f) - 1f;
            float s = (Mathf.Sin(phase) * (1f - noiseMix) + noise * noiseMix) * env * vol;
            data[i] = Mathf.Clamp(s, -0.9f, 0.9f);
        }
        var clip = AudioClip.Create("HitSfx", samples, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip SynthPop(float startFreq, float endFreq, float duration, float vol)
    {
        const int rate = 22050;
        int samples = Mathf.Max(1, Mathf.RoundToInt(rate * duration));
        var data = new float[samples];
        float phase = 0f;
        for (int i = 0; i < samples; i++)
        {
            float u = i / (float)samples;
            float freq = Mathf.Lerp(startFreq, endFreq, Mathf.Sqrt(u));
            phase += 2f * Mathf.PI * freq / rate;
            float env = Mathf.Exp(-u * 5.2f) * Mathf.Clamp01(u * 20f);
            float s = (Mathf.Sin(phase) + 0.30f * Mathf.Sin(phase * 2f)) * env * vol;
            data[i] = Mathf.Clamp(s, -0.9f, 0.9f);
        }
        var clip = AudioClip.Create("KillSfx", samples, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // Seamless 12.8-second dark-fantasy action loop (120 BPM, D minor: Dm -> Bb -> C -> A7)
    private static AudioClip SynthBgmLoop()
    {
        const int rate = 16000;
        const float stepSec = 0.25f; // 8th-note at 120 BPM
        const int totalSteps = 64;   // 8 bars
        float duration = stepSec * totalSteps;
        int samples = Mathf.RoundToInt(rate * duration);
        var data = new float[samples];

        // Bass roots per bar (D2, D2, Bb1, Bb1, C2, C2, A1, A1)
        float[] bassBar = { 73.42f, 73.42f, 58.27f, 58.27f, 65.41f, 65.41f, 55.00f, 55.00f };
        // Arpeggio notes per 8-step bar (dark-fantasy minor motif)
        float[,] arp =
        {
            { 293.66f, 349.23f, 440.00f, 587.33f, 440.00f, 349.23f, 329.63f, 349.23f },
            { 293.66f, 349.23f, 440.00f, 523.25f, 440.00f, 349.23f, 293.66f, 261.63f },
            { 233.08f, 293.66f, 349.23f, 466.16f, 349.23f, 293.66f, 349.23f, 440.00f },
            { 233.08f, 293.66f, 349.23f, 587.33f, 523.25f, 466.16f, 440.00f, 349.23f },
            { 261.63f, 329.63f, 392.00f, 523.25f, 392.00f, 329.63f, 392.00f, 440.00f },
            { 261.63f, 329.63f, 392.00f, 659.25f, 587.33f, 523.25f, 440.00f, 392.00f },
            { 220.00f, 277.18f, 329.63f, 440.00f, 329.63f, 277.18f, 329.63f, 440.00f },
            { 220.00f, 277.18f, 329.63f, 554.37f, 440.00f, 392.00f, 349.23f, 329.63f }
        };

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)rate;
            int step = Mathf.Min(totalSteps - 1, Mathf.FloorToInt(t / stepSec));
            int bar = step / 8;
            int sub = step % 8;
            float lt = t - step * stepSec;

            // Warm pulsing bass
            float bf = bassBar[bar] * (sub == 6 || sub == 7 ? 1.5f : 1f);
            float bassEnv = Mathf.Exp(-lt * 5.0f) * Mathf.Clamp01(lt / 0.008f);
            float bass = (Mathf.Sin(2f * Mathf.PI * bf * t) + 0.35f * Mathf.Sin(4f * Mathf.PI * bf * t)) * bassEnv * 0.34f;

            // Soft dark-fantasy pad (fifth harmony)
            float padRoot = bassBar[bar] * 2f;
            float pad = (Mathf.Sin(2f * Mathf.PI * padRoot * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * padRoot * 1.5f * t)) * 0.11f;

            // Plucky arpeggio lead
            float af = arp[bar, sub];
            float arpEnv = Mathf.Exp(-lt * 8.5f) * Mathf.Clamp01(lt / 0.006f);
            float lead = (Mathf.Sin(2f * Mathf.PI * af * lt) + 0.22f * Mathf.Sin(6f * Mathf.PI * af * lt)) * arpEnv * 0.22f;

            // Subtle kick pulse on beats 0 and 4
            float kick = 0f;
            if ((sub == 0 || sub == 4) && lt < 0.09f)
            {
                float ku = lt / 0.09f;
                float kf = Mathf.Lerp(115f, 44f, ku);
                kick = Mathf.Sin(2f * Mathf.PI * kf * lt) * Mathf.Exp(-ku * 7f) * 0.24f;
            }

            data[i] = Mathf.Clamp(bass + pad + lead + kick, -0.85f, 0.85f);
        }

        var clip = AudioClip.Create("RiftNightBGM", samples, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    public static void ShowDamageFlash()
    {
        var fx = Ensure();
        fx.flashAlpha = 0.62f;
    }

    public static void PlayHitSfx(bool heavy)
    {
        var fx = Ensure();
        if (fx.sfx == null || Time.unscaledTime < fx.nextHitSfxAt) return;
        fx.nextHitSfxAt = Time.unscaledTime + 0.055f;
        fx.sfx.pitch = Random.Range(0.92f, 1.09f);
        fx.sfx.PlayOneShot(heavy ? fx.heavyHitClip : fx.hitClip, heavy ? 0.42f : 0.28f);
    }

    public static void PlayKillSfx(bool boss)
    {
        var fx = Ensure();
        if (fx.sfx == null) return;
        if (boss)
        {
            fx.sfx.pitch = 1f;
            fx.sfx.PlayOneShot(fx.bossKillClip, 0.80f);
            return;
        }
        if (Time.unscaledTime < fx.nextKillSfxAt) return;
        fx.nextKillSfxAt = Time.unscaledTime + 0.075f;
        fx.sfx.pitch = Random.Range(0.95f, 1.15f);
        fx.sfx.PlayOneShot(fx.killClip, 0.34f);
    }

    public static void PlayEvolutionFanfare()
    {
        var fx = Ensure();
        if (fx.sfx != null && fx.evoClip != null) { fx.sfx.pitch = 1f; fx.sfx.PlayOneShot(fx.evoClip, 0.85f); }
    }

    public static void PlayBossWarning()
    {
        var fx = Ensure();
        if (fx.sfx != null && fx.bossClip != null) { fx.sfx.pitch = 1f; fx.sfx.PlayOneShot(fx.bossClip, 0.90f); }
    }

    public static void PlayAwakeningChime()
    {
        var fx = Ensure();
        if (fx.sfx != null && fx.awakeClip != null) { fx.sfx.pitch = 1f; fx.sfx.PlayOneShot(fx.awakeClip, 0.85f); }
    }

    public static void PlayRelicChime()
    {
        var fx = Ensure();
        if (fx.sfx != null && fx.relicClip != null) { fx.sfx.pitch = 1f; fx.sfx.PlayOneShot(fx.relicClip, 0.80f); }
    }

    private void Update()
    {
        if (flashAlpha > 0f && vignetteImg != null)
        {
            flashAlpha = Mathf.Max(0f, flashAlpha - Time.unscaledDeltaTime * 1.9f);
            vignetteImg.color = new Color(0.95f, 0.12f, 0.14f, flashAlpha);
        }
        // RegionMusic controls BGM ducking and mute.
    }

    public static void ShowLightPillar(Vector3 position, Color color, bool playChime)
    {
        var fx = Ensure();
        if (playChime && fx.sfx != null && fx.relicClip != null) { fx.sfx.pitch = 1f; fx.sfx.PlayOneShot(fx.relicClip, 0.42f); }
        var go = new GameObject("Light Pillar FX");
        go.transform.position = position;
        go.AddComponent<LightPillarEffect>().Init(color);
    }

    private void OnDestroy() { if (instance == this) instance = null; }
}

public sealed class LightPillarEffect : MonoBehaviour
{
    private static Sprite beamSprite;
    private SpriteRenderer outerSr, coreSr;
    private Color baseColor;
    private float elapsed;
    private const float Duration = 0.65f;

    private static Sprite BeamSprite
    {
        get
        {
            if (beamSprite != null) return beamSprite;
            const int w = 24, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float vt = (float)y / (h - 1);
                float vFade = Mathf.Clamp01(vt / 0.12f) * Mathf.Clamp01((1f - vt) / 0.45f);
                for (int x = 0; x < w; x++)
                {
                    float ht = Mathf.Abs((x - (w - 1) * 0.5f) / ((w - 1) * 0.5f));
                    float hFade = Mathf.Pow(Mathf.Clamp01(1f - ht), 1.6f);
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(vFade * hFade * 255f));
                }
            }
            tex.SetPixels32(px); tex.Apply(false, false);
            beamSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.05f), 20f);
            return beamSprite;
        }
    }

    public void Init(Color color)
    {
        baseColor = color;
        var o = new GameObject("Outer"); o.transform.SetParent(transform, false);
        outerSr = o.AddComponent<SpriteRenderer>(); outerSr.sprite = BeamSprite; outerSr.color = color; outerSr.sortingOrder = 29;
        var c = new GameObject("Core"); c.transform.SetParent(transform, false);
        coreSr = c.AddComponent<SpriteRenderer>(); coreSr.sprite = BeamSprite; coreSr.color = Color.white; coreSr.sortingOrder = 30;
        ClassShotEffect.ShowExplosion(transform.position, 2.2f, new Color(color.r, color.g, color.b, 0.65f));
    }

    private void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(elapsed / Duration);
        float width = Mathf.Lerp(1.65f, 0.25f, t);
        float height = Mathf.Lerp(1.2f, 3.6f, Mathf.Sqrt(t));
        float alpha = (1f - t) * (1f - t * 0.4f);
        if (outerSr != null)
        {
            outerSr.transform.localScale = new Vector3(width * 1.45f, height, 1f);
            outerSr.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * alpha);
        }
        if (coreSr != null)
        {
            coreSr.transform.localScale = new Vector3(width * 0.65f, height * 1.05f, 1f);
            coreSr.color = new Color(1f, 1f, 0.95f, alpha * 0.95f);
        }
        if (elapsed >= Duration) Destroy(gameObject);
    }
}
