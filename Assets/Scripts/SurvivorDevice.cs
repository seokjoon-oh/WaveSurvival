using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

public static class SurvivorDevice
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern int WS_IsMobileBrowser();
#endif
    private static bool? mobile;
    public static bool IsMobile
    {
        get
        {
            if (mobile.HasValue) return mobile.Value;
#if UNITY_EDITOR
            mobile = false;
#elif UNITY_WEBGL
            // Touch support alone also matches touchscreen Windows computers.
            mobile = WS_IsMobileBrowser() != 0;
#else
            mobile = Application.isMobilePlatform;
#endif
            return mobile.Value;
        }
    }
}
