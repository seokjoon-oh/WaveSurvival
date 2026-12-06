using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

// Keeps this update usable with Input Manager (Old), Input System (New), or Both.
public static class SurvivorInput
{
    public static bool GetAnyTouchOrClickDown()
    {
#if ENABLE_INPUT_SYSTEM
        var ts = Touchscreen.current;
        if (ts != null)
        {
            var touches = ts.touches;
            for (int i = 0; i < touches.Count; i++)
                if (touches[i].press.wasPressedThisFrame) return true;
        }
        var m = Mouse.current;
        return m != null && m.leftButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        for (int i = 0; i < Input.touchCount; i++)
            if (Input.GetTouch(i).phase == TouchPhase.Began) return true;
        return Input.GetMouseButtonDown(0);
#else
        return false;
#endif
    }

    public static bool GetLeftClickDown()
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        return m != null && m.leftButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButtonDown(0);
#else
        return false;
#endif
    }

    public static bool GetRightClickDown()
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        return m != null && m.rightButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButtonDown(1);
#else
        return false;
#endif
    }

    public static bool GetKeyDown(KeyCode key)
    {
#if ENABLE_INPUT_SYSTEM
        var control = ResolveKey(key);
        return control != null && control.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(key);
#else
        return false;
#endif
    }
    public static Vector2 KeyboardMovement
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return Vector2.zero;
            float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
            float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);
            return new Vector2(x, y).normalized;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")).normalized;
#else
            return Vector2.zero;
#endif
        }
    }
    public static bool TouchSupported
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            return Touchscreen.current != null;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.touchSupported;
#else
            return Application.isMobilePlatform;
#endif
        }
    }
#if ENABLE_INPUT_SYSTEM
    private static KeyControl ResolveKey(KeyCode key)
    {
        var k = Keyboard.current;
        if (k == null) return null;
        switch (key)
        {
            case KeyCode.Escape: return k.escapeKey;
            case KeyCode.P: return k.pKey;
            case KeyCode.R: return k.rKey;
            case KeyCode.Space: return k.spaceKey;
            case KeyCode.Alpha1: return k.digit1Key;
            case KeyCode.Alpha2: return k.digit2Key;
            case KeyCode.Alpha3: return k.digit3Key;
            case KeyCode.Alpha4: return k.digit4Key;
            case KeyCode.Alpha5: return k.digit5Key;
            case KeyCode.F1: return k.f1Key;
            case KeyCode.F2: return k.f2Key;
            case KeyCode.F3: return k.f3Key;
            case KeyCode.F4: return k.f4Key;
            case KeyCode.F5: return k.f5Key;
            case KeyCode.F6: return k.f6Key;
            case KeyCode.F8: return k.f8Key;
            case KeyCode.F9: return k.f9Key;
            case KeyCode.F10: return k.f10Key;
            default: return null;
        }
    }
#endif
}
