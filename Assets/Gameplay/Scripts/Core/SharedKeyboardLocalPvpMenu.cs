#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace PirateGame.Gameplay
{
    internal static class SharedKeyboardLocalPvpMenu
    {
        private const string Path = "Tools/Gameplay/Allow Shared Keyboard Local PvP";

        [MenuItem(Path)]
        static void Toggle()
        {
            LocalPvpDevices.AllowSharedKeyboard = !LocalPvpDevices.AllowSharedKeyboard;
            Debug.Log($"[Local PvP] Shared keyboard {(LocalPvpDevices.AllowSharedKeyboard ? "enabled" : "disabled")} in this Editor session.");
        }

        [MenuItem(Path, true)]
        static bool Validate()
        {
            Menu.SetChecked(Path, LocalPvpDevices.AllowSharedKeyboard);
            return true;
        }
    }
}
#endif
