#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using PirateGame.Gameplay;
using PirateGame.Gameplay.Territory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace PirateGame.UI.Tests
{
    public partial class OfflineMatchIntegrationTests
    {
        [UnityTest]
        public IEnumerator SkirmishPauseKeepsLocalSeatsShopsAndClockSeparate()
        {
            yield return EnterCompetitivePreparation(BattleMode.LocalPvP);
            yield return KeyPress(Key.Enter);
            yield return KeyPress(Key.Space);
            yield return KeyPress(Key.Space);
            yield return KeyPress(Key.Enter);
            yield return KeyPress(Key.Enter);
            yield return Until(() => ui.launch.IntroductionPending && ui.launch.IsSceneReady,"Local Versus locks gameplay");
            yield return KeyPress(Key.Escape,Key.End);
            Assert.IsFalse(GameObject.Find("PauseMenu"));
            yield return Until(() => ui.launch.IsActive,"Local match after Versus");
            yield return Until(() => GameObject.Find("Gameplay presentation"),"Local HUD is mounted");

            const TerritoryOwner blue = TerritoryOwner.Blue, red = TerritoryOwner.Red;
            var hud = GameObject.Find("Gameplay presentation").transform;
            Economy.AddGold(blue,15);
            yield return null;
            yield return null;
            var wallets = hud.GetComponentsInChildren<RectTransform>().Where(rect => rect.name == "Wallet")
                .OrderBy(rect => rect.anchorMin.x).ToArray();
            Assert.AreEqual(2,wallets.Length);
            Assert.AreEqual(0,wallets[0].anchorMin.x);
            Assert.AreEqual(1,wallets[1].anchorMin.x);
            Assert.AreEqual(Economy.GetGold(blue).ToString(),wallets[0].Find("Balance").GetComponent<TMP_Text>().text);
            Assert.AreEqual(Economy.GetGold(red).ToString(),wallets[1].Find("Balance").GetComponent<TMP_Text>().text);
            Assert.IsNull(GameObject.Find("Live Challenge Tracker"));
            yield return KeyPress(Key.Space,Key.Enter);
            yield return Until(() => HqCard(blue,0) && HqCard(red,0),"Both independent shops open");
            AssertHqCards(blue,3);
            AssertHqCards(red,3);
            var physicsProbe = new GameObject("Pause physics probe");
            var rigidbody = physicsProbe.AddComponent<Rigidbody2D>();
            rigidbody.gravityScale = 0f;
            rigidbody.position = new Vector2(1000,1000);
            rigidbody.linearVelocity = Vector2.right;
            yield return new WaitForFixedUpdate();
            yield return KeyPress(Key.End);
            yield return Until(() => GameObject.Find("PauseMenu") && Time.timeScale == 0f,"Red keyboard lane opens pause");
            Assert.IsFalse(hud.gameObject.activeInHierarchy);
            var match = UnityEngine.Object.FindFirstObjectByType<BattleMatch>();
            double seconds = match.ActiveGameplaySeconds;
            int gold = Economy.GetGold(blue);
            float incomeTimer = Read<float>(Economy,"incomeTimer");
            Vector2 pausedPosition = rigidbody.position;
            var focus = EventSystem.current.currentSelectedGameObject;
            Assert.AreEqual("Resume",focus.GetComponentInChildren<TMP_Text>().text);
            yield return Hold(.25f,Key.S,Key.Space,Key.D);
            Assert.AreSame(focus,EventSystem.current.currentSelectedGameObject);
            Assert.AreEqual(seconds,match.ActiveGameplaySeconds);
            Assert.AreEqual(gold,Economy.GetGold(blue));
            Assert.AreEqual(incomeTimer,Read<float>(Economy,"incomeTimer"));
            Assert.AreEqual(pausedPosition,rigidbody.position);
            Assert.IsTrue(Placement(blue).ShopOpen && Placement(red).ShopOpen);
            Assert.IsFalse(Placement(blue).IsCarrying || Placement(red).IsCarrying);

            yield return KeyPress(Key.DownArrow);
            yield return KeyPress(Key.DownArrow);
            yield return KeyPress(Key.Enter);
            yield return Until(() => ui.Current == Page.Settings,"Owner opens Settings");
            yield return KeyPress(Key.Escape);
            Assert.AreEqual(Page.Settings,ui.Current);
            yield return KeyPress(Key.Backspace);
            yield return Until(() => GameObject.Find("PauseMenu"),"Owner returns to owned menu");
            Assert.AreEqual("Settings",EventSystem.current.currentSelectedGameObject.GetComponentInChildren<TMP_Text>().text);
            yield return KeyPress(Key.End);
            yield return Until(() => Time.timeScale > 0f,"Resume restores gameplay");
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.Greater(rigidbody.position.x,pausedPosition.x);
            UnityEngine.Object.Destroy(physicsProbe);
            Assert.IsTrue(Placement(blue).ShopOpen && Placement(red).ShopOpen);
            Assert.IsTrue(hud.gameObject.activeInHierarchy);

            var context = ui.launch.Context;
            yield return KeyPress(Key.End);
            yield return Until(() => GameObject.Find("PauseMenu"),"Red opens pause for Restart");
            yield return KeyPress(Key.DownArrow);
            yield return KeyPress(Key.Enter);
            yield return Until(() => GameObject.Find("ConfirmationDialog"),"Local Restart confirmation");
            yield return KeyPress(Key.LeftArrow);
            yield return KeyPress(Key.Enter);
            yield return Until(() => ui.launch.IntroductionPending && ui.launch.IsSceneReady,"Local Restart repeats Versus");
            Assert.AreSame(context,ui.launch.Context);
            Assert.AreSame(keyboard,context.AssignedLocalDevice(0));
            Assert.AreSame(keyboard,context.AssignedLocalDevice(1));
            Assert.AreEqual(BattleCards.Starters,context.BlueLoadout);
            Assert.AreEqual(BattleCards.Starters,context.RedLoadout);
            yield return Until(() => ui.launch.IsActive && GameObject.Find("Gameplay presentation"),"Local restart completes");

            yield return KeyPress(Key.Escape);
            yield return Until(() => GameObject.Find("PauseMenu"),"Blue opens pause");
            yield return KeyPress(Key.S);
            yield return KeyPress(Key.S);
            yield return KeyPress(Key.S);
            yield return KeyPress(Key.Space);
            yield return Until(() => GameObject.Find("ConfirmationDialog"),"Return to Skirmish confirmation");
            yield return KeyPress(Key.Space);
            yield return Until(() => GameObject.Find("PauseMenu") && !GameObject.Find("ConfirmationDialog"),"Default No cancels");
            Assert.IsTrue(ui.launch.IsActive);
            yield return KeyPress(Key.Space);
            yield return Until(() => GameObject.Find("ConfirmationDialog"),"Return confirmation opens again");
            yield return KeyPress(Key.A);
            yield return KeyPress(Key.Space);
            yield return Until(() => !ui.launch.Busy && ui.Current == Page.Skirmish,"Return to Skirmish");
            Assert.AreEqual(1f,Time.timeScale);
        }

        [UnityTest]
        public IEnumerator SkirmishAiRestartRetainsResolvedMapAndDifficulty()
        {
            var progress = Read<CampaignPreviewProgress>(ui,"progress");
            progress.RecordResult(new BattleMatchResult(MatchWinner.Blue,BattleMode.Campaign,TerritoryOwner.Blue,1,true));
            progress.RecordResult(new BattleMatchResult(MatchWinner.Blue,BattleMode.Campaign,TerritoryOwner.Blue,2,true));
            Click("skirmish");
            Click(Command.AI);
            yield return KeyPress(Key.D);
            Click("continue");
            yield return KeyPress(Key.LeftShift);
            yield return KeyPress(Key.LeftShift);
            yield return KeyPress(Key.Space);
            yield return KeyPress(Key.X);
            yield return KeyPress(Key.Space);
            yield return KeyPress(Key.Space);
            yield return Until(() => ui.launch.IsActive,"AI match after Versus");
            yield return Until(() => GameObject.Find("Gameplay presentation"),"AI HUD is mounted");
            var context = ui.launch.Context;
            Assert.AreEqual(BattleLaunchContext.CompetitiveMap,context.MapId);
            Assert.AreEqual(2,context.AiDifficulty);
            Assert.AreEqual(BattleCards.Shield,BattleCards.Card(context.BlueLoadout,3));
            var hud = GameObject.Find("Gameplay presentation");
            Assert.AreEqual(1,hud.GetComponentsInChildren<RectTransform>().Count(rect => rect.name == "Wallet"));
            yield return KeyPress(Key.Space,Key.Enter);
            yield return Until(() => HqCard(TerritoryOwner.Blue,0),"Human shop available");
            Assert.IsFalse(HqCard(TerritoryOwner.Red,0));
            Economy.AddGold(TerritoryOwner.Blue,30);
            yield return KeyPress(Key.Escape);
            yield return Until(() => GameObject.Find("PauseMenu"),"AI pause opens");
            yield return KeyPress(Key.S);
            yield return KeyPress(Key.Space);
            yield return Until(() => GameObject.Find("ConfirmationDialog"),"Restart confirmation opens");
            yield return KeyPress(Key.A);
            yield return KeyPress(Key.Space);
            yield return Until(() => ui.launch.IntroductionPending && ui.launch.IsSceneReady,"Restart repeats Versus");
            Assert.AreSame(context,ui.launch.Context);
            Assert.AreEqual(1f,Time.timeScale);
            Assert.IsFalse(GameObject.Find("PauseMenu"));
            Assert.AreEqual(100,Economy.GetGold(TerritoryOwner.Blue));
            yield return Until(() => ui.launch.IsActive,"Restarted AI match active");
            Assert.IsFalse(Placement(TerritoryOwner.Blue).ShopOpen);
            yield return KeyPress(Key.Escape);
            yield return Until(() => GameObject.Find("PauseMenu"),"Restarted pause opens");
            for (int i = 0; i < 4; i++) yield return KeyPress(Key.S);
            yield return KeyPress(Key.Space);
            yield return Until(() => GameObject.Find("ConfirmationDialog"),"Main Menu confirmation");
            yield return KeyPress(Key.A);
            yield return KeyPress(Key.Space);
            yield return Until(() => !ui.launch.Busy && ui.Current == Page.MainMenu,"Back at Main Menu");
            Assert.AreEqual(1f,Time.timeScale);
        }
    }
}
#endif
