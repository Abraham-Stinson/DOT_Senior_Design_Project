#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using PirateGame.Gameplay;
using PirateGame.Gameplay.Territory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace PirateGame.UI.Tests
{
    public partial class OfflineMatchIntegrationTests
    {
        SettingsMenuView SettingsView => Read<SettingsMenuView>(ui,"settings");

        [UnityTest] public IEnumerator RuntimeSettingsMainMenuUsesDraftsAndMixer()
        {
            var mixer = SettingsAudioRoute.Mixer;
            Assert.IsNotNull(mixer);
            float master = AudioListener.volume;
            bool vsync = QualitySettings.vSyncCount != 0;
            int fps = Application.targetFrameRate;
            try
            {
                Click("settings");
                yield return null;
                Assert.IsTrue(GameObject.Find("Backdrop"));
                var state = SettingsView.State;
                yield return KeyPress(Key.RightArrow,Key.D);
                Assert.AreEqual(1,SettingsView.Category);
                state.Change(1,0,1);
                state.Apply(Time.realtimeSinceStartupAsDouble);
                Assert.AreEqual(state.VSync ? 1 : 0,QualitySettings.vSyncCount);
                Assert.AreEqual(state.VSync ? -1 : state.Fps,Application.targetFrameRate);
                yield return KeyPress(Key.D);
                yield return KeyPress(Key.DownArrow);
                yield return KeyPress(master >= .05f ? Key.LeftArrow : Key.RightArrow);
                Assert.AreNotEqual(master,AudioListener.volume);
                state.Change(2,1,-1);
                Assert.IsTrue(mixer.GetFloat("MusicVolume",out float music));
                Assert.AreEqual(SettingsAudioRoute.ToDecibels(95),music,.01f);
                Assert.IsTrue(mixer.GetFloat("SfxVolume",out float sfx));
                Assert.AreEqual(0f,sfx,.01f);
                var routed = new GameObject("Audio route probe").AddComponent<SettingsAudioRoute>();
                for (int i = 0; i < 19; i++) state.Change(2,1,-1);
                Assert.IsTrue(routed.GetComponent<AudioSource>().mute);
                Assert.AreEqual("Music",routed.GetComponent<AudioSource>().outputAudioMixerGroup.name);
                Object.Destroy(routed.gameObject);
                yield return KeyPress(Key.Escape);
                Assert.AreEqual(Page.MainMenu,ui.Current);
                Assert.AreEqual(master,AudioListener.volume,.006f);
            }
            finally
            {
                AudioListener.volume = master;
                SettingsAudioRoute.SetVolumes(100,100);
                QualitySettings.vSyncCount = vsync ? 1 : 0;
                Application.targetFrameRate = fps;
            }
        }

        static readonly bool[] pausedSettingsModes = { true,false };

        [UnityTest] public IEnumerator RuntimeSettingsPauseKeepsGameplayFrozen(
            [ValueSource(nameof(pausedSettingsModes))] bool campaign)
        {
            if (campaign)
            {
                Click("campaign");
                Click("fight");
                yield return Until(() => Object.FindFirstObjectByType<CampaignIntroduction>() is
                    { CurrentPhase: CampaignIntroduction.Phase.Dialogue },"Campaign dialogue");
                yield return KeyPress(Key.LeftShift);
                yield return Until(() => Object.FindFirstObjectByType<LevelObjectiveOverlay>() is { CanContinue: true },"Campaign objective");
                yield return KeyPress(Key.Space);
                yield return Until(() => ui.launch.IsActive && GameObject.Find("Gameplay presentation"),"Campaign HUD");
            }
            else yield return StartSkirmishResultMatch(false);
            yield return KeyPress(Key.Escape);
            yield return Until(() => GameObject.Find("PauseMenu"),"Pause visible");
            yield return KeyPress(Key.S);
            yield return KeyPress(Key.S);
            yield return KeyPress(Key.Space);
            yield return Until(() => ui.Current == Page.Settings,"Settings from Pause");
            var match = Object.FindFirstObjectByType<BattleMatch>();
            double clock = match.ActiveGameplaySeconds;
            float gold = Economy.GetGold(TerritoryOwner.Blue);
            var state = SettingsView.State;
            var before = state.Display;
            state.Change(0,1,1);
            state.Apply(Time.realtimeSinceStartupAsDouble);
            yield return Until(() => GameObject.Find("Display Confirmation"),"display confirmation while paused");
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.Less(state.Remaining(Time.realtimeSinceStartupAsDouble),15);
            Assert.AreEqual(0,Time.timeScale);
            Assert.AreEqual(clock,match.ActiveGameplaySeconds);
            Assert.AreEqual(gold,Economy.GetGold(TerritoryOwner.Blue));
            if (campaign)
            {
                yield return KeyPress(Key.LeftArrow);
                yield return KeyPress(Key.Space);
                Assert.AreNotEqual(before,state.Display);
            }
            else
            {
                yield return Until(() => !state.Confirming,"15-second paused display rollback",17);
                Assert.AreEqual(before,state.Display);
                Assert.AreEqual(0,Time.timeScale);
                Assert.AreEqual(clock,match.ActiveGameplaySeconds);
            }
            Assert.IsFalse(state.Confirming);
            Assert.AreEqual(Page.Settings,ui.Current);
            yield return KeyPress(Key.Escape);
            Assert.IsTrue(GameObject.Find("PauseMenu"));
            Assert.AreEqual("Settings",EventSystem.current.currentSelectedGameObject.GetComponentInChildren<TMP_Text>().text);
            Assert.AreEqual(0,Time.timeScale);
        }

        [UnityTest] public IEnumerator RuntimeSettingsUsesAssignedLocalGamepad()
        {
            LocalPvpDevices.AllowSharedKeyboard = false;
            var blue = InputSystem.AddDevice<Gamepad>();
            var red = InputSystem.AddDevice<Gamepad>();
            try
            {
                yield return EnterCompetitivePreparation(BattleMode.LocalPvP);
                foreach (var pad in new[] { blue,red })
                    for (int i = 0; i < 3; i++) yield return PadTap(pad,GamepadButton.South);
                yield return Until(() => ui.launch.IsActive && GameObject.Find("Gameplay presentation"),"Assigned pad match");
                yield return PadTap(red,GamepadButton.Start);
                yield return PadTap(red,GamepadButton.DpadDown);
                yield return PadTap(red,GamepadButton.DpadDown);
                yield return PadTap(red,GamepadButton.South);
                yield return Until(() => ui.Current == Page.Settings,"Red pad opens Settings");
                yield return PadTap(blue,GamepadButton.DpadRight);
                Assert.AreEqual(0,SettingsView.Category);
                yield return KeyPress(Key.D,Key.RightArrow);
                Assert.AreEqual(0,SettingsView.Category);
                yield return PadTap(red,GamepadButton.DpadRight);
                Assert.AreEqual(1,SettingsView.Category);
                yield return PadTap(red,GamepadButton.East);
                Assert.IsTrue(GameObject.Find("PauseMenu"));
                Assert.AreEqual(0,Time.timeScale);
            }
            finally
            {
                InputSystem.RemoveDevice(blue);
                InputSystem.RemoveDevice(red);
            }
        }

        [UnityTest] public IEnumerator SettingsPersistenceSurvivesCampaignAndSkirmishScenes()
        {
            var platform = SettingsStartup.Platform;
            var originalAudio = platform.Volume;
            bool originalVSync = platform.VSync;
            int originalFps = platform.Fps;
            try
            {
                Click("settings");
                yield return null;
                var state = SettingsView.State;
                state.Change(2,0,originalAudio.x > 0 ? -1 : 1);
                state.Change(2,1,originalAudio.y > 0 ? -1 : 1);
                state.Change(2,2,originalAudio.z > 0 ? -1 : 1);
                if (state.VSync) state.Change(1,0,1);
                while (state.Fps != 144) state.Change(1,1,1);
                state.Change(1,0,1);
                state.Apply(Time.realtimeSinceStartupAsDouble);
                var expected = state.Audio;
                yield return KeyPress(Key.Escape);

                yield return Launch(BattleMode.Campaign);
                yield return VerifyPausedSettings(expected);
                ui.launch.Leave();
                yield return Until(() => ui.Current == Page.MainMenu && !ui.launch.Busy,"Return from Campaign");
                yield return StartSkirmishResultMatch(false);
                yield return VerifyPausedSettings(expected);
            }
            finally
            {
                platform.SetGraphics(originalVSync,originalFps);
                platform.SetVolume(originalAudio);
                SettingsStartup.Store.SaveOptions(originalVSync,originalFps,originalAudio);
            }

            IEnumerator VerifyPausedSettings(Vector3Int expected)
            {
                Assert.AreSame(platform,SettingsStartup.Platform);
                Assert.AreEqual(expected,platform.Volume);
                Assert.AreEqual(144,platform.Fps);
                Assert.AreEqual(-1,Application.targetFrameRate);
                yield return KeyPress(Key.Escape);
                yield return Until(() => GameObject.Find("PauseMenu"),"Pause before Settings");
                yield return KeyPress(Key.S);
                yield return KeyPress(Key.S);
                yield return KeyPress(Key.Space);
                yield return Until(() => ui.Current == Page.Settings,"Settings in active scene");
                Assert.AreEqual(expected,SettingsView.State.Audio);
                Assert.IsTrue(SettingsView.State.VSync);
                Assert.AreEqual(144,SettingsView.State.Fps);
                Assert.AreEqual(0,Time.timeScale);
                yield return KeyPress(Key.Escape);
                Assert.IsTrue(GameObject.Find("PauseMenu"));
            }
        }
    }
}
#endif
