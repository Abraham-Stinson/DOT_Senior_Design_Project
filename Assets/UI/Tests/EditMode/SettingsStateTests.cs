using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace PirateGame.UI.Tests
{
    public sealed class SettingsStateTests
    {
        private string path;

        [SetUp] public void UseIsolatedFile() =>
            path = Path.Combine(Path.GetTempPath(),"Pirate-Settings-" + Guid.NewGuid().ToString("N") + ".json");

        [TearDown] public void RemoveIsolatedFile()
        {
            File.Delete(path);
            File.Delete(path + ".tmp");
        }

        private sealed class Platform : ISettingsPlatform
        {
            public DisplaySetting Display { get; private set; } = new(new Vector2Int(1920,1080),FullScreenMode.FullScreenWindow);
            public IReadOnlyList<Vector2Int> Resolutions { get; } = new[] { new Vector2Int(1280,720),new Vector2Int(1920,1080) };
            public IReadOnlyList<FullScreenMode> Modes { get; } = new[] { FullScreenMode.FullScreenWindow,FullScreenMode.Windowed };
            public bool VSync { get; private set; }
            public int Fps { get; private set; } = 60;
            public Vector3Int Volume { get; private set; } = Vector3Int.one * 100;
            public bool FallBackToBorderless;
            public void SetDisplay(DisplaySetting value) => Display = FallBackToBorderless
                ? new DisplaySetting(value.Size,FullScreenMode.FullScreenWindow) : value;
            public void SetGraphics(bool vsync,int fps) => (VSync,Fps) = (vsync,fps);
            public void SetVolume(Vector3Int volume) => Volume = volume;
        }

        [Test] public void MissingAndCorruptFilesUseStartupDefaults()
        {
            var platform = new Platform();
            var startupDisplay = platform.Display;
            Assert.AreEqual(Vector3Int.one * 100,SettingsStartup.RestoreDisplayAndGraphics(platform,new SettingsStore(path)));
            Assert.AreEqual(startupDisplay,platform.Display);
            Assert.AreEqual(-1,platform.Fps);
            Assert.IsFalse(platform.VSync);
            Assert.IsFalse(File.Exists(path));
            File.WriteAllText(path,"{invalid");
            LogAssert.Expect(LogType.Warning,new Regex("Settings could not be read"));
            Assert.AreEqual(Vector3Int.one * 100,SettingsStartup.RestoreDisplayAndGraphics(platform,new SettingsStore(path)));
        }

        [Test] public void PartialAndInvalidRecordsUseSupportedValues()
        {
            File.WriteAllText(path,"{\"width\":99999,\"height\":99999,\"displayMode\":123,\"fpsLimit\":240," +
                "\"masterVolume\":-8,\"musicVolume\":185,\"sfxVolume\":\"absent\",\"vsync\":true,\"futureSetting\":1}");
            var platform = new Platform();
            var store = new SettingsStore(path);
            Assert.AreEqual(new Vector3Int(0,100,100),SettingsStartup.RestoreDisplayAndGraphics(platform,store));
            Assert.AreEqual(new DisplaySetting(new Vector2Int(1280,720),FullScreenMode.Windowed),platform.Display);
            Assert.AreEqual(-1,platform.Fps);
            Assert.IsTrue(platform.VSync);
            store.SaveOptions(platform.VSync,platform.Fps,new Vector3Int(0,100,100));
            Assert.AreEqual(1,new SettingsStore(path).Integer("futureSetting"));
        }

        [Test] public void UnconfirmedDisplayNeverReplacesTheStartupBaseline()
        {
            var platform = new Platform();
            var baseline = platform.Display;
            var state = new SettingsState(platform,new SettingsStore(path));
            state.Change(0,0,-1);
            state.Change(0,1,1);
            state.Apply(10);
            Assert.AreNotEqual(baseline,platform.Display);
            var reopened = new SettingsStore(path);
            Assert.IsNull(reopened.Integer("width"));
            // Keep the simulated graphics device at the trial geometry to model Unity remembering it at shutdown.
            SettingsStartup.RestoreDisplayAndGraphics(platform,reopened);
            Assert.AreEqual(baseline,platform.Display);
            state.ResolveDisplay(false);
            state.Change(0,1,1);
            state.Apply(30);
            state.Tick(45);
            Assert.IsNull(new SettingsStore(path).Integer("displayMode"));
            Assert.AreEqual(baseline,platform.Display);
        }

        [Test] public void SevenAcceptedSettingsReloadAndDefaultsKeepDisplaySafety()
        {
            var platform = new Platform();
            var state = new SettingsState(platform,new SettingsStore(path));
            state.Change(0,0,-1);
            state.Change(1,1,1);
            state.Change(1,0,1);
            state.Change(2,0,-1);
            state.Change(2,1,-1);
            state.Change(2,1,-1);
            state.Change(2,2,-1);
            state.Change(2,2,-1);
            state.Change(2,2,-1);
            state.Apply(0);
            state.ResolveDisplay(true);
            var applied = platform.Display;
            var reloadedPlatform = new Platform();
            var store = new SettingsStore(path);
            Assert.AreEqual(new Vector3Int(95,90,85),SettingsStartup.RestoreDisplayAndGraphics(reloadedPlatform,store));
            Assert.AreEqual(applied,reloadedPlatform.Display);
            Assert.IsTrue(reloadedPlatform.VSync);
            Assert.AreEqual(120,reloadedPlatform.Fps);
            state.Change(2,0,-1); // Audible draft should leave the file alone.
            Assert.AreEqual(95,new SettingsStore(path).Integer("masterVolume"));
            state.Defaults();
            state.Apply(10);
            Assert.AreEqual((int)FullScreenMode.FullScreenWindow,new SettingsStore(path).Integer("displayMode"));
            state.ResolveDisplay(false);
            Assert.AreEqual(applied,platform.Display);
            state.Defaults();
            state.Apply(40);
            state.ResolveDisplay(true);
            store = new SettingsStore(path);
            Assert.AreEqual(Vector3Int.one * 100,SettingsStartup.RestoreDisplayAndGraphics(reloadedPlatform,store));
            Assert.AreEqual(FullScreenMode.Windowed,reloadedPlatform.Display.Mode);
            Assert.AreEqual(applied.Size,reloadedPlatform.Display.Size);
            Assert.IsFalse(reloadedPlatform.VSync);
            Assert.AreEqual(-1,reloadedPlatform.Fps);
        }

        [Test] public void KeepUsesActualDisplayWhenThePlayerFallsBack()
        {
            var platform = new Platform { FallBackToBorderless = true };
            var state = new SettingsState(platform);
            state.Change(0,1,1);
            state.Apply(0);
            Assert.IsTrue(state.Confirming);
            state.ResolveDisplay(true);
            Assert.AreEqual(FullScreenMode.FullScreenWindow,state.Display.Mode);
            Assert.IsFalse(state.Dirty);
        }

        [Test] public void DisplayModesAndResolutionsRestoreOnCancelOrTimeout()
        {
            var platform = new Platform();
            var baseline = platform.Display;
            var state = new SettingsState(platform);
            state.Change(0,0,-1);
            state.Change(0,1,1);
            Assert.AreEqual(baseline,platform.Display);
            state.Apply(10);
            Assert.AreEqual(15,state.Remaining(10));
            Assert.AreEqual(new Vector2Int(1280,720),platform.Display.Size);
            Assert.AreEqual(FullScreenMode.Windowed,platform.Display.Mode);
            state.Tick(24.9);
            Assert.IsTrue(state.Confirming);
            state.Tick(25);
            Assert.AreEqual(baseline,platform.Display);
            state.Change(0,1,1);
            state.Apply(30);
            state.ResolveDisplay(true);
            Assert.AreEqual(FullScreenMode.Windowed,platform.Display.Mode);
            state.Change(0,1,1);
            state.Apply(40);
            state.ResolveDisplay(false);
            Assert.AreEqual(FullScreenMode.Windowed,platform.Display.Mode);
        }

        [Test] public void GraphicsAndAudioSeparateDraftFromCommittedValues()
        {
            var platform = new Platform();
            var state = new SettingsState(platform);
            state.Change(1,1,1);
            state.Change(1,0,1);
            state.Change(1,1,1);
            Assert.IsFalse(state.CanChange(1,1));
            state.Apply(0);
            Assert.AreEqual(120,platform.Fps);
            Assert.IsTrue(platform.VSync);
            state.Change(1,0,1);
            state.Apply(0);
            Assert.IsFalse(platform.VSync);
            Assert.AreEqual(120,platform.Fps);
            state.Change(2,1,-1);
            Assert.AreEqual(new Vector3Int(100,95,100),platform.Volume);
            state.Close();
            Assert.AreEqual(Vector3Int.one * 100,platform.Volume);
            state.Defaults();
            Assert.IsTrue(state.Dirty);
            state.Apply(0);
            Assert.IsTrue(state.Confirming);
            state.Close();
            Assert.AreEqual(FullScreenMode.FullScreenWindow,platform.Display.Mode);
        }

        [Test] public void SupportedResolutionsAreUniqueAndAudioZeroIsFinite()
        {
            CollectionAssert.AreEqual(new[] { new Vector2Int(1280,720),new Vector2Int(1920,1080) },
                UnitySettingsPlatform.SupportedResolutions(new[]
                {
                    new Vector2Int(1920,1080),Vector2Int.zero,new Vector2Int(1280,720),new Vector2Int(1920,1080)
                }));
            Assert.AreEqual(-80f,SettingsAudioRoute.ToDecibels(0));
            Assert.AreEqual(0f,SettingsAudioRoute.ToDecibels(100));
        }
    }
}
