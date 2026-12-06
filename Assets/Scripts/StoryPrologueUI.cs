using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Phase 159: Skul-style cinematic pixel-art opening (with 3.0s game logo splash intro)
// and Stage 3 Clear 1-cut epilogue ("봉인의 불씨를 지켜내다").
public static class StoryPrologueUI
{
    public static void Build(Transform parent, TMP_FontAsset font, System.Action onClose = null, bool withLogo = true)
    {
        var root = CreateRoot(parent, "Prologue Cutscene");
        var player = root.AddComponent<PrologueCutscenePlayer>();
        player.InitOpening(font, onClose, withLogo);
    }

    public static void ShowLogoOnly(Transform parent, TMP_FontAsset font, System.Action onClose = null)
    {
        var root = CreateRoot(parent, "Boot Logo Splash");
        var player = root.AddComponent<PrologueCutscenePlayer>();
        player.InitLogoOnly(font, onClose);
    }

    public static void ShowEnding(Transform parent, TMP_FontAsset font, System.Action onClose = null)
    {
        var root = CreateRoot(parent, "Ending Cutscene");
        var player = root.AddComponent<PrologueCutscenePlayer>();
        player.InitEnding(font, onClose);
    }

    private static GameObject CreateRoot(Transform parent, string name)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Image));
        root.transform.SetParent(parent, false);
        var rr = (RectTransform)root.transform;
        rr.anchorMin = Vector2.zero;
        rr.anchorMax = Vector2.one;
        rr.offsetMin = rr.offsetMax = Vector2.zero;
        root.GetComponent<Image>().color = Color.black;
        return root;
    }
}

public sealed class PrologueCutscenePlayer : MonoBehaviour
{
    private enum CutFxMode { CrimsonEmbers, RainAndTorch, GoldenSeal, RiftLightning, SnowAndBonfire }

    private struct Cut
    {
        public string ResourceName;
        public string Chapter;
        public string Narration;
        public Vector2 DriftDir;
        public CutFxMode Fx;
        public Cut(string res, string chapter, string narration, Vector2 driftDir, CutFxMode fx)
        {
            ResourceName = res; Chapter = chapter; Narration = narration; DriftDir = driftDir; Fx = fx;
        }
    }

    private static readonly Cut[] OpeningCuts =
    {
        new Cut(
            "PrologueCut_1",
            "I. 어둠이 내린 밤",
            "별과 달마저 빛을 잃은 밤, 마왕 <color=#FF7868>말릭서스</color>의 군세가 인류를 덮쳤다.\n" +
            "동료들을 살리기 위해 홀로 마족 무리를 막아선 선대 용사 <color=#FFD27D>그란딘</color>은,\n" +
            "작게 반짝이는 유품 하나만을 남긴 채 어둠 속으로 끌려가고 말았다.",
            new Vector2(-14f, 4f), CutFxMode.CrimsonEmbers
        ),
        new Cut(
            "PrologueCut_2",
            "II. 하이덴의 맹세",
            "\"우리 그이를… 그란딘을 구해줘요. 제발…\"\n" +
            "성문 앞 오열하는 여인에게 토벌대 리더 <color=#FFD27D>하이덴</color>은 조용히 무릎을 꿇었다.\n" +
            "\"반드시 구하겠습니다. 제 목숨을 버리는 한이 있더라도.\"",
            new Vector2(12f, -4f), CutFxMode.RainAndTorch
        ),
        new Cut(
            "PrologueCut_3",
            "III. 유리병 속의 편지",
            "마족 영토 너머로 거대한 봉인의 섬광이 치솟은 뒤, 유리병에 담긴 편지가 돌아왔다.\n" +
            "\"스스로를 매개체로 마족을 봉인합니다. 우리가 번 시간 동안 더 뛰어난 이들이 나타나길—\n" +
            "<color=#FFE29A>부디 이 편지가 모두에게 희망의 불씨가 되기를.</color>\"",
            new Vector2(-10f, 6f), CutFxMode.GoldenSeal
        ),
        new Cut(
            "PrologueCut_4",
            "IV. 균열의 밤",
            "오랜 세월이 흘러 봉인에 금이 가고, 타락한 <color=#FFD27D>그란딘</color>과 마왕의 군세가 깨어난 밤.\n" +
            "선대 용사들의 의지를 잇기 위해 각지에서 모인 <color=#7FFFA0>새로운 모험가들</color>이\n" +
            "꺼져가는 희망의 불씨를 지키기 위한 마지막 여정에 오른다.",
            new Vector2(0f, -10f), CutFxMode.RiftLightning
        )
    };

    private static readonly Cut[] EndingCuts =
    {
        new Cut(
            "EndingCut_1",
            "EPILOGUE · 되살아난 불씨",
            "브로키스가 쓰러지자, 얼어붙었던 만년설의 요새 위로 <color=#FFE29A>봉인의 불씨</color>가 다시 타올랐다.\n" +
            "선대 용사 하이덴의 염원대로 마왕 <color=#FF7868>말릭서스</color>의 본체는 끝내 봉인 너머에 묶였으나—\n" +
            "밤하늘에 남은 균열의 틈으로, 그의 잔영을 품은 <color=#C99BFF>공허의 군주 아자르</color>가 밀려들고 있다.",
            new Vector2(0f, -8f), CutFxMode.SnowAndBonfire
        )
    };

