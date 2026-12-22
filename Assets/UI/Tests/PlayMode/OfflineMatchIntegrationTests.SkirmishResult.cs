#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using PirateGame.Gameplay;
using PirateGame.Gameplay.Terrain;
using PirateGame.Gameplay.Territory;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PirateGame.UI.Tests
{
    public partial class OfflineMatchIntegrationTests
    {
        static readonly int[] resultCases = { 0,1,2,3,4,5 };

        [UnityTest]
        public IEnumerator SkirmishResultUsesRealHqSnapshot([ValueSource(nameof(resultCases))] int scenario)
        {
            bool local = scenario < 3;
            var winner = (MatchWinner)(scenario % 3);
            yield return StartSkirmishResultMatch(local);
            var context = ui.launch.Context;
            var match = Object.FindFirstObjectByType<BattleMatch>();
            var oldEffects = Camera.main.transform.Find("Battle VFX");
            Assert.IsNotNull(oldEffects);
            var blue = Ship(TerritoryOwner.Blue);
            var red = Ship(TerritoryOwner.Red);
            DestructibleTerrain terrain = null;
            uint pristine = 0;
            if (scenario == 0)
            {
                terrain = Object.FindObjectsByType<DestructibleTerrain>(FindObjectsSortMode.None).Single(item => item.TerrainId == 21);
                pristine = terrain.Mask.Checksum();
                Assert.Positive(terrain.ApplyDestruction(200,100,20));
                Economy.AddGold(TerritoryOwner.Blue,50);
            }
            if (winner != MatchWinner.Blue) Assert.IsTrue(blue.ApplyDamage(blue.CurrentHealth));
            else Assert.IsTrue(blue.ApplyDamage(7));
            if (winner != MatchWinner.Red) Assert.IsTrue(red.ApplyDamage(red.CurrentHealth));
            else Assert.IsTrue(red.ApplyDamage(9));
            yield return Until(() => ui.SkirmishResult,"result appears automatically");
            var overlay = ui.SkirmishResult;
            Assert.AreEqual(winner,ui.launch.Result.Value.Winner);
            Assert.AreEqual(1,Object.FindObjectsByType<BattleResultOverlay>(FindObjectsSortMode.None).Length);
            Assert.IsFalse(ui.View.gameObject.activeInHierarchy);
            Assert.IsNull(GameObject.Find("Gameplay presentation"));
            Assert.IsFalse(overlay.transform.Find("ResultContent/StarGroup").gameObject.activeSelf);
            string title = winner == MatchWinner.Draw ? "DRAW" : local
                ? winner == MatchWinner.Blue ? "PLAYER 1 WINS" : "PLAYER 2 WINS"
                : winner == MatchWinner.Blue ? "VICTORY" : "DEFEAT";
            Assert.AreEqual(title,overlay.transform.Find("ResultContent/ResultTitle").GetComponent<TMP_Text>().text);
            var stats = ui.launch.Result.Value.SkirmishMetrics.Value;
            Assert.AreEqual(match.ActiveGameplaySeconds,stats.ActiveSeconds);
            Assert.AreEqual(System.FormattableString.Invariant(
                $"{System.Math.Floor(stats.ActiveSeconds / 60):00}:{System.Math.Floor(stats.ActiveSeconds % 60):00}"),
                ResultStat(overlay,"Victory"));
            Assert.AreEqual(blue.CurrentHealth,stats.BlueHealth);
            Assert.AreEqual(red.CurrentHealth,stats.RedHealth);
            Assert.AreEqual($"{blue.CurrentHealth} / {blue.MaxHealth} HP",ResultStat(overlay,"Speed"));
            Assert.AreEqual($"{red.CurrentHealth} / {red.MaxHealth} HP",ResultStat(overlay,"Survival"));
            int gold = Economy.GetGold(TerritoryOwner.Blue);
            yield return KeyPress(Key.Escape);
            Assert.IsNull(GameObject.Find("PauseMenu"));
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space,Key.Enter));
            yield return Until(() => overlay.InputReady,"result reveal completed");
            yield return new WaitForSecondsRealtime(.22f);
            Assert.AreSame(context,ui.launch.Context);
            Assert.AreSame(overlay,ui.SkirmishResult);
            Assert.AreEqual(stats.ActiveSeconds,match.ActiveGameplaySeconds);
            Assert.AreEqual(gold,Economy.GetGold(TerritoryOwner.Blue));
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
            yield return null;

            if (scenario == 0 || scenario == 3)
            {
                yield return KeyPress(Key.Space,Key.Enter);
                yield return Until(() => ui.launch.IntroductionPending && ui.launch.IsSceneReady,"Rematch replays Versus");
                Assert.IsFalse(oldEffects, "Rematch unloads the previous particle pool");
                Assert.Zero(Camera.main.transform.Find("Battle VFX").childCount, "Rematch starts without old particles");
                Assert.AreSame(context,ui.launch.Context);
                Assert.IsNull(ui.launch.Result);
                Assert.IsFalse(ui.SkirmishResult);
                Assert.AreEqual(2,SceneManager.sceneCount);
                Assert.AreEqual(100,Economy.GetGold(TerritoryOwner.Blue));
                Assert.AreEqual(30,Ship(TerritoryOwner.Blue).CurrentHealth);
                Assert.AreEqual(30,Ship(TerritoryOwner.Red).CurrentHealth);
                Assert.AreEqual(0,Object.FindFirstObjectByType<BattleMatch>().ActiveGameplaySeconds);
                if (scenario == 0)
                {
                    var fresh = Object.FindObjectsByType<DestructibleTerrain>(FindObjectsSortMode.None).Single(item => item.TerrainId == 21);
                    Assert.AreEqual(pristine,fresh.Mask.Checksum());
                    Assert.AreSame(keyboard,context.AssignedLocalDevice(0));
                    Assert.AreSame(keyboard,context.AssignedLocalDevice(1));
                }
                Assert.AreEqual(BattleLaunchContext.CompetitiveMap,context.MapId);
                Assert.AreEqual(BattleCards.Starters,context.BlueLoadout);
                Assert.AreEqual(BattleCards.Starters,context.RedLoadout);
                Assert.AreEqual(local ? 0 : 2,context.AiDifficulty);
            }
            else
            {
                bool main = scenario == 4;
                yield return KeyPress(Key.S);
                if (main) yield return KeyPress(Key.S);
                yield return KeyPress(Key.Space);
                yield return Until(() => !ui.launch.Busy && ui.Current == (main ? Page.MainMenu : Page.Skirmish),"result destination");
                Assert.AreEqual(1f,Time.timeScale);
                Assert.AreEqual(1,ui.UnlockedLevel);
            }
        }

        [UnityTest]
        public IEnumerator SkirmishResultAcceptsAssignedPadAndBlocksInvalidRematch()
        {
            LocalPvpDevices.AllowSharedKeyboard = false;
            var blue = InputSystem.AddDevice<Gamepad>();
            var red = InputSystem.AddDevice<Gamepad>();
            var other = InputSystem.AddDevice<Gamepad>();
            try
            {
                yield return EnterCompetitivePreparation(BattleMode.LocalPvP);
                foreach (var pad in new[] { blue,red })
                    for (int i = 0; i < 3; i++) yield return PadTap(pad,GamepadButton.South);
                yield return Until(() => ui.launch.IsActive,"pad-controlled Local PvP");
                Assert.IsTrue(Ship(TerritoryOwner.Red).ApplyDamage(30));
                yield return Until(() => ui.SkirmishResult && ui.SkirmishResult.InputReady,"result menu ready");
                yield return PadTap(other,GamepadButton.South);
                Assert.IsFalse(ui.launch.IntroductionPending);
                InputSystem.RemoveDevice(blue);
                yield return null;
                yield return null;
                Assert.IsFalse(ui.SkirmishResult.ReplayButton.IsInteractable());
                Assert.IsFalse(ui.launch.RematchSkirmish());
                yield return PadTap(red,GamepadButton.South);
                yield return Until(() => !ui.launch.Busy && ui.Current == Page.Skirmish,"assigned Red pad may leave");
            }
            finally
            {
                foreach (var pad in new[] { blue,red,other }) if (pad.added) InputSystem.RemoveDevice(pad);
            }
        }

        IEnumerator StartSkirmishResultMatch(bool local)
        {
            Click("skirmish");
            Click(local ? "local" : "ai");
            yield return KeyPress(Key.D);
            Click("continue");
            if (local) yield return KeyPress(Key.Enter);
            else
            {
                yield return KeyPress(Key.LeftShift);
                yield return KeyPress(Key.LeftShift);
            }
            yield return KeyPress(Key.Space);
            yield return KeyPress(Key.Space);
            if (local)
            {
                yield return KeyPress(Key.Enter);
                yield return KeyPress(Key.Enter);
            }
            yield return Until(() => ui.launch.IsActive,"normal Skirmish match");
            yield return Until(() => GameObject.Find("Gameplay presentation"),"HUD ready before result");
        }
    }
}
#endif
