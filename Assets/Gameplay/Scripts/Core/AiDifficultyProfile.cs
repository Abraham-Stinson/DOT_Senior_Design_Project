namespace PirateGame.Gameplay.AI
{
    internal readonly struct AiDifficultyProfile
    {
        internal readonly float DecisionInterval, Reaction, AngleError, PowerError, Economy, Expansion, Defense, Upgrade, Replan;
        internal readonly int Targets;

        private AiDifficultyProfile(float interval, float reaction, float angle, float power, int targets,
            float economy, float expansion, float defense, float upgrade, float replan)
        {
            (DecisionInterval, Reaction, AngleError, PowerError, Targets) = (interval, reaction, angle, power, targets);
            (Economy, Expansion, Defense, Upgrade, Replan) = (economy, expansion, defense, upgrade, replan);
        }

        private static readonly AiDifficultyProfile[] Profiles =
        {
            new(1.45f, 1.15f, 7, .065f, 2, 1.10f, .90f, .75f, .85f, 1.8f),
            new(.9f, .65f, 4.5f, .045f, 3, 1, 1, 1, 1, 1.15f),
            new(.55f, .38f, 2.8f, .025f, 4, 1.08f, 1.06f, 1.15f, 1.15f, .75f)
        };

        internal static AiDifficultyProfile For(int difficulty) => Profiles[UnityEngine.Mathf.Clamp(difficulty, 0, Profiles.Length - 1)];
    }
}