    private TMP_FontAsset font;
    private System.Action onClose;
    private Cut[] activeCuts;
    private string finalButtonText;
    private bool hasLogoSplash;
    private bool logoOnlyMode;

    // Studio-grade staggered Logo Splash phase (5.6s total)
    private GameObject logoRoot;
    private CanvasGroup logoGroup;
    private RectTransform logoEmblemRect;
    private RawImage logoEmblemImg;
    private Image logoGlowImg;
    private RectTransform logoRuleRect;
    private TMP_Text logoTitleText;
    private TMP_Text logoSubText;
    private TMP_Text logoCreditText;
    private RectTransform[] logoEmbers;
    private Vector2[] logoEmberVel;
    private float logoElapsed;
    private bool inLogoPhase;
    private const float LogoTotalDuration = 5.6f;
    private static AudioClip logoChimeClip;
    private static Sprite softGlowSprite;

    // Cinema stage
    private GameObject cinemaRoot;
    private RawImage artImage;
    private RectTransform artRect;
    private Image fadeOverlay;
    private Image fxLightOverlay;
    private RectTransform[] fxParticles;
    private Image[] fxParticleImgs;
    private Vector2[] fxParticleVel;
    private float lightningTimer;
    private static Sprite vignetteSprite;
    private TMP_Text chapterLabel;
    private TMP_Text subtitleLabel;
    private TMP_Text promptLabel;
    private Button prevBtn;
    private TMP_Text nextBtnLabel;

    private Texture2D[] loadedTextures;
    private int index;
    private float cutElapsed;
    private float fadeElapsed;
    private float typeProgress;
    private int totalVisibleChars;
    private int lastBlipChar;
    private static AudioClip blipClip;

    public void InitOpening(TMP_FontAsset uiFont, System.Action closeAction, bool withLogo = true)
    {
        font = uiFont;
        onClose = closeAction;
        activeCuts = OpeningCuts;
        finalButtonText = "여정 시작 ▶";
        hasLogoSplash = withLogo;
        logoOnlyMode = false;
        Setup();
    }

    public void InitLogoOnly(TMP_FontAsset uiFont, System.Action closeAction)
    {
        font = uiFont;
        onClose = closeAction;
        activeCuts = OpeningCuts;
        finalButtonText = "";
        hasLogoSplash = true;
        logoOnlyMode = true;
        Setup();
    }

    public void InitEnding(TMP_FontAsset uiFont, System.Action closeAction)
    {
        font = uiFont;
        onClose = closeAction;
        activeCuts = EndingCuts;
        finalButtonText = "결과 확인 ▶";
        hasLogoSplash = false;
        Setup();
    }

    private void Setup()
    {
        loadedTextures = new Texture2D[activeCuts.Length];
        for (int i = 0; i < activeCuts.Length; i++)
            loadedTextures[i] = Resources.Load<Texture2D>(activeCuts[i].ResourceName);

        BuildCinemaLayout();
        if (hasLogoSplash)
        {
            BuildLogoSplash();
            cinemaRoot.SetActive(false);
            logoRoot.SetActive(true);
            inLogoPhase = true;
            logoElapsed = 0f;
        }
        else
        {
            inLogoPhase = false;
            cinemaRoot.SetActive(true);
            ShowCut(0);
        }
    }

