using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Owns only a visual. GameManager owns timeScale and the resume state.
[DefaultExecutionOrder(200)]
public class CombatResumeHUD : MonoBehaviour
{
    private GameObject root;
    private TMP_Text label;
    private GameManager manager;
    private void Awake()
    {
        manager = GetComponent<GameManager>();
        root = new GameObject("Combat Resume Notice", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 80;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
        var rect = new GameObject("Resume Label", typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(root.transform, false); rect.anchorMin = new Vector2(.25f,.68f); rect.anchorMax = new Vector2(.75f,.76f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        label = rect.gameObject.AddComponent<TextMeshProUGUI>(); label.font = SurvivorUIFont.Resolve(null);
        label.alignment = TextAlignmentOptions.Center; label.fontSize = 28; label.color = Color.white;
        label.enableAutoSizing = true; label.fontSizeMin = 18; label.fontSizeMax = 28;
        label.raycastTarget = false;
        var shadow = rect.gameObject.AddComponent<Shadow>(); shadow.effectColor = Color.black;
        shadow.effectDistance = new Vector2(2,-2);
        root.SetActive(false);
    }
    private void LateUpdate()
    {
        if (root == null) return;
        bool visible = manager != null && manager.IsResumingCombat && !manager.IsPaused && !manager.IsGameOver &&
            !manager.IsChoosingClass && !manager.IsChoosingUpgrade && !manager.IsChoosingEndlessNext &&
            !manager.IsRevealingGamble && !RiftRelicSystem.IsOpen;
        root.SetActive(visible);
        if (visible) label.text = "화면 터치 시 전투 재개";
    }
    private void OnDisable() { if (root != null) root.SetActive(false); }
    private void OnDestroy() { if (root != null) Destroy(root); }
}
