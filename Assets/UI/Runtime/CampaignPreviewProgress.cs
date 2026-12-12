using PirateGame.Gameplay;

namespace PirateGame.UI
{
    // Uses the existing in-memory progress. Persisting a player profile remains separate.
    public sealed class CampaignPreviewProgress
    {
        private readonly bool[] won = new bool[2];
        public int LastVictory => won[1] ? 2 : won[0] ? 1 : 0;
        public int AccessibleLevel => won[0] ? 2 : 1;
        public bool IsCompleted(int level) => level >= 1 && level <= won.Length && won[level - 1];
        public int StarsFor(int level) => IsCompleted(level) ? 2 : 0;
        public bool RecordResult(BattleMatchResult result)
        {
            if (result.Mode != BattleMode.Campaign || !result.CampaignRewardEligible || !result.Won)
                return false;
            return RecordPreviewWin(result.CampaignLevel);
        }
        public bool RecordPreviewWin(int level)
        {
            if (level < 1 || level > won.Length || level > AccessibleLevel || IsCompleted(level)) return false;
            won[level - 1] = true;
            return true;
        }
    }
}
