#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace PirateGame.Gameplay
{
    internal static class CompetitiveMapTestMenu
    {
        private const string MenuPath = "Tools/Gameplay/Test Competitive_01 (Local PvP)";

        [MenuItem(MenuPath, true)]
        private static bool CanLaunch() => EditorApplication.isPlaying &&
            LocalPvpDevices.EditorKeyboardPair()?.Complete == true &&
            Object.FindFirstObjectByType<BattleLaunchService>() is { Busy: false };

        [MenuItem(MenuPath)]
        private static void Launch()
        {
            var launch = Object.FindFirstObjectByType<BattleLaunchService>();
            if (!EditorApplication.isPlaying || !launch || launch.Busy ||
                LocalPvpDevices.EditorKeyboardPair()?.Complete != true) return;

            // Give both test seats the same hand without changing Campaign progress or the Editor unlock setting.
            ushort hand = (ushort)(BattleCards.Starters | BattleCards.EncodeSlot(BattleCards.Shield, 3, true));
            launch.LaunchOffline(new BattleLaunchContext(BattleMode.LocalPvP, 0, 0, hand, hand,
                mapId: BattleLaunchContext.CompetitiveMap, campaignVictory: 2));
        }
    }
}
#endif
