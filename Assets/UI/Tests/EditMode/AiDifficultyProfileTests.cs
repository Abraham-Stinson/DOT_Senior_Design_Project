using NUnit.Framework;
using PirateGame.Gameplay.AI;
using UnityEngine;

namespace PirateGame.UI.Tests
{
    public sealed class AiDifficultyProfileTests
    {
        [Test]
        public void DifficultyControlsCadenceTargetBudgetAndNonzeroAimError()
        {
            var easy = AiDifficultyProfile.For(0);
            var normal = AiDifficultyProfile.For(1);
            var hard = AiDifficultyProfile.For(2);
            Assert.That(easy.DecisionInterval, Is.GreaterThan(normal.DecisionInterval));
            Assert.That(normal.DecisionInterval, Is.GreaterThan(hard.DecisionInterval));
            Assert.That(easy.Reaction, Is.GreaterThan(normal.Reaction));
            Assert.That(normal.Reaction, Is.GreaterThan(hard.Reaction));
            Assert.That(easy.AngleError, Is.GreaterThan(normal.AngleError));
            Assert.That(normal.AngleError, Is.GreaterThan(hard.AngleError));
            Assert.Positive(hard.AngleError);
            Assert.Positive(hard.PowerError);
            Assert.That(hard.Targets, Is.GreaterThan(normal.Targets));
        }

        [Test]
        public void CandidateRangeUsesTheSamePhysicalLimits()
        {
            Assert.IsFalse(AiShotPlanner.CouldReach(Vector2.zero, new Vector2(8, 0), 5.5f, 9.81f));
            Assert.IsTrue(AiShotPlanner.CouldReach(Vector2.zero, new Vector2(8, -2), 8.5f, 9.81f));
            Assert.IsFalse(AiShotPlanner.CouldReach(Vector2.zero, new Vector2(2, 5), 5.5f, 9.81f));
        }
    }
}
