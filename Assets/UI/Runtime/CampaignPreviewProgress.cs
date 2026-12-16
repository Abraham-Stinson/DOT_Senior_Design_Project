using PirateGame.Gameplay;

namespace PirateGame.UI
{
    // Uses the existing in-memory progress. Persisting a player profile remains separate.
    public sealed class CampaignPreviewProgress
    {
        private readonly bool[] won = new bool[2];
        private readonly CampaignChallenge[] challenges = new CampaignChallenge[2];
        private readonly System.Collections.Generic.HashSet<int> completedTutorials = new();
        public bool TutorialCompleted(int level) => completedTutorials.Contains(level);
        public void CompleteTutorial(int level) => completedTutorials.Add(level);
        public int LastVictory => won[1] ? 2 : won[0] ? 1 : 0;
        public int AccessibleLevel => won[0] ? 2 : 1;
        public bool IsCompleted(int level) => level >= 1 && level <= won.Length && won[level - 1];
        public CampaignChallenge ChallengesFor(int level) =>
            level >= 1 && level <= challenges.Length ? challenges[level - 1] : CampaignChallenge.None;
        public bool RecordResult(BattleMatchResult result, CampaignChallengeRules rules = null)
        {
            if (result.Mode != BattleMode.Campaign || !result.CampaignRewardEligible || !result.Won)
                return false;
            int level = result.CampaignLevel;
            bool firstWin = RecordPreviewWin(level);
            if (IsCompleted(level))
                challenges[level - 1] |= result.EarnedChallenges ?? rules?.Evaluate(result) ?? CampaignChallenge.None;
            return firstWin;
        }
        public bool RecordPreviewWin(int level)
        {
            if (level < 1 || level > won.Length || level > AccessibleLevel || IsCompleted(level)) return false;
            won[level - 1] = true;
            challenges[level - 1] = CampaignChallenge.Victory;
            return true;
        }
    }
}