    private void BuildLogoSplash()
    {
        logoRoot = new GameObject("Title Logo Splash", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(Button));
        logoRoot.transform.SetParent(transform, false);
        var lr = (RectTransform)logoRoot.transform;
        lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one; lr.offsetMin = lr.offsetMax = Vector2.zero;
        logoRoot.GetComponent<Image>().color = Color.black;
        logoGroup = logoRoot.GetComponent<CanvasGroup>();
        logoGroup.alpha = 1f;
        var btn = logoRoot.GetComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(FinishLogoSplash);

        // Soft golden radial back-glow behind emblem
        var glowGo = new GameObject("Emblem Glow", typeof(RectTransform), typeof(Image));
        glowGo.transform.SetParent(logoRoot.transform, false);
        var gr = (RectTransform)glowGo.transform;
        gr.anchorMin = new Vector2(0.5f, 0.58f); gr.anchorMax = new Vector2(0.5f, 0.58f);
        gr.sizeDelta = new Vector2(460f, 460f);
        logoGlowImg = glowGo.GetComponent<Image>();
        logoGlowImg.sprite = GetSoftGlowSprite();
        logoGlowImg.color = new Color(0.96f, 0.68f, 0.24f, 0f);
        logoGlowImg.raycastTarget = false;

        // Rising golden ember sparks across pure black backdrop
        const int emberCount = 16;
        logoEmbers = new RectTransform[emberCount];
        logoEmberVel = new Vector2[emberCount];
        var rng = new System.Random(15904);
        for (int i = 0; i < emberCount; i++)
        {
            var eg = new GameObject("Ember_" + i, typeof(RectTransform), typeof(Image));
            eg.transform.SetParent(logoRoot.transform, false);
            var er = (RectTransform)eg.transform;
            er.anchorMin = new Vector2(0.5f, 0.5f); er.anchorMax = new Vector2(0.5f, 0.5f);
            float sz = (float)(rng.NextDouble() * 4.5 + 2.5);
            er.sizeDelta = new Vector2(sz, sz);
            er.anchoredPosition = new Vector2((float)(rng.NextDouble() * 960.0 - 480.0), (float)(rng.NextDouble() * 460.0 - 260.0));
            var eImg = eg.GetComponent<Image>();
            eImg.sprite = GetSoftGlowSprite();
            eImg.color = i % 3 == 0 ? new Color(0.78f, 0.48f, 1f, 0.55f) : new Color(1f, 0.78f, 0.34f, 0.72f);
            eImg.raycastTarget = false;
            logoEmbers[i] = er;
            logoEmberVel[i] = new Vector2((float)(rng.NextDouble() * 18.0 - 9.0), (float)(rng.NextDouble() * 28.0 + 18.0));
        }

        // Centered cracked seal emblem (starts slightly lower & transparent, rises smoothly)
        var embTex = Resources.Load<Texture2D>("TitleEmblem");
        var embGo = new GameObject("Emblem", typeof(RectTransform), typeof(RawImage));
        embGo.transform.SetParent(logoRoot.transform, false);
        logoEmblemRect = (RectTransform)embGo.transform;
        logoEmblemRect.anchorMin = new Vector2(0.5f, 0.58f);
        logoEmblemRect.anchorMax = new Vector2(0.5f, 0.58f);
        logoEmblemRect.sizeDelta = new Vector2(290f, 290f);
        logoEmblemRect.anchoredPosition = new Vector2(0f, -22f);
        logoEmblemImg = embGo.GetComponent<RawImage>();
        logoEmblemImg.texture = embTex;
        logoEmblemImg.color = new Color(1f, 1f, 1f, 0f);
        logoEmblemImg.raycastTarget = false;

        // Expanding center hairline rule
        var ruleGo = new GameObject("Center Rule", typeof(RectTransform), typeof(Image));
        ruleGo.transform.SetParent(logoRoot.transform, false);
        logoRuleRect = (RectTransform)ruleGo.transform;
        logoRuleRect.anchorMin = new Vector2(0.5f, 0.345f);
        logoRuleRect.anchorMax = new Vector2(0.5f, 0.345f);
        logoRuleRect.sizeDelta = new Vector2(0f, 2f);
        var ruleImg = ruleGo.GetComponent<Image>();
        ruleImg.color = new Color(0.88f, 0.72f, 0.38f, 0.82f);
        ruleImg.raycastTarget = false;

        // Game Title & English Subtitle (staggered reveal after emblem settles)
        logoTitleText = MakeLabel(logoRoot.transform, "LogoTitle", new Vector2(0.15f, 0.21f), new Vector2(0.85f, 0.335f), 50, TextAlignmentOptions.Center, new Color(0.98f, 0.89f, 0.64f, 0f));
        logoTitleText.fontStyle = FontStyles.Bold;
        logoTitleText.text = "균열의 밤";

        logoSubText = MakeLabel(logoRoot.transform, "LogoSub", new Vector2(0.20f, 0.145f), new Vector2(0.80f, 0.215f), 17, TextAlignmentOptions.Center, new Color(0.78f, 0.72f, 0.62f, 0f));
        logoSubText.characterSpacing = 9f;
        logoSubText.text = "NIGHT OF THE RIFT";

        logoCreditText = MakeLabel(logoRoot.transform, "LogoCredit", new Vector2(0.22f, 0.088f), new Vector2(0.78f, 0.142f), 12, TextAlignmentOptions.Center, new Color(0.56f, 0.52f, 0.48f, 0f));
        logoCreditText.characterSpacing = 4f;
        logoCreditText.text = "DARK FANTASY SURVIVAL ROGUELIKE";

        MakeButton(logoRoot.transform, "SKIP >>", new Vector2(0.84f, 0.90f), new Vector2(0.97f, 0.97f), FinishLogoSplash, SurvivorUITheme.ButtonIron);

        var hint = MakeLabel(logoRoot.transform, "LogoHint", new Vector2(0.30f, 0.025f), new Vector2(0.70f, 0.075f), 12, TextAlignmentOptions.Center, new Color(0.48f, 0.46f, 0.42f, 0.72f));
        hint.text = logoOnlyMode ? "클릭 · Space · ESC 로 건너뛰기" : "클릭 또는 Space 로 건너뛰기  ·  ESC 전체 스킵";

        PlayLogoChime();
    }

