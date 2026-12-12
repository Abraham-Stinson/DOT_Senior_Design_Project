using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace PirateGame.UI.Tests
{
    public sealed class CampaignShipNavigationTests
    {
        CampaignMapGeometry geometry;
        CampaignSeaRoute route;

        [SetUp] public void LoadGeometry()
        {
            geometry = AssetDatabase.LoadAssetAtPath<CampaignMapGeometry>("Assets/UI/Art/Campaign/CampaignMapGeometry.asset");
            route = geometry.Route;
        }

        [Test] public void AuthoredRouteMatchesAllLevelPositionsAndSupportsEastWestTravel()
        {
            Assert.That(route.Length, Is.EqualTo(5942.607f).Within(.01f));
            foreach (var level in geometry.Levels)
            {
                route.Evaluate(level.arc_distance_px, out var position, out _);
                Assert.That(Vector2.Distance(position, level.Pixels), Is.LessThan(.02f), level.id);
                Assert.AreEqual(level.sequence == 1, level.CanApproach(level.arc_distance_px));
            }
            route.Evaluate(geometry.ShipStartArcPixels, out var start, out _);
            Assert.That(Vector2.Distance(start, geometry.ShipStartPixels), Is.LessThan(.01f));

            foreach (float step in new[] { 1f / 30f, 1f / 60f, 1f / 144f })
            {
                var motion = NewMotion();
                Travel(Vector2.right, route.Length);
                Travel(Vector2.left, 0f);

                void Travel(Vector2 input, float destination)
                {
                    for (int frame = 0; frame < 22f / step && motion.Distance != destination; frame++)
                    {
                        float previous = motion.Distance;
                        Vector2 previousPosition = motion.Position;
                        Advance(motion, input, step);
                        float distance = (motion.Distance - previous) * input.x;
                        Assert.That(distance, Is.InRange(0f, 300f * step + .001f));
                        Assert.That(Vector2.Distance(previousPosition, motion.Position), Is.LessThanOrEqualTo(distance + .03f));
                    }
                    Assert.AreEqual(destination, motion.Distance);
                    Assert.AreEqual(0f, motion.Speed);
                    float angle = motion.Angle;
                    Advance(motion, input, step);
                    Assert.AreEqual(destination, motion.Distance);
                    Assert.AreEqual(angle, motion.Angle);
                }
            }
        }

        [TestCase(1f / 30f)]
        [TestCase(1f / 60f)]
        [TestCase(1f / 144f)]
        public void AccelerationCoastingAndDiagonalSpeedUseMapDistance(float step)
        {
            var motion = NewMotion();
            var diagonal = NewMotion();
            Advance(motion, Vector2.right, .125f, step);
            Assert.That(motion.Speed, Is.EqualTo(150f).Within(.002f));
            Assert.That(motion.Distance, Is.EqualTo(114.375f).Within(.002f));
            Advance(motion, Vector2.right, .875f, step);
            Advance(diagonal, Vector2.one, 1f, step);
            Assert.That(motion.Distance, Is.EqualTo(367.5f).Within(.004f));
            Assert.That(diagonal.Distance, Is.EqualTo(motion.Distance).Within(.004f));
            Assert.AreEqual(300f, motion.Speed);
            Advance(motion, Vector2.zero, .25f, step);
            Assert.That(motion.Distance, Is.EqualTo(397.5f).Within(.004f));
            Assert.AreEqual(0f, motion.Speed);
            float lastAngle = motion.Angle;
            Advance(motion, Vector2.zero, .5f, step);
            Assert.AreEqual(lastAngle, motion.Angle);
        }

        [Test] public void PerpendicularInputIsIgnoredAndReversalBrakesAndUsesTheShortestTurn()
        {
            var motion = NewMotion();
            Advance(motion, new Vector2(motion.Tangent.y, motion.Tangent.x), .3f);
            Assert.AreEqual(geometry.ShipStartArcPixels, motion.Distance);
            Assert.AreEqual(0f, motion.Speed);

            Advance(motion, Vector2.right, .4f, .01f);
            var previousDistance = motion.Distance;
            Advance(motion, Vector2.left, .1f);
            Assert.That(motion.Speed, Is.EqualTo(150f).Within(.003f));
            Assert.Greater(motion.Distance, previousDistance);
            Advance(motion, Vector2.left, .12f);
            Assert.Less(motion.Speed, 0f);
            float angle = motion.Angle;
            Advance(motion, Vector2.left, .01f);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(angle, motion.Angle)), Is.LessThanOrEqualTo(5.401f));
            for (int i = 0; i < 45; i++) Advance(motion, Vector2.left, .01f);
            Assert.That(Vector2.Dot((Vector2)(Quaternion.Euler(0f, 0f, motion.Angle) * Vector3.right),
                new Vector2(-motion.Tangent.x, motion.Tangent.y)), Is.GreaterThan(.98f));
        }

        private CampaignRouteMotion NewMotion() => new CampaignRouteMotion(route, geometry.ShipStartArcPixels, geometry.ShipStartAngle);

        private static void Advance(CampaignRouteMotion motion, Vector2 input, float seconds, float step = 1f)
        {
            int frames = Mathf.CeilToInt(seconds / step);
            for (int frame = 0; frame < frames; frame++)
                motion.Step(input, Mathf.Min(step, seconds - frame * step), 300f, .25f, .20f, 540f);
        }
    }
}
