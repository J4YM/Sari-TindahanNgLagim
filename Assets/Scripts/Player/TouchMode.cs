using UnityEngine;
using UnityEngine.InputSystem;

namespace Tindahan.Player
{
    /// <summary>
    /// Is the player using a touch screen right now? Decided by what they last used, not by the device model,
    /// so it also works in the Unity Device Simulator and on touch laptops:
    ///   - starts as "touch" if a touch screen exists,
    ///   - a finger tap switches to touch, a keyboard key switches to keyboard + mouse.
    /// Use TouchMode.IsTouch to choose between "[E] Serve" and "Serve", show the joystick, and so on.
    /// </summary>
    public static class TouchMode
    {
        private static bool touch;
        private static bool started;
        private static int lastFrame = -1;

        public static bool IsTouch
        {
            get
            {
                if (lastFrame != Time.frameCount) { lastFrame = Time.frameCount; Poll(); }
                return touch;
            }
        }

        private static void Poll()
        {
            if (!started) { started = true; touch = Application.isMobilePlatform || Touchscreen.current != null; }

            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) touch = true;
            else if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) touch = false;
        }
    }
}
