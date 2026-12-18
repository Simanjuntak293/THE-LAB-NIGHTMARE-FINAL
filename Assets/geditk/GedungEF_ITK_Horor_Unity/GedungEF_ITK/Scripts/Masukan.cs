// Gedung E & F ITK - pembacaan input yang jalan di Input Manager lama MAUPUN Input System baru.
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace GedungE
{
    public static class Masukan
    {
        public static Vector2 Gerak()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return Vector2.zero;
            float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
            float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
#else
            return Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
#endif
        }

        public static Vector2 Mouse()
        {
#if ENABLE_INPUT_SYSTEM
            var m = UnityEngine.InputSystem.Mouse.current;
            return m == null ? Vector2.zero : m.delta.ReadValue() * 0.1f;
#else
            return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
#endif
        }

        public static bool Lari()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current; return k != null && k.leftShiftKey.isPressed;
#else
            return Input.GetKey(KeyCode.LeftShift);
#endif
        }

        public static bool Ditekan(KeyCode kode)
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return false;
            switch (kode)
            {
                case KeyCode.E: return k.eKey.wasPressedThisFrame;
                case KeyCode.T: return k.tKey.wasPressedThisFrame;
                case KeyCode.L: return k.lKey.wasPressedThisFrame;
                case KeyCode.H: return k.hKey.wasPressedThisFrame;
                case KeyCode.Space: return k.spaceKey.wasPressedThisFrame;
                case KeyCode.Escape: return k.escapeKey.wasPressedThisFrame;
                case KeyCode.V: return k.vKey.wasPressedThisFrame;
                case KeyCode.R: return k.rKey.wasPressedThisFrame;
                case KeyCode.F: return k.fKey.wasPressedThisFrame;
                case KeyCode.F9: return k.f9Key.wasPressedThisFrame;
                case KeyCode.F10: return k.f10Key.wasPressedThisFrame;
                default: return false;
            }
#else
            return Input.GetKeyDown(kode);
#endif
        }

        /// tombol sedang ditahan (rem tangan Spasi, Shift)
        public static bool Ditahan(KeyCode kode)
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return false;
            switch (kode)
            {
                case KeyCode.Space: return k.spaceKey.isPressed;
                case KeyCode.LeftShift: return k.leftShiftKey.isPressed;
                default: return false;
            }
#else
            return Input.GetKey(kode);
#endif
        }

        public static bool KlikKiri()
        {
#if ENABLE_INPUT_SYSTEM
            var m = UnityEngine.InputSystem.Mouse.current; return m != null && m.leftButton.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown(0);
#endif
        }
    }
}
