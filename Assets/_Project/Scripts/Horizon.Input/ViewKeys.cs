using UnityEngine.InputSystem;

namespace Horizon.Input
{
    /// <summary>The camera keys. Apart from <see cref="IDriveInput"/>, because the car has no use for them.</summary>
    public static class ViewKeys
    {
        public static bool NextPressed =>
            (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
            || (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame);

        public static bool LookBackHeld =>
            (Keyboard.current != null && Keyboard.current.bKey.isPressed)
            || (Gamepad.current != null && Gamepad.current.rightStickButton.isPressed);
    }
}
