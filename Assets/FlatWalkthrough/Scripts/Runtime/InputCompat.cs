// Works with the legacy Input Manager, the new Input System package, or "Both".
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace FlatWalkthrough
{
    public enum K { W, A, S, D, Up, Down, Left, Right, Shift, Q, E, R, M, H, V, P, Delete, Backspace, Escape }

    public static class InputCompat
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        public static Vector2 MousePosition
        {
            get { return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero; }
        }

        static ButtonControl Btn(Mouse m, int b)
        {
            if (b == 0) return m.leftButton;
            if (b == 1) return m.rightButton;
            return m.middleButton;
        }

        public static bool MouseHeld(int b) { var m = Mouse.current; return m != null && Btn(m, b).isPressed; }
        public static bool MouseDown(int b) { var m = Mouse.current; return m != null && Btn(m, b).wasPressedThisFrame; }
        public static bool MouseUp(int b) { var m = Mouse.current; return m != null && Btn(m, b).wasReleasedThisFrame; }

        public static float Scroll
        {
            get
            {
                var m = Mouse.current;
                if (m == null) return 0f;
                float y = m.scroll.ReadValue().y;
                return Mathf.Abs(y) < 0.01f ? 0f : Mathf.Sign(y);
            }
        }

        static KeyControl Key(Keyboard kb, K k)
        {
            switch (k)
            {
                case K.W: return kb.wKey;
                case K.A: return kb.aKey;
                case K.S: return kb.sKey;
                case K.D: return kb.dKey;
                case K.Up: return kb.upArrowKey;
                case K.Down: return kb.downArrowKey;
                case K.Left: return kb.leftArrowKey;
                case K.Right: return kb.rightArrowKey;
                case K.Shift: return kb.leftShiftKey;
                case K.Q: return kb.qKey;
                case K.E: return kb.eKey;
                case K.R: return kb.rKey;
                case K.M: return kb.mKey;
                case K.H: return kb.hKey;
                case K.V: return kb.vKey;
                case K.P: return kb.pKey;
                case K.Delete: return kb.deleteKey;
                case K.Backspace: return kb.backspaceKey;
                default: return kb.escapeKey;
            }
        }

        public static bool Held(K k) { var kb = Keyboard.current; return kb != null && Key(kb, k).isPressed; }
        public static bool Down(K k) { var kb = Keyboard.current; return kb != null && Key(kb, k).wasPressedThisFrame; }
#else
        public static Vector2 MousePosition { get { return Input.mousePosition; } }
        public static bool MouseHeld(int b) { return Input.GetMouseButton(b); }
        public static bool MouseDown(int b) { return Input.GetMouseButtonDown(b); }
        public static bool MouseUp(int b) { return Input.GetMouseButtonUp(b); }

        public static float Scroll
        {
            get
            {
                float y = Input.mouseScrollDelta.y;
                return Mathf.Abs(y) < 0.01f ? 0f : Mathf.Sign(y);
            }
        }

        static KeyCode Code(K k)
        {
            switch (k)
            {
                case K.W: return KeyCode.W;
                case K.A: return KeyCode.A;
                case K.S: return KeyCode.S;
                case K.D: return KeyCode.D;
                case K.Up: return KeyCode.UpArrow;
                case K.Down: return KeyCode.DownArrow;
                case K.Left: return KeyCode.LeftArrow;
                case K.Right: return KeyCode.RightArrow;
                case K.Shift: return KeyCode.LeftShift;
                case K.Q: return KeyCode.Q;
                case K.E: return KeyCode.E;
                case K.R: return KeyCode.R;
                case K.M: return KeyCode.M;
                case K.H: return KeyCode.H;
                case K.V: return KeyCode.V;
                case K.P: return KeyCode.P;
                case K.Delete: return KeyCode.Delete;
                case K.Backspace: return KeyCode.Backspace;
                default: return KeyCode.Escape;
            }
        }

        public static bool Held(K k) { return Input.GetKey(Code(k)); }
        public static bool Down(K k) { return Input.GetKeyDown(Code(k)); }
#endif
    }
}
