using NUnit.Framework;
using PirateGame.Gameplay;
using PirateGame.Gameplay.Territory;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace PirateGame.UI.Tests
{
    public class CampaignMatchRewardTests
    {
        [Test]
        public void OnlyFirstEligibleCampaignVictoryUnlocksCards()
        {
            var progress=new CampaignPreviewProgress();
            BattleMatchResult Result(MatchWinner winner,int level,bool eligible=true,
                BattleMode mode=BattleMode.Campaign,TerritoryOwner team=TerritoryOwner.Blue) =>
                new(winner,mode,team,level,eligible);

            Assert.IsFalse(progress.RecordResult(Result(MatchWinner.Blue,2)));
            Assert.IsFalse(progress.RecordResult(Result(MatchWinner.Blue,1,false)));
            Assert.IsFalse(progress.RecordResult(Result(MatchWinner.Blue,1,true,BattleMode.LocalPvP)));
            Assert.IsFalse(progress.RecordResult(Result(MatchWinner.Blue,1,true,BattleMode.OnlinePvP)));
            Assert.IsFalse(progress.RecordResult(Result(MatchWinner.Draw,1)));
            Assert.IsFalse(progress.RecordResult(Result(MatchWinner.Red,1)));
            Assert.AreEqual(0,progress.LastVictory);
            Assert.IsFalse(progress.IsCompleted(1));
            Assert.IsTrue(progress.RecordResult(Result(MatchWinner.Blue,1)));
            Assert.IsFalse(progress.RecordResult(Result(MatchWinner.Blue,1)));
            Assert.IsTrue(progress.IsCompleted(1));
            Assert.IsFalse(progress.IsCompleted(2), "Access to level 2 does not complete it.");
            Assert.AreEqual(CampaignChallenge.Victory,progress.ChallengesFor(1), "A win without metrics earns only Victory.");
            Assert.AreEqual(1,progress.LastVictory);
            var catalog=AssetDatabase.LoadAssetAtPath<PreviewCatalog>("Assets/UI/PreviewCatalog.asset");
            var loadout=new PreviewLoadout();
            Assert.IsFalse(loadout.Remove(0));
            Assert.AreEqual(0,loadout[0]);
            Assert.AreEqual(1,loadout[1]);
            Assert.AreEqual(2,loadout[2]);
            Assert.IsFalse(loadout.Add(3,catalog,progress.LastVictory));
            Assert.IsFalse(progress.RecordResult(Result(MatchWinner.Draw,2)));
            Assert.IsTrue(progress.RecordResult(Result(MatchWinner.Red,2,team:TerritoryOwner.Red)));
            Assert.AreEqual(2,progress.LastVictory);
            Assert.IsTrue(loadout.Add(3,catalog,progress.LastVictory));
            Assert.IsFalse(progress.RecordResult(Result(MatchWinner.Red,2,team:TerritoryOwner.Red)));
            Assert.IsTrue(progress.IsCompleted(2));
            Assert.IsFalse(progress.RecordPreviewWin(4));
        }

        [Test]
        public void BrokenPassageOpponentHasShieldBeforeThePlayerEarnsIt()
        {
            var context = new BattleLaunchContext(BattleMode.Campaign, 2, 1, BattleCards.Starters,
                BattleCards.Starters, mapId: BattleLaunchContext.CampaignSecondMap, campaignVictory: 1);
            Assert.AreEqual(BattleCards.Starters, context.BlueLoadout);
            Assert.AreEqual(BattleCards.Shield, BattleCards.Card(context.RedLoadout, 3));
            Assert.AreEqual(1, context.AiDifficulty);
            Assert.Throws<System.ArgumentException>(() => new BattleLaunchContext(BattleMode.Campaign, 1, 0,
                BattleCards.Starters, BattleCards.Starters, mapId: BattleLaunchContext.CampaignSecondMap));
        }

        [Test]
        public void FirstVoyageVictoryAloneRestoresChapterTwoAccessWithoutShieldOwnership()
        {
            string key = "CampaignTest." + System.Guid.NewGuid().ToString("N");
            try
            {
                var fresh = new CampaignPreviewProgress(key);
                Assert.AreEqual(1, fresh.AccessibleLevel);
                Assert.IsTrue(fresh.RecordResult(new BattleMatchResult(MatchWinner.Blue,
                    BattleMode.Campaign, TerritoryOwner.Blue, 1, true)));

                var restored = new CampaignPreviewProgress(key);
                Assert.AreEqual(CampaignChallenge.Victory, restored.ChallengesFor(1));
                Assert.AreEqual(2, restored.AccessibleLevel);
                Assert.IsFalse(restored.IsCompleted(2));
                Assert.IsFalse(BattleCards.ValidOffline(
                    (ushort)(BattleCards.Starters | BattleCards.EncodeSlot(BattleCards.Shield, 3, true)),
                    restored.LastVictory >= 2));
            }
            finally
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void ConfirmedVictoryRestoresShieldOwnershipAndStarsFromIsolatedSave()
        {
            string key = "CampaignTest." + System.Guid.NewGuid().ToString("N");
            BattleMatchResult Result(MatchWinner winner, int level) =>
                new(winner, BattleMode.Campaign, TerritoryOwner.Blue, level, true,
                    new CampaignMatchMetrics(0, 355, 20, 30), new CampaignChallengeRules { speedLimitSeconds = 360 });
            try
            {
                var progress = new CampaignPreviewProgress(key);
                Assert.IsTrue(progress.RecordResult(Result(MatchWinner.Blue, 1)));
                Assert.IsFalse(progress.RecordResult(Result(MatchWinner.Red, 2)));
                Assert.AreEqual(1, new CampaignPreviewProgress(key).LastVictory);

                Assert.IsTrue(progress.RecordResult(Result(MatchWinner.Blue, 2)));
                var restored = new CampaignPreviewProgress(key);
                Assert.AreEqual(2, restored.LastVictory);
                Assert.AreEqual(3, restored.AccessibleLevel);
                Assert.AreEqual(CampaignChallenge.Victory | CampaignChallenge.Speed | CampaignChallenge.Survival,
                    restored.ChallengesFor(2));
                Assert.IsFalse(restored.RecordResult(Result(MatchWinner.Blue, 2)));
            }
            finally
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        [TestCase(300d,15,30,CampaignChallenge.Victory | CampaignChallenge.Speed | CampaignChallenge.Survival)]
        [TestCase(300.01d,15,30,CampaignChallenge.Victory | CampaignChallenge.Survival)]
        [TestCase(300d,14,30,CampaignChallenge.Victory | CampaignChallenge.Speed)]
        [TestCase(301d,30,0,CampaignChallenge.Victory)]
        public void ChallengeThresholdsUseActualEligibleVictory(double seconds,int health,int maximum,CampaignChallenge expected)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<PreviewCatalog>("Assets/UI/PreviewCatalog.asset");
            var rules = catalog.stages[0].challenges;
            var metrics = new CampaignMatchMetrics(5,seconds,health,maximum);
            var result = new BattleMatchResult(MatchWinner.Blue, BattleMode.Campaign, TerritoryOwner.Blue, 1, true, metrics, rules);
            Assert.AreEqual(expected,result.EarnedChallenges);
            Assert.AreEqual(CampaignChallenge.None,rules.Evaluate(new BattleMatchResult(MatchWinner.Red,BattleMode.Campaign,TerritoryOwner.Blue,1,true,metrics)));
            Assert.AreEqual(CampaignChallenge.None,rules.Evaluate(new BattleMatchResult(MatchWinner.Draw,BattleMode.Campaign,TerritoryOwner.Blue,1,true,metrics)));

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UI/Components/BattleResultOverlay.prefab");
            var instance = Object.Instantiate(prefab);
            try
            {
                var overlay = instance.GetComponent<BattleResultOverlay>();
                overlay.Present(result.Won, result.EarnedChallenges.Value, metrics.ActiveSeconds, metrics.HealthRatio);
                var stars = overlay.transform.Find("ResultContent/StarGroup").GetComponentsInChildren<Image>();
                Assert.AreEqual(3, stars.Length);
                for (int i = 0; i < stars.Length; i++)
                    Assert.AreEqual((expected & (CampaignChallenge)(1 << i)) != 0, stars[i].sprite.name == "Campaign_Badge_Earned");
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [Test] public void ReplaysUnionDistinctStarsWithoutRepeatingLevelCompletion()
        {
            var progress = new CampaignPreviewProgress();
            var rules = new CampaignChallengeRules();
            BattleMatchResult Win(double seconds, int health) => new(MatchWinner.Blue, BattleMode.Campaign,
                TerritoryOwner.Blue, 1, true, new CampaignMatchMetrics(0,seconds,health,30), rules);
            Assert.AreEqual(CampaignChallenge.None,progress.ChallengesFor(1));
            Assert.IsTrue(progress.RecordResult(Win(290,10),rules));
            Assert.AreEqual(CampaignChallenge.Victory | CampaignChallenge.Speed,progress.ChallengesFor(1));
            Assert.IsFalse(progress.RecordResult(Win(310,30),rules));
            Assert.IsFalse(progress.RecordResult(Win(290,10),rules));
            Assert.AreEqual(CampaignChallenge.Victory | CampaignChallenge.Speed | CampaignChallenge.Survival,progress.ChallengesFor(1));
            Assert.AreEqual(1,progress.LastVictory);

            var snapshot = Win(310,30);
            rules.speedLimitSeconds = 600;
            var fresh = new CampaignPreviewProgress();
            fresh.RecordResult(snapshot,rules);
            Assert.AreEqual(CampaignChallenge.Victory | CampaignChallenge.Survival, fresh.ChallengesFor(1));
        }

        [TestCase(null, CampaignChallenge.Victory | CampaignChallenge.Survival)]
        [TestCase(300d, CampaignChallenge.Victory | CampaignChallenge.Speed | CampaignChallenge.Survival)]
        [TestCase(300.01d, CampaignChallenge.Victory | CampaignChallenge.Survival)]
        public void TutorialTimeDoesNotContributeToSpeed(double? speedSeconds, CampaignChallenge expected)
        {
            var metrics = new CampaignMatchMetrics(0, 420, 15, 30, speedSeconds);
            var result = new BattleMatchResult(MatchWinner.Blue, BattleMode.Campaign, TerritoryOwner.Blue, 1, true,
                metrics, new CampaignChallengeRules());
            Assert.AreEqual(420d, result.CampaignMetrics.Value.ActiveSeconds);
            Assert.AreEqual(expected, result.EarnedChallenges);
        }
    }
}
