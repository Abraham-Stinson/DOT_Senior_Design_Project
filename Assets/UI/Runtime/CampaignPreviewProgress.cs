using PirateGame.Gameplay;
using UnityEngine;

namespace PirateGame.UI
{
    public sealed class CampaignPreviewProgress
    {
        internal const string SaveKey = "BoomAndBalloon.Campaign.Completions.v1";
#if UNITY_EDITOR
        internal static string EditorTestSaveKey { get; set; }
#endif
        private const int ChallengeMask = (int)(CampaignChallenge.Victory | CampaignChallenge.Speed | CampaignChallenge.Survival);
        private const int BitsPerLevel = 4;
        private readonly string saveKey;
        private readonly bool[] won = new bool[2];
        private readonly CampaignChallenge[] challenges = new CampaignChallenge[2];
        private readonly System.Collections.Generic.HashSet<int> completedTutorials = new();
        public bool TutorialCompleted(int level) => completedTutorials.Contains(level);
        public void CompleteTutorial(int level) => completedTutorials.Add(level);
        public int LastVictory => won[1] ? 2 : won[0] ? 1 : 0;
        public int AccessibleLevel => LastVictory + 1;
        public bool IsCompleted(int level) => level >= 1 && level <= won.Length && won[level - 1];
        public CampaignChallenge ChallengesFor(int level) =>
            level >= 1 && level <= challenges.Length ? challenges[level - 1] : CampaignChallenge.None;
        public CampaignPreviewProgress() { }

        internal static CampaignPreviewProgress LoadPlayerProgress()
        {
#if UNITY_EDITOR
            if (EditorTestSaveKey != null)
                return string.IsNullOrEmpty(EditorTestSaveKey) ? new() : new(EditorTestSaveKey);
#endif
            return new CampaignPreviewProgress(SaveKey);
        }

        internal CampaignPreviewProgress(string key)
        {
            saveKey = key;
            int saved = PlayerPrefs.GetInt(saveKey, 0);
            for (int index = 0; index < won.Length; index++)
            {
                var earned = (CampaignChallenge)((saved >> (index * BitsPerLevel)) & ChallengeMask);
                if (saved < 0 || (earned & CampaignChallenge.Victory) == 0) break;
                won[index] = true;
                challenges[index] = earned;
            }
        }

        public bool RecordResult(BattleMatchResult result, CampaignChallengeRules rules = null)
        {
            if (result.Mode != BattleMode.Campaign || !result.CampaignRewardEligible || !result.Won)
                return false;
            int level = result.CampaignLevel;
            var before = ChallengesFor(level);
            bool firstWin = RecordPreviewWin(level);
            if (IsCompleted(level))
            {
                challenges[level - 1] |= result.EarnedChallenges ?? rules?.Evaluate(result) ?? CampaignChallenge.None;
                if (challenges[level - 1] != before) Save();
            }
            return firstWin;
        }
        public bool RecordPreviewWin(int level)
        {
            if (level < 1 || level > won.Length || level > AccessibleLevel || IsCompleted(level)) return false;
            won[level - 1] = true;
            challenges[level - 1] = CampaignChallenge.Victory;
            return true;
        }

        private void Save()
        {
            if (string.IsNullOrEmpty(saveKey)) return;
            int packed = 0;
            for (int index = 0; index < challenges.Length; index++)
                packed |= ((int)challenges[index] & ChallengeMask) << (index * BitsPerLevel);
            PlayerPrefs.SetInt(saveKey, packed);
            PlayerPrefs.Save();
        }
    }
}
