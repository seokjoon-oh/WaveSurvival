using System.Runtime.InteropServices;
using UnityEngine;

// Phase 180: Prevents accidental browser Back / Mobile swipe-back / tab close during active WebGL runs.
// Automatically pauses the game on browser Back instead of leaving the page.
public sealed class WebGLBackGuard : MonoBehaviour
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void WS_InstallBackGuard();
    [DllImport("__Internal")] private static extern void WS_SetBackGuardActive(int active);
#endif

    private static WebGLBackGuard instance;
    private bool lastGuardActive;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("WebGLBackGuard");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<WebGLBackGuard>();
    }

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        gameObject.name = "WebGLBackGuard";
#if UNITY_WEBGL && !UNITY_EDITOR
        WS_InstallBackGuard();
        WS_SetBackGuardActive(0);
#endif
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        bool inRun = gm != null && !gm.IsGameOver && !gm.IsChoosingClass;
        if (inRun != lastGuardActive)
        {
            lastGuardActive = inRun;
#if UNITY_WEBGL && !UNITY_EDITOR
            WS_SetBackGuardActive(inRun ? 1 : 0);
#endif
        }
    }

    // Invoked by WebGLBackGuard.jslib when browser Back / mobile swipe-back is pressed during a run.
    public void OnBrowserBackPressed(string _)
    {
        var gm = GameManager.Instance;
        if (gm != null && !gm.IsGameOver && !gm.IsPaused && !gm.IsGameplayBlocked)
        {
            gm.PauseGame();
        }
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
#if UNITY_WEBGL && !UNITY_EDITOR
        WS_SetBackGuardActive(0);
#endif
    }
}
