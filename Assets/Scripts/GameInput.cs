using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// One place for all input. Works with the old Input Manager AND the new Input System,
// so you never need to change Project Settings.
public static class GameInput
{
    static bool OverUI() => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

    public static bool JumpDown()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        var m = Mouse.current;
        var t = Touchscreen.current;
        if (k != null && (k.spaceKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame)) return true;
        if (m != null && m.leftButton.wasPressedThisFrame && !OverUI()) return true;
        return t != null && t.primaryTouch.press.wasPressedThisFrame && !OverUI();
#else
        return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)
            || (Input.GetMouseButtonDown(0) && !OverUI());
#endif
    }

    public static bool JumpUp()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        var m = Mouse.current;
        var t = Touchscreen.current;
        if (k != null && (k.spaceKey.wasReleasedThisFrame || k.upArrowKey.wasReleasedThisFrame || k.wKey.wasReleasedThisFrame)) return true;
        if (m != null && m.leftButton.wasReleasedThisFrame) return true;
        return t != null && t.primaryTouch.press.wasReleasedThisFrame;
#else
        return Input.GetKeyUp(KeyCode.Space) || Input.GetKeyUp(KeyCode.UpArrow) || Input.GetKeyUp(KeyCode.W)
            || Input.GetMouseButtonUp(0);
#endif
    }

    public static bool PauseDown()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        return k != null && (k.pKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape);
#endif
    }
}