    private void FinishLogoSplash()
    {
        if (!inLogoPhase) return;
        inLogoPhase = false;
        if (logoOnlyMode)
        {
            onClose?.Invoke();
            return;
        }
        if (logoRoot != null) logoRoot.SetActive(false);
        cinemaRoot.SetActive(true);
        ShowCut(0);
    }

    private void BuildCinemaLayout()
    {
        cinemaRoot = new GameObject("Cinema Root", typeof(RectTransform));
        cinemaRoot.transform.SetParent(transform, false);
        var cr = (RectTransform)cinemaRoot.transform;
        cr.anchorMin = Vector2.zero; cr.anchorMax = Vector2.one; cr.offsetMin = cr.offsetMax = Vector2.zero;

        // Middle 16:9 cinema viewport with RectMask2D for Ken Burns zoom/pan
        var stage = new GameObject("Cinema Stage", typeof(RectTransform), typeof(RectMask2D), typeof(Image), typeof(Button));
        stage.transform.SetParent(cinemaRoot.transform, false);
        var sr = (RectTransform)stage.transform;
        sr.anchorMin = new Vector2(0f, 0.24f);
        sr.anchorMax = new Vector2(1f, 0.89f);
        sr.offsetMin = sr.offsetMax = Vector2.zero;
        stage.GetComponent<Image>().color = new Color(0.02f, 0.02f, 0.03f, 1f);
        var stageBtn = stage.GetComponent<Button>();
        stageBtn.transition = Selectable.Transition.None;
        stageBtn.onClick.AddListener(HandleAdvance);

        var artGo = new GameObject("Cutscene Art", typeof(RectTransform), typeof(RawImage));
        artGo.transform.SetParent(stage.transform, false);
        artRect = (RectTransform)artGo.transform;
        artRect.anchorMin = Vector2.zero;
        artRect.anchorMax = Vector2.one;
        artRect.offsetMin = artRect.offsetMax = Vector2.zero;
        artImage = artGo.GetComponent<RawImage>();
        artImage.raycastTarget = false;

        // Live per-cut weather/ember particle layer (rain, embers, snow, sparks)
        const int pCount = 26;
        fxParticles = new RectTransform[pCount];
        fxParticleImgs = new Image[pCount];
        fxParticleVel = new Vector2[pCount];
        for (int i = 0; i < pCount; i++)
        {
            var pg = new GameObject("CutFx_" + i, typeof(RectTransform), typeof(Image));
            pg.transform.SetParent(stage.transform, false);
            var pr = (RectTransform)pg.transform;
            pr.anchorMin = new Vector2(0.5f, 0.5f); pr.anchorMax = new Vector2(0.5f, 0.5f);
            var pImg = pg.GetComponent<Image>();
            pImg.raycastTarget = false;
            fxParticles[i] = pr;
            fxParticleImgs[i] = pImg;
        }

        // Dynamic lighting overlay (torch flicker / golden seal pulse / rift lightning flash)
        var lightGo = new GameObject("Cut Light Overlay", typeof(RectTransform), typeof(Image));
        lightGo.transform.SetParent(stage.transform, false);
        var lgr = (RectTransform)lightGo.transform;
        lgr.anchorMin = Vector2.zero; lgr.anchorMax = Vector2.one; lgr.offsetMin = lgr.offsetMax = Vector2.zero;
        fxLightOverlay = lightGo.GetComponent<Image>();
        fxLightOverlay.color = Color.clear;
        fxLightOverlay.raycastTarget = false;

        // Soft dark cinema vignette frame
        var vigGo = new GameObject("Cinema Vignette", typeof(RectTransform), typeof(Image));
        vigGo.transform.SetParent(stage.transform, false);
        var vr = (RectTransform)vigGo.transform;
        vr.anchorMin = Vector2.zero; vr.anchorMax = Vector2.one; vr.offsetMin = vr.offsetMax = Vector2.zero;
        var vigImg = vigGo.GetComponent<Image>();
        vigImg.sprite = GetVignetteSprite();
        vigImg.color = new Color(1f, 1f, 1f, 0.72f);
        vigImg.raycastTarget = false;

        // Crossfade veil over stage
        var fadeGo = new GameObject("Fade Veil", typeof(RectTransform), typeof(Image));
        fadeGo.transform.SetParent(stage.transform, false);
        var fr = (RectTransform)fadeGo.transform;
        fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = fr.offsetMax = Vector2.zero;
        fadeOverlay = fadeGo.GetComponent<Image>();
        fadeOverlay.color = Color.black;
        fadeOverlay.raycastTarget = false;

        // Top letterbox bar
        var topBar = new GameObject("Top Letterbox", typeof(RectTransform), typeof(Image));
        topBar.transform.SetParent(cinemaRoot.transform, false);
        var tr = (RectTransform)topBar.transform;
        tr.anchorMin = new Vector2(0f, 0.89f);
        tr.anchorMax = new Vector2(1f, 1f);
        tr.offsetMin = tr.offsetMax = Vector2.zero;
        topBar.GetComponent<Image>().color = Color.black;

        chapterLabel = MakeLabel(topBar.transform, "Chapter", new Vector2(0.04f, 0.10f), new Vector2(0.75f, 0.90f), 22, TextAlignmentOptions.MidlineLeft, new Color(0.95f, 0.84f, 0.56f, 1f));
        chapterLabel.fontStyle = FontStyles.Bold;

        MakeButton(topBar.transform, "SKIP >>", new Vector2(0.84f, 0.16f), new Vector2(0.97f, 0.84f), () => onClose?.Invoke(), SurvivorUITheme.ButtonCrimson);

        // Thin tarnished-gold cinema divider above bottom letterbox
        var rule = new GameObject("Gold Divider", typeof(RectTransform), typeof(Image));
        rule.transform.SetParent(cinemaRoot.transform, false);
        var gr = (RectTransform)rule.transform;
        gr.anchorMin = new Vector2(0f, 0.238f);
        gr.anchorMax = new Vector2(1f, 0.242f);
        gr.offsetMin = gr.offsetMax = Vector2.zero;
        rule.GetComponent<Image>().color = new Color(0.78f, 0.64f, 0.34f, 0.55f);

        // Bottom letterbox bar
        var botBar = new GameObject("Bottom Letterbox", typeof(RectTransform), typeof(Image), typeof(Button));
        botBar.transform.SetParent(cinemaRoot.transform, false);
        var br = (RectTransform)botBar.transform;
        br.anchorMin = new Vector2(0f, 0f);
        br.anchorMax = new Vector2(1f, 0.238f);
        br.offsetMin = br.offsetMax = Vector2.zero;
        botBar.GetComponent<Image>().color = Color.black;
        var botBtn = botBar.GetComponent<Button>();
        botBtn.transition = Selectable.Transition.None;
        botBtn.onClick.AddListener(HandleAdvance);

        subtitleLabel = MakeLabel(botBar.transform, "Subtitle", new Vector2(0.06f, 0.28f), new Vector2(0.94f, 0.93f), 20, TextAlignmentOptions.MidlineLeft, new Color(0.93f, 0.91f, 0.86f, 1f));
        subtitleLabel.lineSpacing = 8f;

        if (activeCuts.Length > 1)
        {
            prevBtn = MakeButton(botBar.transform, "◀ 이전", new Vector2(0.04f, 0.05f), new Vector2(0.16f, 0.25f), () =>
            {
                if (index > 0) ShowCut(index - 1);
            }, SurvivorUITheme.ButtonIron);
        }

        promptLabel = MakeLabel(botBar.transform, "Prompt", new Vector2(0.25f, 0.04f), new Vector2(0.75f, 0.25f), 14, TextAlignmentOptions.Center, new Color(0.78f, 0.74f, 0.64f, 0.85f));
        promptLabel.text = "클릭 또는 Space 로 계속  ·  ESC 스킵";

        var nextBtn = MakeButton(botBar.transform, "다음 ▶", new Vector2(0.84f, 0.05f), new Vector2(0.96f, 0.25f), HandleAdvance, SurvivorUITheme.ButtonGold);
        nextBtnLabel = nextBtn.GetComponentInChildren<TMP_Text>();
    }

