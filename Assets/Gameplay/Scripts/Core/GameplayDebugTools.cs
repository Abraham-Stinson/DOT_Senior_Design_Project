namespace PirateGame.Gameplay
{
    internal static class GameplayDebugTools
    {
        internal const string CommandLineFlag = "-enable-gameplay-debug-tools";

#if UNITY_EDITOR
        const string PreferenceKey = "UntitledPirateGame.EnableGameplayDebugTools";
        const string MenuPath = "Tools/Gameplay/Enable Gameplay Debug Tools";

        internal static bool Enabled
        {
            get => UnityEditor.SessionState.GetBool(PreferenceKey, false);
            set => UnityEditor.SessionState.SetBool(PreferenceKey, value);
        }

        [UnityEditor.MenuItem(MenuPath)]
        static void Toggle() => Enabled = !Enabled;

        [UnityEditor.MenuItem(MenuPath, true)]
        static bool ValidateToggle()
        {
            UnityEditor.Menu.SetChecked(MenuPath, Enabled);
            return true;
        }
#elif DEVELOPMENT_BUILD
        internal static bool Enabled { get; } =
            System.Array.IndexOf(System.Environment.GetCommandLineArgs(), CommandLineFlag) >= 0;
#else
        internal static bool Enabled => false;
#endif
    }
}
