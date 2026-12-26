using UnityEngine;

namespace Stutterless
{
    /// <summary>Hem yeni Input System hem eski Input Manager ile çalışan klavye okuması.</summary>
    public static class Keys
    {
#if ENABLE_INPUT_SYSTEM
        static UnityEngine.InputSystem.Keyboard K { get { return UnityEngine.InputSystem.Keyboard.current; } }
        public static bool Space { get { return K != null && K.spaceKey.isPressed; } }
        public static bool C { get { return K != null && K.cKey.isPressed; } }
        public static bool V { get { return K != null && K.vKey.isPressed; } }
        public static bool Shift { get { return K != null && (K.leftShiftKey.isPressed || K.rightShiftKey.isPressed); } }
        public static bool EscapeDown { get { return K != null && K.escapeKey.wasPressedThisFrame; } }
#else
        public static bool Space { get { return Input.GetKey(KeyCode.Space); } }
        public static bool C { get { return Input.GetKey(KeyCode.C); } }
        public static bool V { get { return Input.GetKey(KeyCode.V); } }
        public static bool Shift { get { return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift); } }
        public static bool EscapeDown { get { return Input.GetKeyDown(KeyCode.Escape); } }
#endif
    }
}
