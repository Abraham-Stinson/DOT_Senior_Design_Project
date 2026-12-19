#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using PirateGame.Gameplay;
using PirateGame.Gameplay.Territory;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PirateGame.UI.Tests
{
    public partial class OfflineMatchIntegrationTests
    {
        static readonly BattleMode[] versusModes = { BattleMode.LocalPvP, BattleMode.BattleVsAI };

        [UnityTest]
        public IEnumerator SkirmishVersusLocksTheRealMatchUntilClosing([ValueSource(nameof(versusModes))] BattleMode mode)
        {
            bool local = mode == BattleMode.LocalPvP;
            Click("skirmish");
            if (local) Click("local");
            else Click(Command.AI);
            yield return KeyPress(Key.D);
            Click("continue");
            Assert.AreEqual(BattleLaunchContext.CompetitiveMap,ui.SkirmishMap);
            if (local) yield return KeyPress(Key.Enter);
            else yield return KeyPress(Key.LeftShift);
            yield return KeyPress(Key.Space);
            yield return KeyPress(Key.Space);
            if (local)
            {
                yield return KeyPress(Key.Enter);
                yield return KeyPress(Key.Enter);
            }

            CampaignIntroduction intro = null;
            yield return Until(() => intro = Object.FindFirstObjectByType<CampaignIntroduction>(),"Versus prefab");
            Assert.IsTrue(ui.launch.IntroductionPending);
            Assert.IsFalse(ui.launch.IsActive);
            var context = ui.launch.Context;
            Assert.AreEqual(mode,context.Mode);
            Assert.AreEqual(BattleLaunchContext.CompetitiveMap,context.MapId);
            Assert.AreEqual(BattleCards.Starters,context.BlueLoadout);
            Assert.AreEqual(BattleCards.Starters,context.RedLoadout);
            Assert.AreEqual(local ? 0 : 1,context.AiDifficulty);
            if (local)
            {
                Assert.AreSame(keyboard,context.LocalDevices.Device(0));
                Assert.AreSame(keyboard,context.LocalDevices.Device(1));
            }
            Assert.AreEqual("Player 1",Read<TMP_Text>(intro,"playerName").text);
            Assert.AreEqual(local ? "Player 2" : "AI",Read<TMP_Text>(intro,"enemyName").text);
            Assert.IsNotNull(Read<RectTransform>(intro,"playerGroup").Find("PlayerVisual/ClassicPirateShip").GetComponent<Image>().sprite);
            Assert.IsNotNull(Read<RectTransform>(intro,"enemyGroup").Find("EnemyVisual/ClassicPirateShip").GetComponent<Image>().sprite);
            yield return Until(() => intro.CurrentPhase == CampaignIntroduction.Phase.Holding,"ships enter before hold");
            float holdStart = Time.unscaledTime;
            var match = Object.FindFirstObjectByType<BattleMatch>();
            var blue = Zeppelin(TerritoryOwner.Blue);
            var red = Zeppelin(TerritoryOwner.Red);
            var bluePosition = blue.position;
            var redPosition = red.position;
            int gold = Economy.GetGold(TerritoryOwner.Blue);
            float incomeTimer = Read<float>(Economy,"incomeTimer");
            var hud = Object.FindFirstObjectByType<BattleFieldHud>().GetComponentInParent<Canvas>();
            Assert.IsFalse(hud.enabled);
            yield return KeyPress(Key.Space,Key.Enter,Key.D,Key.RightArrow);
            while (intro.CurrentPhase == CampaignIntroduction.Phase.Holding)
            {
                Assert.IsFalse(ui.launch.IsActive);
                Assert.IsFalse(match.GameplayStartedAt.HasValue);
                Assert.AreEqual(0,match.ActiveGameplaySeconds);
                Assert.IsFalse(match.EnemyAiAllowed);
                Assert.AreEqual(gold,Economy.GetGold(TerritoryOwner.Blue));
                Assert.AreEqual(incomeTimer,Read<float>(Economy,"incomeTimer"));
                Assert.IsFalse(Placement(TerritoryOwner.Blue).IsCarrying);
                Assert.IsFalse(Placement(TerritoryOwner.Blue).ShopOpen);
                Assert.AreEqual(bluePosition,blue.position);
                Assert.AreEqual(redPosition,red.position);
                Assert.IsFalse(hud.enabled);
                yield return null;
            }

            Assert.That(Time.unscaledTime - holdStart,Is.GreaterThanOrEqualTo(1.94f));
            Assert.AreEqual(CampaignIntroduction.Phase.VersusExit,intro.CurrentPhase);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space,Key.Enter));
            yield return Until(() => ui.launch.IsActive,"complete letterbox before gameplay");
            Assert.AreSame(context,ui.launch.Context);
            Assert.AreEqual(2,SceneManager.sceneCount);
            Assert.IsTrue(match.GameplayStartedAt.HasValue);
            Assert.IsNull(match.SpeedChallengeSeconds);
            Assert.IsNull(match.CampaignMetrics);
            yield return Until(() => hud.enabled,"HUD appears after closing");
            Assert.IsFalse(Placement(TerritoryOwner.Blue).ShopOpen,"held READY confirmation did not open the shop");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
            yield return Until(() => Economy.GetGold(TerritoryOwner.Blue) > gold,"passive income starts");
            Assert.Positive(match.ActiveGameplaySeconds);
            yield return KeyPress(Key.Space);
            yield return Until(() => Placement(TerritoryOwner.Blue).ShopOpen,"new Blue input is active");
            if (local)
            {
                yield return KeyPress(Key.Enter);
                yield return Until(() => Placement(TerritoryOwner.Red).ShopOpen,"new Red input is active");
            }
        }
    }
}
#endif
