// 키보드 입력: 새 Input System / 예전 Input Manager 어느 쪽이 켜져 있어도 동작
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

public static class NBInput
{
    public enum K { Up, Down, Left, Right, Space, H, Tab, R, N, F, G, Q, E, Shift, C }

#if ENABLE_INPUT_SYSTEM
    static bool Key(Keyboard kb, K k, bool down)
    {
        KeyControl a = null, b = null;
        switch (k)
        {
            case K.Up: a = kb.wKey; b = kb.upArrowKey; break;
            case K.Down: a = kb.sKey; b = kb.downArrowKey; break;
            case K.Left: a = kb.aKey; b = kb.leftArrowKey; break;
            case K.Right: a = kb.dKey; b = kb.rightArrowKey; break;
            case K.Space: a = kb.spaceKey; break;
            case K.H: a = kb.hKey; break;
            case K.Tab: a = kb.tabKey; break;
            case K.R: a = kb.rKey; break;
            case K.N: a = kb.nKey; break;
            case K.F: a = kb.fKey; break;
            case K.G: a = kb.gKey; break;
            case K.Q: a = kb.qKey; break;
            case K.E: a = kb.eKey; break;
            case K.Shift: a = kb.leftShiftKey; b = kb.rightShiftKey; break;
            case K.C: a = kb.cKey; b = kb.leftCtrlKey; break;
        }
        bool r = false;
        if (a != null) r |= down ? a.wasPressedThisFrame : a.isPressed;
        if (b != null) r |= down ? b.wasPressedThisFrame : b.isPressed;
        return r;
    }
#else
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
            case K.F: return KeyCode.F;
            case K.G: return KeyCode.G;
            case K.Q: return KeyCode.Q;
            case K.E: return KeyCode.E;
            case K.Shift: return KeyCode.LeftShift;
            case K.C: return KeyCode.C;
            default: return KeyCode.R;
        }
    }
    static KeyCode Alt(K k)
    {
        switch (k)
        {
            case K.Up: return KeyCode.UpArrow;
            case K.Down: return KeyCode.DownArrow;
            case K.Left: return KeyCode.LeftArrow;
            case K.Right: return KeyCode.RightArrow;
            case K.Shift: return KeyCode.RightShift;
            case K.C: return KeyCode.LeftControl;
            default: return KeyCode.None;
        }
    }
#endif

    public static bool Held(K k)
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current; return kb != null && Key(kb, k, false);
#else
        return Input.GetKey(Code(k)) || (Alt(k) != KeyCode.None && Input.GetKey(Alt(k)));
#endif
    }

    public static bool Pressed(K k)
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current; return kb != null && Key(kb, k, true);
#else
        return Input.GetKeyDown(Code(k)) || (Alt(k) != KeyCode.None && Input.GetKeyDown(Alt(k)));
#endif
    }

    // -1 ~ 1
    public static float Axis(K neg, K pos) { return (Held(pos) ? 1f : 0f) - (Held(neg) ? 1f : 0f); }
}