    private void ShowCut(int newIndex)
    {
        index = Mathf.Clamp(newIndex, 0, activeCuts.Length - 1);
        var c = activeCuts[index];
        if (loadedTextures[index] != null)
        {
            artImage.texture = loadedTextures[index];
            artImage.color = Color.white;
        }
        else
        {
            artImage.texture = null;
            artImage.color = new Color(0.08f, 0.08f, 0.12f, 1f);
        }

        chapterLabel.text = activeCuts.Length > 1
            ? $"{c.Chapter}   <size=75%><color=#9C9488>({index + 1} / {activeCuts.Length})</color></size>"
            : c.Chapter;
        subtitleLabel.text = c.Narration;
        subtitleLabel.ForceMeshUpdate();
        totalVisibleChars = subtitleLabel.textInfo.characterCount;
        subtitleLabel.maxVisibleCharacters = 0;

        cutElapsed = 0f;
        fadeElapsed = 0f;
        typeProgress = 0f;
        lastBlipChar = 0;

        artRect.localScale = Vector3.one * 1.02f;
        artRect.anchoredPosition = Vector2.zero;

        ConfigureCutFx(c.Fx);
        if (prevBtn != null) prevBtn.interactable = index > 0;
        if (nextBtnLabel != null) nextBtnLabel.text = index >= activeCuts.Length - 1 ? finalButtonText : "다음 ▶";
    }

    private void HandleAdvance()
    {
        if (inLogoPhase)
        {
            FinishLogoSplash();
            return;
        }
        if (subtitleLabel.maxVisibleCharacters < totalVisibleChars)
        {
            subtitleLabel.maxVisibleCharacters = totalVisibleChars;
            typeProgress = totalVisibleChars;
            return;
        }
        if (index < activeCuts.Length - 1) ShowCut(index + 1);
        else onClose?.Invoke();
    }

