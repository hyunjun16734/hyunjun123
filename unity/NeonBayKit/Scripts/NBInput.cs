// 키보드 입력: 새 Input System / 예전 Input Manager 어느 쪽이 켜져 있어도 동작
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public static class NBInput
{
    public enum K { Up, Down, Left, Right, Space, H, Tab, R, N }

    public static bool Held(K k)
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current; if (kb == null) return false;
        switch (k)
        {
            case K.Up: return kb.wKey.isPressed || kb.upArrowKey.isPressed;
            case K.Down: return kb.sKey.isPressed || kb.downArrowKey.isPressed;
            case K.Left: return kb.aKey.isPressed || kb.leftArrowKey.isPressed;
            case K.Right: return kb.dKey.isPressed || kb.rightArrowKey.isPressed;
            case K.Space: return kb.spaceKey.isPressed;
            case K.H: return kb.hKey.isPressed;
            case K.Tab: return kb.tabKey.isPressed;
            case K.N: return kb.nKey.isPressed;
            default: return kb.rKey.isPressed;
        }
#else
        return Input.GetKey(Code(k)) || (k == K.Up && Input.GetKey(KeyCode.UpArrow)) || (k == K.Down && Input.GetKey(KeyCode.DownArrow))
            || (k == K.Left && Input.GetKey(KeyCode.LeftArrow)) || (k == K.Right && Input.GetKey(KeyCode.RightArrow));
#endif
    }

    public static bool Pressed(K k)
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current; if (kb == null) return false;
        switch (k)
        {
            case K.Space: return kb.spaceKey.wasPressedThisFrame;
            case K.H: return kb.hKey.wasPressedThisFrame;
            case K.Tab: return kb.tabKey.wasPressedThisFrame;
            case K.R: return kb.rKey.wasPressedThisFrame;
            case K.N: return kb.nKey.wasPressedThisFrame;
            default: return false;
        }
#else
        return Input.GetKeyDown(Code(k));
#endif
    }

#if !ENABLE_INPUT_SYSTEM
    static KeyCode Code(K k)
    {
        switch (k)
        {
            case K.Up: return KeyCode.W;
            case K.Down: return KeyCode.S;
            case K.Left: return KeyCode.A;
            case K.Right: return KeyCode.D;
            case K.Space: return KeyCode.Space;
            case K.H: return KeyCode.H;
            case K.Tab: return KeyCode.Tab;
            case K.N: return KeyCode.N;
            default: return KeyCode.R;
        }
    }
#endif

    // -1 ~ 1
    public static float Axis(K neg, K pos) { return (Held(pos) ? 1f : 0f) - (Held(neg) ? 1f : 0f); }
}
