using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace PirateGame.UI
{
    internal sealed class SettingsStartup : MonoBehaviour
    {
        internal static UnitySettingsPlatform Platform { get; private set; }
        internal static SettingsStore Store { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            Platform = new UnitySettingsPlatform();
            Store = new SettingsStore(Application.isEditor ? null :
                Path.Combine(Application.persistentDataPath,"Settings","settings.json"));
            var runtime = new GameObject("Settings Startup");
            DontDestroyOnLoad(runtime);
            runtime.AddComponent<SettingsStartup>();
        }

        // Start runs after the window and mixer are available. Applying earlier can be overwritten by Unity's startup window settings.
        private void Start() => Platform.SetVolume(RestoreDisplayAndGraphics(Platform,Store,Platform.RestoreDisplay));

        private void Update() => Platform.TickDisplay();

        internal static Vector3Int RestoreDisplayAndGraphics(ISettingsPlatform platform,SettingsStore store,
            Action<DisplaySetting> applyDisplay = null)
        {
            if (ReadDisplay(platform,store) is { } display) (applyDisplay ?? platform.SetDisplay)(display);
            return RestoreOptions(platform,store);
        }

        private static DisplaySetting? ReadDisplay(ISettingsPlatform platform,SettingsStore store)
        {
            var savedDisplay = store.StartupDisplay();
            if (savedDisplay.width == null && savedDisplay.height == null && savedDisplay.mode == null) return null;
            var current = platform.Display;
            var size = current.Size;
            if (savedDisplay.width is int width && savedDisplay.height is int height)
            {
                var requested = new Vector2Int(width,height);
                var available = platform.Resolutions;
                if (available.Contains(requested)) size = requested;
                else if (available.Count > 0)
                {
                    size = available.LastOrDefault(item => item.x <= 1280 && item.y <= 720);
                    if (size == Vector2Int.zero) size = available[0];
                }
            }

            var mode = current.Mode;
            if (savedDisplay.mode is int modeValue)
                mode = platform.Modes.Contains((FullScreenMode)modeValue) ? (FullScreenMode)modeValue : FullScreenMode.Windowed;
            return size.x > 0 && size.y > 0 ? new DisplaySetting(size,mode) : null;
        }

        private static Vector3Int RestoreOptions(ISettingsPlatform platform,SettingsStore store)
        {
            int fps = store.Integer("fpsLimit") ?? SettingsState.DefaultFps;
            if (!SettingsState.FpsLimits.Contains(fps)) fps = SettingsState.DefaultFps;
            platform.SetGraphics(store.Boolean("vsync") ?? SettingsState.DefaultVSync,fps);
            return new Vector3Int(
                Volume(store,"masterVolume"),Volume(store,"musicVolume"),Volume(store,"sfxVolume"));
        }

        private static int Volume(SettingsStore store,string key) =>
            Mathf.Clamp(store.Integer(key) ?? SettingsState.DefaultVolume,0,100);
    }
}
