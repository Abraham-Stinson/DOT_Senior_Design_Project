using System;
using System.IO;
using NUnit.Framework;
using PirateGame.Gameplay;
using PirateGame.Gameplay.Territory;
using PirateGame.UI.Editor;
using UnityEditor;
using UnityEngine;

namespace PirateGame.UI.Tests
{
    public sealed class CampaignProgressionRollbackTests
    {
        private string key;
        private string unrelatedKey;
        private string folder;

        [SetUp]
        public void SetUp()
        {
            string token = Guid.NewGuid().ToString("N");
            key = "CampaignRollbackTest." + token;
            unrelatedKey = key + ".Other";
            folder = Path.Combine(Path.GetTempPath(), key);
            PlayerPrefs.SetInt(unrelatedKey, 17);
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.DeleteKey(unrelatedKey);
            PlayerPrefs.Save();
            if (Directory.Exists(folder))
            {
                foreach (string backup in Directory.GetFiles(folder)) File.Delete(backup);
                Directory.Delete(folder);
            }
        }

        [Test]
        public void RollbackClearsOnlyLastLevelAndAllowsItsFirstWinRewardAgain()
        {
            var campaign = new CampaignPreviewProgress(key);
            Assert.IsTrue(campaign.RecordResult(Win(1)));
            Assert.IsTrue(campaign.RecordResult(Win(2)));
            var catalog = AssetDatabase.LoadAssetAtPath<PreviewCatalog>("Assets/UI/PreviewCatalog.asset");
            var stars = campaign.ChallengesFor(1);
            Assert.AreEqual(CampaignChallenge.Victory | CampaignChallenge.Speed | CampaignChallenge.Survival, stars);
            Assert.AreEqual("Shield Tower", CampaignProgressionWindow.CardNames(catalog, 2, 1));
            Assert.IsTrue(new PreviewLoadout().Add(BattleCards.Shield, catalog, campaign.LastVictory));

            int record = PlayerPrefs.GetInt(key);
            string backup = CampaignProgressionWindow.Rollback(key, record, 2, folder);
            Assert.That(File.ReadAllText(backup), Does.Contain(key).And.Contain($"\"packedRecord\": {record}"));
            campaign = new CampaignPreviewProgress(key);
            Assert.AreEqual(1, campaign.LastVictory);
            Assert.AreEqual(2, campaign.AccessibleLevel);
            Assert.AreEqual(stars, campaign.ChallengesFor(1));
            Assert.AreEqual(CampaignChallenge.None, campaign.ChallengesFor(2));
            Assert.IsFalse(new PreviewLoadout().Add(BattleCards.Shield, catalog, campaign.LastVictory));
            Assert.AreEqual("None", CampaignProgressionWindow.CardNames(catalog, 1, 0));
            Assert.AreEqual(17, PlayerPrefs.GetInt(unrelatedKey));

            // The result router uses the returned first-win value to show the card animation.
            Assert.IsTrue(campaign.RecordResult(Win(2)));
            Assert.IsFalse(campaign.RecordResult(Win(2)));
            Assert.IsTrue(new PreviewLoadout().Add(BattleCards.Shield, catalog, campaign.LastVictory));

            CampaignProgressionWindow.Rollback(key, PlayerPrefs.GetInt(key), 2, folder);
            CampaignProgressionWindow.Rollback(key, PlayerPrefs.GetInt(key), 1, folder);
            campaign = new CampaignPreviewProgress(key);
            Assert.AreEqual(0, campaign.LastVictory);
            Assert.AreEqual(1, campaign.AccessibleLevel);
            Assert.AreEqual(CampaignChallenge.None, campaign.ChallengesFor(1));
            Assert.AreEqual(17, PlayerPrefs.GetInt(unrelatedKey));
            Assert.AreEqual(3, Directory.GetFiles(folder, "*.json").Length);
        }

        [Test]
        public void StaleConfirmationAndBackupFailureLeaveProgressUntouched()
        {
            Assert.Throws<InvalidOperationException>(() => CampaignProgressionWindow.Rollback(key, 0, 0, folder));
            Assert.IsFalse(Directory.Exists(folder));
            var campaign = new CampaignPreviewProgress(key);
            campaign.RecordResult(Win(1));
            int oldRecord = PlayerPrefs.GetInt(key);
            campaign.RecordResult(Win(2));
            int currentRecord = PlayerPrefs.GetInt(key);
            Assert.Throws<InvalidOperationException>(() => CampaignProgressionWindow.Rollback(key, oldRecord, 1, folder));
            Assert.IsFalse(Directory.Exists(folder));

            Directory.CreateDirectory(folder);
            string file = Path.Combine(folder, "blocked");
            File.WriteAllText(file, "A file cannot be a backup directory.");
            Assert.Throws<IOException>(() => CampaignProgressionWindow.Rollback(key, currentRecord, 2, file));
            Assert.AreEqual(currentRecord, PlayerPrefs.GetInt(key));
            Assert.AreEqual(17, PlayerPrefs.GetInt(unrelatedKey));
        }

        private static BattleMatchResult Win(int level) => new(MatchWinner.Blue,
            BattleMode.Campaign, TerritoryOwner.Blue, level, true,
            new CampaignMatchMetrics(0, 200, 29, 30), new CampaignChallengeRules { speedLimitSeconds = 300 });
    }
}
