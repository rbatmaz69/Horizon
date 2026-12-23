using UnityEngine.InputSystem;

namespace Horizon.Input
{
    /// <summary>What racing adds to the controls: the bottle, the gears and the way back to the road.</summary>
    public static class RaceKeys
    {
        public static bool NitroHeld =>
            TouchControlState.Nitro
            || (Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed)
            || (Gamepad.current != null && Gamepad.current.buttonEast.isPressed);

        public static bool ShiftUpPressed =>
            (Keyboard.current != null && Keyboard.current.periodKey.wasPressedThisFrame)
            || (Gamepad.current != null && Gamepad.current.rightShoulder.wasPressedThisFrame);

        public static bool ShiftDownPressed =>
            (Keyboard.current != null && Keyboard.current.commaKey.wasPressedThisFrame)
            || (Gamepad.current != null && Gamepad.current.leftShoulder.wasPressedThisFrame);

        public static bool ResetPressed =>
            (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            || (Gamepad.current != null && Gamepad.current.selectButton.wasPressedThisFrame);

        /// <summary>Flashes the lamps at a rival: come on, then.</summary>
        public static bool FlashPressed =>
            (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
            || (Gamepad.current != null && Gamepad.current.dpad.up.wasPressedThisFrame);
    }
}
