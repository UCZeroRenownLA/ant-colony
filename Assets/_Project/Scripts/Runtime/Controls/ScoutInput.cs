using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM && ANTS_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace AntColony.Controls
{
    /// <summary>
    /// Reads the player's controls. Works with the Input System package (preferred) or the legacy Input Manager,
    /// whichever the project's Active Input Handling setting enables.
    /// </summary>
    public static class ScoutInput
    {
        /// <summary>WASD / arrow steering in screen axes (x right, y up).</summary>
        public static Vector2 Move()
        {
            float x = 0, y = 0;
#if ENABLE_INPUT_SYSTEM && ANTS_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1;
                if (k.wKey.isPressed || k.upArrowKey.isPressed) y += 1;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) y -= 1;
            }
            var pad = Gamepad.current;
            if (pad != null && x == 0 && y == 0)
            {
                Vector2 s = pad.leftStick.ReadValue();
                if (s.sqrMagnitude > 0.04f) { x = s.x; y = s.y; }
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (UnityEngine.Input.GetKey(KeyCode.D) || UnityEngine.Input.GetKey(KeyCode.RightArrow)) x += 1;
            if (UnityEngine.Input.GetKey(KeyCode.A) || UnityEngine.Input.GetKey(KeyCode.LeftArrow)) x -= 1;
            if (UnityEngine.Input.GetKey(KeyCode.W) || UnityEngine.Input.GetKey(KeyCode.UpArrow)) y += 1;
            if (UnityEngine.Input.GetKey(KeyCode.S) || UnityEngine.Input.GetKey(KeyCode.DownArrow)) y -= 1;
#endif
            return new Vector2(x, y);
        }

        /// <summary>True while the mouse button or a finger is held on the yard (not on the HUD).</summary>
        public static bool PointerHeld(out Vector2 screenPosition)
        {
            screenPosition = default;
            bool held = false;
#if ENABLE_INPUT_SYSTEM && ANTS_INPUT_SYSTEM
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed)
            {
                held = true;
                screenPosition = touch.primaryTouch.position.ReadValue();
            }
            else if (Mouse.current != null && Mouse.current.leftButton.isPressed)
            {
                held = true;
                screenPosition = Mouse.current.position.ReadValue();
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (UnityEngine.Input.GetMouseButton(0))
            {
                held = true;
                screenPosition = UnityEngine.Input.mousePosition;
            }
#endif
            if (held && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) held = false;
            return held;
        }

        public static bool RallyPressed() => Pressed(KeyCode.R);
        public static bool MarchPressed() => Pressed(KeyCode.F);
        public static bool PausePressed() => Pressed(KeyCode.P);
        public static bool ScentPressed() => Pressed(KeyCode.T);

        static bool Pressed(KeyCode code)
        {
#if ENABLE_INPUT_SYSTEM && ANTS_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return false;
            switch (code)
            {
                case KeyCode.R: return k.rKey.wasPressedThisFrame;
                case KeyCode.F: return k.fKey.wasPressedThisFrame;
                case KeyCode.P: return k.pKey.wasPressedThisFrame;
                case KeyCode.T: return k.tKey.wasPressedThisFrame;
                default: return false;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            return UnityEngine.Input.GetKeyDown(code);
#else
            return false;
#endif
        }
    }
}
