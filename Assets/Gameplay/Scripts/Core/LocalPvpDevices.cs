using UnityEngine;
using UnityEngine.InputSystem;

namespace PirateGame.Gameplay
{
    // Preparation assigns physical devices. The launch context receives a copy of the assignments.
    public sealed class LocalPvpDevices
    {
        readonly InputDevice[] devices = new InputDevice[2];
        bool sharedKeyboard;

        public static bool AllowSharedKeyboard
        {
#if UNITY_EDITOR
            get => UnityEditor.SessionState.GetBool("PirateGame.SharedLocalPvpKeyboard", false);
            set => UnityEditor.SessionState.SetBool("PirateGame.SharedLocalPvpKeyboard", value);
#else
            get => false;
#endif
        }

        public InputDevice Device(int seat) => devices[seat] is { added: true, enabled: true } device &&
            (seat == 0 || !sharedKeyboard || AllowSharedKeyboard && devices[0] == device) ? device : null;
        public bool Complete => Device(0) != null && Device(1) != null;
        internal bool UsesGamepad(int seat) => devices[seat] is Gamepad;
        public bool ArrowKeys(int seat) => seat == 1 && sharedKeyboard && Device(1) is Keyboard;

        public bool TryAssign(int seat, InputDevice device)
        {
            if (devices[seat] != null || device is not { added: true, enabled: true }) return false;
            if (device is Keyboard)
            {
                if (seat == 1 && (!AllowSharedKeyboard || Device(0) != device)) return false;
            }
            else if (device is not Gamepad || devices[1 - seat] == device) return false;
            devices[seat] = device;
            if (seat == 1) sharedKeyboard = device is Keyboard;
            return true;
        }

        public int Remove(InputDevice device)
        {
            if (device == null) return 0;
            int removed = 0;
            for (int seat = 0; seat < devices.Length; seat++)
            {
                if (devices[seat] != device) continue;
                devices[seat] = null;
                removed |= 1 << seat;
            }
            if ((removed & 2) != 0) sharedKeyboard = false;
            return removed;
        }

        public int RemoveUnavailable()
        {
            int removed = 0;
            if (sharedKeyboard && !AllowSharedKeyboard) { devices[1] = null; sharedKeyboard = false; removed |= 2; }
            for (int seat = 0; seat < devices.Length; seat++)
                if (Device(seat) == null) removed |= Remove(devices[seat]);
            return removed;
        }

        internal LocalPvpDevices Snapshot()
        {
            var result = new LocalPvpDevices { sharedKeyboard = sharedKeyboard };
            result.devices[0] = devices[0];
            result.devices[1] = devices[1];
            return result;
        }

        internal static LocalPvpDevices EditorKeyboardPair()
        {
            if (!AllowSharedKeyboard || Keyboard.current == null) return null;
            var result = new LocalPvpDevices();
            result.TryAssign(0, Keyboard.current);
            result.TryAssign(1, Keyboard.current);
            return result;
        }

        public static Vector2 Movement(Gamepad pad)
        {
            if (pad == null) return Vector2.zero;
            Vector2 dpad = pad.dpad.ReadValue();
            return dpad != Vector2.zero ? dpad : pad.leftStick.ReadValue();
        }

        public static bool Up(Gamepad pad) => pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame;
        public static bool Down(Gamepad pad) => pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame;
        public static bool Left(Gamepad pad) => pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame;
        public static bool Right(Gamepad pad) => pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame;
    }
}
