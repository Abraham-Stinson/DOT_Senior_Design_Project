using NUnit.Framework;
using PirateGame.Gameplay;
using PirateGame.Gameplay.Territory;
using UnityEditor;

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
            Assert.IsTrue(progress.RecordResult(Result(MatchWinner.Blue,1)));
            Assert.IsFalse(progress.RecordResult(Result(MatchWinner.Blue,1)));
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
        }
    }
}
