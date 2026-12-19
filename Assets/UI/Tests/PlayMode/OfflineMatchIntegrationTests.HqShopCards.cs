#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using PirateGame.Gameplay;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Territory;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace PirateGame.UI.Tests
{
    public partial class OfflineMatchIntegrationTests
    {
        partial void CaptureHqEvidence(string name, ref IEnumerator capture);

        IEnumerator CheckHqView(string name)
        {
            IEnumerator capture = null;
            CaptureHqEvidence(name, ref capture);
            if (capture != null) yield return capture;
        }

        [UnityTest]
        public IEnumerator CampaignCompactHqShopCardsTrackGameplay()
        {
            yield return Launch(BattleMode.Campaign);
            const TerritoryOwner team = TerritoryOwner.Blue;
            var placement = Placement(team);
            var tender = Zeppelin(team);
            Economy.enabled = false; // Isolate the exact purchase and cancellation deltas.
            yield return KeyPress(Key.Space);
            yield return Until(() => HqCard(team, 0), "Active Campaign HQ shop");
            AssertHqCards(team, 3);
            yield return CheckHqView("01_Campaign_HQ_Shop");

            yield return KeyPress(Key.D, Key.RightArrow);
            Assert.AreEqual(1, placement.SelectedSlot);
            yield return KeyPress(Key.RightArrow);
            Assert.AreEqual(2, placement.SelectedSlot);
            Assert.IsTrue(CardImage(HqCard(team, 2), "Focus or pressed").enabled);
            Assert.IsFalse(CardImage(HqCard(team, 1), "Focus or pressed").enabled);
            yield return CheckHqView("02_Campaign_Focused_Card");

            int cost = ui.catalog.gameplayCards.Get(2).cost;
            int balance = Economy.GetGold(team);
            Assert.IsTrue(Economy.TrySpendGold(team, balance - cost + 1));
            yield return Until(() => CardImage(HqCard(team, 2), "Card face/Portrait shade").enabled, "Balance updates the open shop");
            Assert.IsTrue(CardImage(HqCard(team, 2), "Focus or pressed").enabled);
            yield return CheckHqView("03_Campaign_Unaffordable_Card");
            yield return KeyPress(Key.Space, Key.Enter);
            Assert.IsFalse(placement.IsCarrying);
            Assert.AreEqual(cost - 1, Economy.GetGold(team));
            yield return KeyPress(Key.D);
            Assert.AreEqual(3, placement.SelectedSlot);
            yield return KeyPress(Key.Space);
            Assert.IsFalse(placement.IsCarrying);
            Assert.AreEqual(cost - 1, Economy.GetGold(team));
            yield return KeyPress(Key.A, Key.LeftArrow);
            Assert.AreEqual(2, placement.SelectedSlot);

            yield return KeyPress(Key.Escape);
            Assert.IsFalse(HqCard(team, 2));
            yield return KeyPress(Key.Escape);
            yield return Until(() => HqCard(team, 2), "Shop visible again after resume");
            Assert.AreEqual(2, placement.SelectedSlot);
            Assert.IsTrue(CardImage(HqCard(team, 2), "Card face/Portrait shade").enabled);
            Assert.IsTrue(Economy.AddGold(team, 3));
            yield return Until(() => !CardImage(HqCard(team, 2), "Card face/Portrait shade").enabled, "Affordable again");

            yield return Hold(.09f, Key.Space, Key.Enter);
            Assert.IsTrue(placement.IsCarrying);
            Assert.AreEqual(2, Economy.GetGold(team));
            Assert.IsFalse(placement.ShopOpen);
            yield return WaitForShipDeparture(tender);
            yield return KeyPress(Key.X);
            Assert.IsFalse(placement.IsCarrying);
            Assert.AreEqual(cost + 2, Economy.GetGold(team));

            yield return Hold(.55f, Key.UpArrow);
            Move(tender, placement.Ship.position + Vector3.up * .52f);
            yield return KeyPress(Key.Space);
            yield return Until(() => HqCard(team, 0), "HQ reopens using the same card views");
            Assert.AreEqual(0, placement.SelectedSlot);
            AssertHqCards(team, 3);
            Assert.IsFalse(CardImage(HqCard(team, 2), "Card face/Portrait shade").enabled);
        }

        [UnityTest]
        public IEnumerator CompetitiveCompactHqShopsKeepTwoSeatsIndependent()
        {
            var progress = Read<CampaignPreviewProgress>(ui, "progress");
            progress.RecordResult(new BattleMatchResult(MatchWinner.Blue, BattleMode.Campaign, TerritoryOwner.Blue, 1, true));
            progress.RecordResult(new BattleMatchResult(MatchWinner.Blue, BattleMode.Campaign, TerritoryOwner.Blue, 2, true));
            yield return EnterCompetitivePreparation(BattleMode.LocalPvP);
            yield return KeyPress(Key.Enter);
            ui.Inspect(Command.Choice, 3);
            ui.Execute(Command.Choice,3);
            ui.Inspect(Command.Choice, 13);
            ui.Execute(Command.Choice,13);
            yield return KeyPress(Key.X);
            yield return KeyPress(Key.Backspace);
            yield return KeyPress(Key.Space);
            yield return KeyPress(Key.Space);
            yield return KeyPress(Key.Enter);
            yield return KeyPress(Key.Enter);
            yield return Until(() => ui.launch.IsActive, "Competitive_01 local battle");
            Assert.AreEqual(BattleLaunchContext.CompetitiveMap, SceneManager.GetActiveScene().name);
            const TerritoryOwner blue = TerritoryOwner.Blue, red = TerritoryOwner.Red;
            yield return KeyPress(Key.Space);
            yield return Until(() => HqCard(blue, 0), "Blue HQ opens");
            AssertHqCards(blue, 4);
            Assert.IsFalse(HqCard(red, 0));
            yield return KeyPress(Key.D);
            yield return CheckHqView("05_Competitive_Blue_HQ_Shop");
            yield return KeyPress(Key.X);
            yield return WaitForShipDeparture(Zeppelin(blue));
            yield return KeyPress(Key.Enter);
            yield return Until(() => HqCard(red, 0), "Red HQ opens");
            AssertHqCards(red, 4);
            Assert.IsFalse(HqCard(blue, 0));
            yield return KeyPress(Key.LeftArrow);
            yield return KeyPress(Key.LeftArrow);
            yield return CheckHqView("06_Competitive_Red_HQ_Shop");
            var placement = Placement(blue);
            Move(Zeppelin(blue), placement.Ship.position + Vector3.up * .52f);
            yield return KeyPress(Key.Space);
            yield return Until(() => HqCard(blue, 0), "Blue rejoins the open Red shop");
            yield return KeyPress(Key.D);
            Assert.IsTrue(CardImage(HqCard(blue, 1), "Focus or pressed").enabled);
            Assert.IsTrue(CardImage(HqCard(red, 3), "Focus or pressed").enabled);
            Assert.AreNotEqual(Placement(blue).SelectedSlot, Placement(red).SelectedSlot);
            yield return CheckHqView("07_Competitive_Both_Players_HQ_Shop");
        }

        [UnityTest]
        public IEnumerator CompetitiveAiRouteUsesThePlayerCompactShop()
        {
            yield return EnterCompetitivePreparation(BattleMode.BattleVsAI);
            yield return KeyPress(Key.LeftShift);
            yield return KeyPress(Key.Space);
            yield return KeyPress(Key.Space);
            yield return Until(() => ui.launch.IsActive, "Competitive_01 Battle vs AI");
            Assert.AreEqual(BattleLaunchContext.CompetitiveMap, SceneManager.GetActiveScene().name);
            yield return KeyPress(Key.Space);
            yield return Until(() => HqCard(TerritoryOwner.Blue, 0), "Battle vs AI player HQ");
            AssertHqCards(TerritoryOwner.Blue, 3);
            Assert.IsFalse(HqCard(TerritoryOwner.Red, 0));
            yield return CheckHqView("verify_Competitive_AI");
        }

        IEnumerator EnterCompetitivePreparation(BattleMode mode)
        {
            Click("skirmish");
            if (mode == BattleMode.LocalPvP) Click("local");
            else Click(Command.AI);
            Click("continue");
            Assert.AreEqual(BattleLaunchContext.CompetitiveMap,ui.SkirmishMap);
            yield return null;
        }

        static RectTransform HqCard(TerritoryOwner team, int slot)
        {
            var presentation = UnityEngine.Object.FindFirstObjectByType<BattlePresentation>();
            return presentation ? presentation.VisibleTutorialCard(team, slot) : null;
        }

        static Image CardImage(RectTransform card, string path) =>
            card.Find("Visual/" + path).GetComponent<Image>();

        void AssertHqCards(TerritoryOwner team, int occupied)
        {
            var first = HqCard(team, 0);
            Assert.AreEqual(new Vector2(382, 134), ((RectTransform)first.parent).sizeDelta);
            Assert.AreEqual(BattleCards.SlotCount, first.parent.GetComponentsInChildren<BuildingCardView>().Length);
            for (int i = 0; i < BattleCards.SlotCount; i++)
            {
                var card = HqCard(team, i);
                Assert.AreEqual(new Vector2(62, 70), card.sizeDelta);
                Assert.AreEqual((i - 2) * 68, card.anchoredPosition.x);
                Assert.IsNull(card.Find("Visual/Card face/Building name"));
                var portrait = CardImage(card, "Card face/Portrait").sprite;
                var price = card.Find("Visual/Card face/Price row/Gold cost").GetComponent<TMP_Text>();
                if (i < occupied)
                {
                    var entry = ui.catalog.gameplayCards.Get(i);
                    Assert.AreSame(entry.PortraitFor(team), portrait);
                    Assert.AreEqual(entry.cost.ToString(), price.text);
                }
                else
                {
                    Assert.IsNull(portrait);
                    Assert.IsEmpty(price.text);
                    Assert.IsTrue(card.Find("Visual/Empty slot").gameObject.activeSelf);
                }
            }
        }
    }
}
#endif
