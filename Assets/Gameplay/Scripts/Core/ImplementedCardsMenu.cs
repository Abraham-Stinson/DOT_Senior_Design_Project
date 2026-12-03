#if UNITY_EDITOR
using UnityEditor;

namespace PirateGame.Gameplay
{
    internal static class ImplementedCardsMenu
    {
        const string Path = "Tools/Gameplay/Unlock All Implemented Cards";

        [MenuItem(Path)]
        static void Toggle() => BattleCards.EditorUnlockEnabled = !BattleCards.EditorUnlockEnabled;

        [MenuItem(Path, true)]
        static bool ShowCheck()
        {
            Menu.SetChecked(Path, BattleCards.EditorUnlockEnabled);
            return true;
        }
    }
}
#endif
