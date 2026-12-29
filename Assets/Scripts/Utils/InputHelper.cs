using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BubbleShooter3D
{
    /// <summary>
    /// Satu pintu untuk input. Otomatis memakai Input System baru atau Input Manager lama,
    /// tergantung pengaturan Project Settings > Player > Active Input Handling.
    /// </summary>
    public static class InputHelper
    {
        public static Vector2 PointerPosition
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
                return Input.mousePosition;
#endif
            }
        }

        /// <summary>Klik kiri (tembak).</summary>
        public static bool FirePressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
                return Input.GetMouseButtonDown(0);
#endif
            }
        }

        /// <summary>Klik kanan atau Spasi (tukar warna bola).</summary>
        public static bool SwapPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                bool mouse = Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
                bool key = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
                return mouse || key;
#else
                return Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Space);
#endif
            }
        }

        /// <summary>ESC atau P (pause).</summary>
        public static bool PausePressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null &&
                       (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.pKey.wasPressedThisFrame);
#else
                return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
#endif
            }
        }
    }
}
