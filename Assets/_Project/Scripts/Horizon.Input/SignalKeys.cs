using UnityEngine.InputSystem;

namespace Horizon.Input
{
    /// <summary>The indicators and the horn. Q and E, H, and on a gamepad the cross and the left stick's click.</summary>
    public static class SignalKeys
    {
        public static bool LeftPressed =>
            (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
            || (Gamepad.current != null && Gamepad.current.dpad.left.wasPressedThisFrame);

        public static bool RightPressed =>
            (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            || (Gamepad.current != null && Gamepad.current.dpad.right.wasPressedThisFrame);

        public static bool HornHeld =>
            (Keyboard.current != null && Keyboard.current.hKey.isPressed)
            || (Gamepad.current != null && Gamepad.current.leftStickButton.isPressed);
    }
}
