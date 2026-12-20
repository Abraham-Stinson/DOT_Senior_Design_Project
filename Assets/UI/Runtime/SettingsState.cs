using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PirateGame.UI
{
    internal readonly struct DisplaySetting : IEquatable<DisplaySetting>
    {
        public readonly Vector2Int Size;
        public readonly FullScreenMode Mode;
        public DisplaySetting(Vector2Int size, FullScreenMode mode) => (Size,Mode) = (size,mode);
        public bool Equals(DisplaySetting other) => Size == other.Size && Mode == other.Mode;
    }

    internal interface ISettingsPlatform
    {
        DisplaySetting Display { get; }
        IReadOnlyList<Vector2Int> Resolutions { get; }
        IReadOnlyList<FullScreenMode> Modes { get; }
        bool VSync { get; }
        int Fps { get; }
        Vector3Int Volume { get; }
        void SetDisplay(DisplaySetting value);
        void SetGraphics(bool vsync, int fps);
        void SetVolume(Vector3Int volume);
    }

    internal sealed class UnitySettingsPlatform : ISettingsPlatform
    {
        private DisplaySetting? editorDisplay;
        private DisplaySetting? pendingSize;
        private double retryAt;
        private bool retryStartupMode;
        private int fps = Application.targetFrameRate;
        public DisplaySetting Display => editorDisplay ??
            new DisplaySetting(new Vector2Int(Screen.width,Screen.height),Screen.fullScreenMode);
        public bool VSync => QualitySettings.vSyncCount != 0;
        public int Fps => fps;
        public Vector3Int Volume => new(Mathf.RoundToInt(AudioListener.volume * 100),
            SettingsAudioRoute.MusicVolume,SettingsAudioRoute.SfxVolume);
        public IReadOnlyList<Vector2Int> Resolutions =>
            SupportedResolutions(Screen.resolutions.Select(item => new Vector2Int(item.width,item.height)));
        public IReadOnlyList<FullScreenMode> Modes => Application.platform is RuntimePlatform.WindowsPlayer or RuntimePlatform.WindowsEditor
            ? new[] { FullScreenMode.ExclusiveFullScreen,FullScreenMode.FullScreenWindow,FullScreenMode.Windowed }
            : new[] { FullScreenMode.FullScreenWindow,FullScreenMode.Windowed };

        internal static Vector2Int[] SupportedResolutions(IEnumerable<Vector2Int> sizes) =>
            sizes.Where(size => size.x > 0 && size.y > 0).Distinct().OrderBy(size => size.x)
                .ThenBy(size => size.y).ToArray();

        public void SetDisplay(DisplaySetting value)
        {
            if (Application.isEditor) { editorDisplay = value; return; }
            retryStartupMode = false;
            pendingSize = value.Mode != Screen.fullScreenMode ? value : null;
            retryAt = Time.realtimeSinceStartupAsDouble + .25;
            Screen.SetResolution(value.Size.x,value.Size.y,value.Mode);
        }

        internal void RestoreDisplay(DisplaySetting value)
        {
            SetDisplay(value);
            if (Application.isEditor) return;
            pendingSize = value;
            retryStartupMode = true;
        }

        internal void TickDisplay()
        {
            if (pendingSize is not { } request || Time.realtimeSinceStartupAsDouble < retryAt) return;
            // Some Windows mode transitions first resize to the desktop before honoring a window size.
            // Retry the dimensions once the requested mode is active, and never revive a superseded trial.
            if (Screen.fullScreenMode != request.Mode)
            {
                if (retryStartupMode)
                {
                    retryStartupMode = false;
                    retryAt = Time.realtimeSinceStartupAsDouble + .25;
                    Screen.SetResolution(request.Size.x,request.Size.y,request.Mode);
                    return;
                }
                if (Time.realtimeSinceStartupAsDouble < retryAt + .35) return;
            }
            pendingSize = null;
            if (Screen.fullScreenMode == request.Mode && (Screen.width != request.Size.x || Screen.height != request.Size.y))
                Screen.SetResolution(request.Size.x,request.Size.y,request.Mode);
        }

        public void SetGraphics(bool vsync, int limit)
        {
            fps = limit;
            QualitySettings.vSyncCount = vsync ? 1 : 0;
            Application.targetFrameRate = vsync ? -1 : limit;
        }

        public void SetVolume(Vector3Int volume)
        {
            AudioListener.volume = volume.x / 100f;
            SettingsAudioRoute.SetVolumes(volume.y,volume.z);
        }
    }

    internal sealed class SettingsState
    {
        internal const double ConfirmationSeconds = 15;
        internal const int DefaultFps = -1;
        internal const bool DefaultVSync = false;
        internal const int DefaultVolume = 100;
        internal static readonly int[] FpsLimits = { 30,60,120,144,-1 };
        internal static readonly string[][] Labels =
        {
            new[] { "Resolution","Display Mode" },
            new[] { "VSync","FPS Limit" },
            new[] { "Master Volume","Music Volume","SFX Volume" }
        };
        private readonly ISettingsPlatform platform;
        private readonly SettingsStore store;
        internal DisplaySetting Display { get; private set; }
        internal bool VSync { get; private set; }
        internal int Fps { get; private set; }
        internal Vector3Int Audio { get; private set; }
        private DisplaySetting appliedDisplay;
        private bool appliedVSync;
        private int appliedFps;
        private Vector3Int appliedAudio;
        private double? expiresAt;
        internal bool Confirming => expiresAt.HasValue;
        internal bool Dirty => !Display.Equals(appliedDisplay) || VSync != appliedVSync || Fps != appliedFps || Audio != appliedAudio;

        internal SettingsState(ISettingsPlatform platform,SettingsStore store = null)
        {
            this.platform = platform;
            this.store = store;
            Display = appliedDisplay = platform.Display;
            VSync = appliedVSync = platform.VSync;
            Fps = appliedFps = platform.Fps;
            Audio = appliedAudio = platform.Volume;
        }

        internal bool CanChange(int page, int row) => page switch
        {
            0 when row == 0 => platform.Resolutions.Count > (platform.Resolutions.Contains(Display.Size) ? 1 : 0),
            0 => platform.Modes.Count > 1,
            1 when row == 1 => !VSync,
            _ => true
        };

        internal string Value(int page, int row) => page switch
        {
            0 when row == 0 => $"{Display.Size.x} × {Display.Size.y}",
            0 => Display.Mode switch
            {
                FullScreenMode.ExclusiveFullScreen => "Fullscreen",
                FullScreenMode.FullScreenWindow => "Borderless",
                FullScreenMode.Windowed => "Windowed",
                _ => Display.Mode.ToString()
            },
            1 when row == 0 => VSync ? "On" : "Off",
            1 => Fps <= 0 ? "Unlimited" : $"{Fps} FPS",
            _ => $"{Audio[row]}%"
        };

        internal void Change(int page, int row, int direction)
        {
            if (Confirming || !CanChange(page,row)) return;
            switch (page)
            {
                case 0 when row == 0:
                    var resolutions = platform.Resolutions;
                    Display = new DisplaySetting(Step(resolutions,Display.Size,direction),Display.Mode);
                    break;
                case 0:
                    Display = new DisplaySetting(Display.Size,Step(platform.Modes,Display.Mode,direction));
                    break;
                case 1 when row == 0:
                    VSync = !VSync;
                    break;
                case 1:
                    Fps = Step(FpsLimits,Fps,direction);
                    break;
                case 2:
                    var volume = Audio;
                    volume[row] = Mathf.Clamp(volume[row] + direction * 5,0,100);
                    Audio = volume;
                    platform.SetVolume(Audio);
                    break;
            }
        }

        private static T Step<T>(IReadOnlyList<T> options, T value, int direction)
        {
            int index = -1;
            for (int i = 0; i < options.Count; i++)
                if (EqualityComparer<T>.Default.Equals(options[i],value)) { index = i; break; }
            return options[index < 0 ? (direction > 0 ? 0 : options.Count - 1) :
                (index + direction + options.Count) % options.Count];
        }

        internal void Defaults()
        {
            if (Confirming) return;
            Display = new DisplaySetting(appliedDisplay.Size,FullScreenMode.Windowed);
            VSync = DefaultVSync;
            Fps = DefaultFps;
            Audio = Vector3Int.one * DefaultVolume;
            platform.SetVolume(Audio);
        }

        internal void Apply(double now)
        {
            if (Confirming || !Dirty) return;
            if (VSync != appliedVSync || Fps != appliedFps) platform.SetGraphics(VSync,Fps);
            (appliedVSync,appliedFps,appliedAudio) = (VSync,Fps,Audio);
            store?.SaveOptions(VSync,Fps,Audio);
            if (Display.Equals(appliedDisplay)) return;
            bool sizeSupported = Display.Size == appliedDisplay.Size || platform.Resolutions.Contains(Display.Size);
            bool modeSupported = Display.Mode == appliedDisplay.Mode || platform.Modes.Contains(Display.Mode);
            if (!sizeSupported || !modeSupported) { Display = appliedDisplay; return; }
            if (store != null && !store.ProtectDisplay(appliedDisplay)) { Display = appliedDisplay; return; }
            platform.SetDisplay(Display);
            expiresAt = now + ConfirmationSeconds;
        }

        internal int Remaining(double now) => expiresAt is { } end ? Math.Max(0,(int)Math.Ceiling(end - now)) : 0;

        internal void Tick(double now)
        {
            if (Confirming && Remaining(now) == 0) ResolveDisplay(false);
        }

        internal void ResolveDisplay(bool keep)
        {
            if (!Confirming) return;
            expiresAt = null;
            if (keep)
            {
                appliedDisplay = Display = platform.Display;
                store?.SaveDisplay(appliedDisplay);
            }
            else
            {
                platform.SetDisplay(appliedDisplay);
                Display = appliedDisplay;
            }
        }

        internal void Close()
        {
            ResolveDisplay(false);
            if (Audio != appliedAudio) platform.SetVolume(appliedAudio);
            Audio = appliedAudio;
            Display = appliedDisplay;
            VSync = appliedVSync;
            Fps = appliedFps;
        }
    }
}
