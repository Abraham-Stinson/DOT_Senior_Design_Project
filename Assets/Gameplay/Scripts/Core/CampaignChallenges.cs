using System;
using UnityEngine;

namespace PirateGame.Gameplay
{
    [Flags]
    public enum CampaignChallenge { None = 0, Victory = 1, Speed = 2, Survival = 4 }

    public readonly struct CampaignMatchMetrics
    {
        public readonly double GameplayStartedAt, ActiveSeconds;
        public readonly int ShipHealth, ShipMaxHealth;
        public float HealthRatio => ShipMaxHealth > 0 ? Mathf.Clamp01((float)ShipHealth / ShipMaxHealth) : 0f;

        public CampaignMatchMetrics(double startedAt, double activeSeconds, int health, int maxHealth)
        {
            GameplayStartedAt = startedAt;
            ActiveSeconds = activeSeconds;
            ShipHealth = health;
            ShipMaxHealth = maxHealth;
        }
    }

    [Serializable]
    public sealed class CampaignChallengeRules
    {
        [Min(1)] public int speedLimitSeconds = 300;
        [Range(0f, 1f)] public float survivalMinimum = .50f;

        public CampaignChallenge Evaluate(BattleMatchResult result)
        {
            if (result.Mode != BattleMode.Campaign || !result.CampaignRewardEligible || !result.Won)
                return CampaignChallenge.None;

            var earned = CampaignChallenge.Victory;
            if (result.CampaignMetrics is not { } metrics) return earned;
            if (metrics.ActiveSeconds >= 0 && metrics.ActiveSeconds <= speedLimitSeconds) earned |= CampaignChallenge.Speed;
            if (metrics.ShipMaxHealth > 0 && metrics.HealthRatio >= survivalMinimum) earned |= CampaignChallenge.Survival;
            return earned;
        }
    }
}