    private void Update()
    {
        if (SurvivorInput.GetKeyDown(KeyCode.Escape))
        {
            onClose?.Invoke();
            return;
        }
        if (SurvivorInput.GetKeyDown(KeyCode.Space) || SurvivorInput.GetKeyDown(KeyCode.Return))
        {
            HandleAdvance();
            return;
        }

        float dt = Time.unscaledDeltaTime;

        // Studio-grade staggered Logo Splash (5.6s):
        // 0.0-1.0s hairline expands + emblem rises; 1.1-2.1s title/subtitle reveal; 2.1-4.2s hold; 4.2-5.2s fade-out; 5.2-5.6s beat.
        if (inLogoPhase)
        {
            logoElapsed += dt;

            // Drifting golden/violet embers
            if (logoEmbers != null)
            {
                for (int i = 0; i < logoEmbers.Length; i++)
                {
                    if (logoEmbers[i] == null) continue;
                    Vector2 pos = logoEmbers[i].anchoredPosition + logoEmberVel[i] * dt;
                    if (pos.y > 320f) pos.y = -300f;
                    logoEmbers[i].anchoredPosition = pos;
                }
            }

            // 1) Center gold hairline expands outward (0.15s -> 1.15s)
            float ruleP = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((logoElapsed - 0.15f) / 1.0f));
            if (logoRuleRect != null) logoRuleRect.sizeDelta = new Vector2(460f * ruleP, 2f);

            // 2) Emblem rises gently & fades in (0.25s -> 1.45s)
            float embP = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((logoElapsed - 0.25f) / 1.2f));
            if (logoEmblemImg != null) logoEmblemImg.color = new Color(1f, 1f, 1f, embP);
            if (logoEmblemRect != null)
            {
                float sc = Mathf.Lerp(0.94f, 1.04f, Mathf.Clamp01(logoElapsed / 5.0f));
                logoEmblemRect.localScale = new Vector3(sc, sc, 1f);
                logoEmblemRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(-22f, 0f, embP));
            }
            if (logoGlowImg != null)
            {
                float breath = 0.85f + 0.15f * Mathf.Sin(logoElapsed * 2.6f);
                logoGlowImg.color = new Color(0.96f, 0.68f, 0.24f, embP * 0.26f * breath);
            }

            // 3) Title & subtitle staggered fade-in (1.15s -> 2.15s)
            float titleP = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((logoElapsed - 1.15f) / 0.95f));
            if (logoTitleText != null)
            {
                logoTitleText.color = new Color(0.98f, 0.89f, 0.64f, titleP);
                logoTitleText.characterSpacing = Mathf.Lerp(2f, 13f, Mathf.Clamp01((logoElapsed - 1.15f) / 3.8f));
            }
            float subP = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((logoElapsed - 1.55f) / 0.90f));
            if (logoSubText != null) logoSubText.color = new Color(0.78f, 0.72f, 0.62f, subP * 0.92f);
            if (logoCreditText != null) logoCreditText.color = new Color(0.56f, 0.52f, 0.48f, subP * 0.82f);

            // 4) Master fade-out to black (4.2s -> 5.2s) + 0.4s dark beat
            float masterA = logoElapsed < 4.2f ? 1f
                : logoElapsed < 5.2f ? Mathf.SmoothStep(1f, 0f, (logoElapsed - 4.2f) / 1.0f)
                : 0f;
            logoGroup.alpha = masterA;

            if (logoElapsed >= LogoTotalDuration) FinishLogoSplash();
            return;
        }

        cutElapsed += dt;
        fadeElapsed += dt;

        // Smooth black fade-in (0.6s for relaxed cinematic breathing room)
        float fadeA = 1f - Mathf.Clamp01(fadeElapsed / 0.6f);
        fadeOverlay.color = new Color(0f, 0f, 0f, fadeA * fadeA);

        // Slow Skul-style Ken Burns zoom & subtle pan + live per-cut atmosphere
        float k = Mathf.Clamp01(cutElapsed / 11f);
        float scale = Mathf.Lerp(1.02f, 1.09f, k);
        artRect.localScale = new Vector3(scale, scale, 1f);
        Vector2 shake = UpdateCutFx(activeCuts[index].Fx, dt);
        artRect.anchoredPosition = activeCuts[index].DriftDir * k + shake;

        // Rich-text-safe typewriter reveal (calm 26 chars/sec)
        if (subtitleLabel.maxVisibleCharacters < totalVisibleChars)
        {
            typeProgress += dt * 26f;
            int shown = Mathf.Min(totalVisibleChars, Mathf.FloorToInt(typeProgress));
            subtitleLabel.maxVisibleCharacters = shown;
            if (shown - lastBlipChar >= 4)
            {
                lastBlipChar = shown;
                PlayTypeBlip();
            }
        }
        else if (promptLabel != null)
        {
            float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4.0f);
            promptLabel.color = new Color(0.95f, 0.86f, 0.62f, pulse);
        }
    }

    private TMP_Text MakeLabel(Transform parent, string name, Vector2 min, Vector2 max, int size, TextAlignmentOptions align, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero;
        var t = go.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.enableAutoSizing = true; t.fontSizeMin = 12; t.fontSizeMax = size; t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.raycastTarget = false;
        SurvivorUITheme.ApplyTextShadow(t);
        return t;
    }

    private Button MakeButton(Transform parent, string caption, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction onClick, Color tint)
    {
        var go = new GameObject(caption, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero;
        var img = go.GetComponent<Image>();
        SurvivorUITheme.ApplyButton(img, tint);
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);
        var lbl = MakeLabel(go.transform, "Text", Vector2.zero, Vector2.one, 15, TextAlignmentOptions.Center, Color.white);
        lbl.text = caption;
        return btn;
    }

    private static void PlayTypeBlip()
    {
        if (blipClip == null)
        {
            const int rate = 22050;
            int count = (int)(rate * 0.025f);
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / rate;
                samples[i] = Mathf.Sin(2f * Mathf.PI * 520f * t) * Mathf.Exp(-t * 140f) * 0.09f;
            }
            blipClip = AudioClip.Create("PrologueBlip", count, 1, rate, false);
            blipClip.SetData(samples, 0);
        }
        var cam = Camera.main;
        AudioSource.PlayClipAtPoint(blipClip, cam != null ? cam.transform.position : Vector3.zero, 0.35f);
    }

    private static Sprite GetSoftGlowSprite()
    {
        if (softGlowSprite != null) return softGlowSprite;
        const int sz = 64;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var px = new Color32[sz * sz];
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float a = Mathf.Clamp01(1f - d);
                px[y * sz + x] = new Color32(255, 255, 255, (byte)(a * a * a * 255f));
            }
        tex.SetPixels32(px); tex.Apply();
        softGlowSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f));
        return softGlowSprite;
    }

    private void ConfigureCutFx(CutFxMode mode)
    {
        if (fxParticles == null) return;
        lightningTimer = 1.6f;
        var rng = new System.Random(15950 + (int)mode * 131);
        for (int i = 0; i < fxParticles.Length; i++)
        {
            var pr = fxParticles[i];
            var img = fxParticleImgs[i];
            pr.anchoredPosition = new Vector2((float)(rng.NextDouble() * 1240.0 - 620.0), (float)(rng.NextDouble() * 440.0 - 220.0));
            if (mode == CutFxMode.RainAndTorch)
            {
                img.sprite = null;
                pr.sizeDelta = new Vector2(2f, (float)(rng.NextDouble() * 16.0 + 18.0));
                pr.localRotation = Quaternion.Euler(0f, 0f, -15f);
                img.color = new Color(0.72f, 0.82f, 0.95f, (float)(rng.NextDouble() * 0.22 + 0.16));
                fxParticleVel[i] = new Vector2(-115f, (float)-(rng.NextDouble() * 180.0 + 380.0));
            }
            else if (mode == CutFxMode.CrimsonEmbers)
            {
                img.sprite = GetSoftGlowSprite();
                float sz = (float)(rng.NextDouble() * 5.0 + 3.0);
                pr.sizeDelta = new Vector2(sz, sz);
                pr.localRotation = Quaternion.identity;
                img.color = i % 3 == 0 ? new Color(1f, 0.34f, 0.22f, 0.72f) : new Color(1f, 0.68f, 0.28f, 0.65f);
                fxParticleVel[i] = new Vector2((float)-(rng.NextDouble() * 35.0 + 20.0), (float)(rng.NextDouble() * 32.0 + 18.0));
            }
            else if (mode == CutFxMode.GoldenSeal)
            {
                img.sprite = GetSoftGlowSprite();
                float sz = (float)(rng.NextDouble() * 6.0 + 3.0);
                pr.sizeDelta = new Vector2(sz, sz);
                pr.localRotation = Quaternion.identity;
                img.color = new Color(1f, 0.88f, 0.45f, (float)(rng.NextDouble() * 0.35 + 0.35));
                fxParticleVel[i] = new Vector2((float)(rng.NextDouble() * 14.0 - 7.0), (float)(rng.NextDouble() * 24.0 + 14.0));
            }
            else if (mode == CutFxMode.RiftLightning)
            {
                img.sprite = GetSoftGlowSprite();
                float sz = (float)(rng.NextDouble() * 5.0 + 2.5);
                pr.sizeDelta = new Vector2(sz, sz);
                pr.localRotation = Quaternion.identity;
                img.color = i % 2 == 0 ? new Color(0.84f, 0.46f, 1f, 0.68f) : new Color(1f, 0.42f, 0.38f, 0.62f);
                fxParticleVel[i] = new Vector2((float)(rng.NextDouble() * 44.0 - 22.0), (float)(rng.NextDouble() * 30.0 + 16.0));
            }
            else // SnowAndBonfire
            {
                img.sprite = GetSoftGlowSprite();
                bool isSpark = i < 10;
                float sz = isSpark ? (float)(rng.NextDouble() * 4.5 + 3.0) : (float)(rng.NextDouble() * 5.0 + 3.5);
                pr.sizeDelta = new Vector2(sz, sz);
                pr.localRotation = Quaternion.identity;
                img.color = isSpark ? new Color(1f, 0.78f, 0.32f, 0.78f) : new Color(0.88f, 0.94f, 1f, 0.55f);
                fxParticleVel[i] = isSpark
                    ? new Vector2((float)(rng.NextDouble() * 16.0 - 8.0), (float)(rng.NextDouble() * 30.0 + 20.0))
                    : new Vector2((float)-(rng.NextDouble() * 24.0 + 12.0), (float)-(rng.NextDouble() * 26.0 + 18.0));
            }
        }
        if (fxLightOverlay != null) fxLightOverlay.color = Color.clear;
    }

    private Vector2 UpdateCutFx(CutFxMode mode, float dt)
    {
        if (fxParticles != null)
        {
            for (int i = 0; i < fxParticles.Length; i++)
            {
                var pr = fxParticles[i];
                Vector2 pos = pr.anchoredPosition + fxParticleVel[i] * dt;
                if (pos.y < -250f) pos.y = 250f;
                else if (pos.y > 250f) pos.y = -250f;
                if (pos.x < -660f) pos.x = 660f;
                else if (pos.x > 660f) pos.x = -660f;
                pr.anchoredPosition = pos;
            }
        }

        Vector2 shake = Vector2.zero;
        if (fxLightOverlay == null) return shake;

        if (mode == CutFxMode.RainAndTorch)
        {
            float flick = 0.5f + 0.3f * Mathf.Sin(cutElapsed * 9.5f) + 0.2f * Mathf.Sin(cutElapsed * 17.3f);
            fxLightOverlay.color = new Color(1f, 0.62f, 0.24f, 0.035f + 0.035f * flick);
        }
        else if (mode == CutFxMode.GoldenSeal)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(cutElapsed * 2.4f);
            fxLightOverlay.color = new Color(1f, 0.88f, 0.48f, 0.025f + 0.055f * pulse);
        }
        else if (mode == CutFxMode.RiftLightning)
        {
            lightningTimer -= dt;
            if (lightningTimer <= 0f) lightningTimer = 3.4f;
            float flash = lightningTimer > 3.22f ? (lightningTimer - 3.22f) / 0.18f
                : (lightningTimer > 3.04f && lightningTimer < 3.12f) ? 0.65f : 0f;
            fxLightOverlay.color = new Color(0.82f, 0.56f, 1f, flash * 0.26f);
            if (flash > 0.1f) shake = new Vector2(Mathf.Sin(cutElapsed * 65f) * 3.5f * flash, Mathf.Cos(cutElapsed * 53f) * 2.5f * flash);
        }
        else if (mode == CutFxMode.CrimsonEmbers)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(cutElapsed * 3.8f);
            fxLightOverlay.color = new Color(0.95f, 0.22f, 0.16f, 0.02f + 0.03f * pulse);
        }
        else
        {
            float warm = 0.5f + 0.5f * Mathf.Sin(cutElapsed * 5.2f);
            fxLightOverlay.color = new Color(1f, 0.72f, 0.30f, 0.025f + 0.03f * warm);
        }
        return shake;
    }

    private static Sprite GetVignetteSprite()
    {
        if (vignetteSprite != null) return vignetteSprite;
        const int sz = 64;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var px = new Color32[sz * sz];
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - c) / c;
                float dy = (y - c) / c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((d - 0.62f) / 0.72f);
                px[y * sz + x] = new Color32(4, 4, 8, (byte)(a * a * 230f));
            }
        tex.SetPixels32(px); tex.Apply();
        vignetteSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f));
        return vignetteSprite;
    }

    private static void PlayLogoChime()
    {
        if (logoChimeClip == null)
        {
            const int rate = 22050;
            int count = (int)(rate * 2.4f);
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / rate;
                float attack = Mathf.Min(1f, t / 0.035f);
                float sub = Mathf.Sin(2f * Mathf.PI * 65.4f * t) * Mathf.Exp(-t * 1.4f) * 0.36f;
                float fifth = (Mathf.Sin(2f * Mathf.PI * 196f * t) * 0.24f + Mathf.Sin(2f * Mathf.PI * 293.7f * t) * 0.16f + Mathf.Sin(2f * Mathf.PI * 392f * t) * 0.08f) * Mathf.Exp(-t * 1.9f);
                samples[i] = (float)System.Math.Tanh((sub + fifth) * attack * 1.2f) * 0.42f;
            }
            logoChimeClip = AudioClip.Create("StudioLogoChime", count, 1, rate, false);
            logoChimeClip.SetData(samples, 0);
        }
        var cam = Camera.main;
        AudioSource.PlayClipAtPoint(logoChimeClip, cam != null ? cam.transform.position : Vector3.zero, 0.55f);
    }
}
