using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Terrain;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PirateGame.UI.Tests
{
    public sealed class DynamicSurfaceSolverTests
    {
        private readonly List<Object> objects = new();
        private const float Pixel = 1f / TerrainMask.PixelsPerUnit;

        [TearDown]
        public void Dispose()
        {
            for (int i = objects.Count - 1; i >= 0; i--)
                Object.DestroyImmediate(objects[i]);
            objects.Clear();
        }

        [TestCase(0, 0f)]
        [TestCase(1, 26.565f)]
        [TestCase(-1, -26.565f)]
        public void FitsPlaneFromMultipleContactsEvenWithSinglePixelSpikes(int direction, float angle)
        {
            var terrain = CreateTerrain((x, y) => x >= 40 && x < 180 &&
                y <= 95 + direction * (x - 100) / 2 + (x == 76 || x == 100 ? 1 : 0));
            var query = Query(terrain, 100.5f, 180f, 1f);
            Span<SurfaceSample> samples = stackalloc SurfaceSample[SurfaceSampling.MaxSamples];
            var hit = DynamicSurfaceSolver.FindBelow(terrain, query, samples, out int count);

            Assert.That(count, Is.EqualTo(7));
            Assert.That(hit.Found && hit.HasReliableSlope, Is.True);
            Assert.That(hit.SlopeDegrees, Is.EqualTo(angle).Within(1.1f));
            Assert.That(hit.Normal.y, Is.Positive);
            Assert.That(Vector2.Dot(hit.Tangent, hit.Normal), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(hit.MeetsLimits(5f, 0.9f), Is.EqualTo(direction == 0));
            Assert.That(hit.SupportedFraction, direction == 0 ? Is.EqualTo(1f) : Is.LessThan(0.5f));
            Assert.That(terrain.Mask.IsSolid(hit.Cell.x, hit.Cell.y), Is.True);
            Assert.That(terrain.Mask.IsSolid(hit.Cell.x, hit.Cell.y + 1), Is.False);
            Assert.That(TerrainLandingUtility.TryFindFloor(terrain, query.Origin.x - .5f, query.Origin.x + .5f,
                query.Origin.y, query.Origin.y - query.MaxDrop, out var floor), Is.True);
            Assert.That(hit.Contact.y, Is.EqualTo(floor.WorldY));
            Physics2D.SyncTransforms();
            var ray = Physics2D.Raycast(new Vector2(hit.Contact.x, query.Origin.y), Vector2.down, query.MaxDrop);
            Assert.That(ray.collider, Is.SameAs(terrain.GetComponent<CustomCollider2D>()));
            Assert.That(ray.point.y, Is.EqualTo(hit.Contact.y).Within(Pixel * 0.01f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CurvedSurfaceProducesStableLocalSlope(bool crater)
        {
            var terrain = CreateTerrain((x, y) => x >= 50 && x < 150 &&
                y <= 90 + (crater ? 1 : -1) * (x - 100) * (x - 100) / 88);
            var tuning = SurfaceSampling.Default;
            tuning.sampleCount = 11;
            Span<SurfaceSample> samples = stackalloc SurfaceSample[SurfaceSampling.MaxSamples];
            var query = new SurfaceQuery(World(terrain, 100.5f, 130), .8f, 1.5f, tuning);
            var hit = DynamicSurfaceSolver.FindBelow(terrain, query, samples, out int count);

            Assert.That(count, Is.EqualTo(11));
            Assert.That(hit.HasReliableSlope, Is.True);
            Assert.That(hit.SlopeDegrees, Is.Zero.Within(1f));
            Assert.That(hit.SupportedFraction, Is.GreaterThan(0.1f));
        }

        [Test]
        public void NarrowPlatformCanBeFoundEvenBetweenSamplesAndDoesNotIncludeTheLedgeBelow()
        {
            var terrain = CreateTerrain((x, y) => x >= 60 && x < 155 &&
                (y <= 70 || x is >= 113 and < 115 && y <= 100));
            var hit = DynamicSurfaceSolver.FindBelow(terrain, Query(terrain, 100, 130, 1f));
            Assert.That(hit.Found, Is.True);
            Assert.That(hit.Cell.y, Is.EqualTo(100));
            Assert.That(hit.SupportWidth, Is.EqualTo(2 * Pixel).Within(0.0001f));
            Assert.That(hit.SupportedFraction, Is.EqualTo(2 * Pixel).Within(0.0001f));
            Assert.That(hit.HasReliableSlope, Is.False);
            Assert.That(hit.MeetsLimits(85f, 0f), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void GapAndForeignComponentDoNotContributeToTheSameFootprint(bool connectedUnderGap)
        {
            var terrain = CreateTerrain((x, y) => x >= 48 && x < 154 &&
                (y <= (x <= 88 || x >= 100 ? 90 : -1) || connectedUnderGap && y <= 40));
            Assert.That(terrain.Topology.ComponentCount, Is.EqualTo(connectedUnderGap ? 1 : 2));
            var query = Query(terrain, 94, 120, 1f, .6f);
            Span<SurfaceSample> samples = stackalloc SurfaceSample[7];
            var hit = DynamicSurfaceSolver.FindBelow(terrain, query, samples, out _);

            Assert.That(hit.Cell.x, Is.EqualTo(88));
            Assert.That(hit.SupportWidth, Is.EqualTo(27 * Pixel).Within(0.0001f));
            Assert.That(hit.SupportedFraction, Is.EqualTo(27 * Pixel).Within(0.0001f));
            Assert.That(samples[3].Status, Is.EqualTo(SurfaceSampleStatus.Missing));
            Assert.That(samples[5].Status, Is.EqualTo(connectedUnderGap
                ? SurfaceSampleStatus.OutsideFit : SurfaceSampleStatus.OtherComponent));
        }

        [Test]
        public void NearbyDecksJoinedOutsideTheFootprintDoNotFormOneSurface()
        {
            var terrain = CreateTerrain((x, y) => x >= 48 && x < 154 &&
                (y <= 90 || y is >= 94 and <= 95 && x <= 100 || x < 55 && y <= 95));
            Assert.That(terrain.Topology.ComponentCount, Is.EqualTo(1));
            var hit = DynamicSurfaceSolver.FindBelow(terrain, Query(terrain, 100, 128, 1f));
            Assert.That(hit.SupportedFraction, Is.EqualTo(33 * Pixel).Within(0.0001f));
            Assert.That(hit.SlopeDegrees, Is.Zero.Within(0.01f));
        }

        [TestCase(0f)]
        [TestCase(.62f)]
        [TestCase(-.62f)]
        public void GroundPoseFitsAContinuousProjectedFootAndKeepsTheActualAnchor(float slope)
        {
            var terrain = CreateTerrain((x, y) => y <= 95 + Mathf.FloorToInt(slope * (x - 100)));
            var footprint = terrain.gameObject.AddComponent<BuildingFootprint>();
            Vector2 size = new Vector2(.30f, .45f);
            Vector2 start = World(terrain, 100.5f, 150f);
            Assert.IsTrue(BuildingGroundPose.TrySolve(terrain, start.x, start.y, start.y - 2f, size, footprint, out var pose));
            Assert.That(pose.Surface.SlopeDegrees, Is.EqualTo(Mathf.Atan(slope) * Mathf.Rad2Deg).Within(1.2f));
            Assert.That(pose.Anchor.x, Is.EqualTo(start.x));
            Assert.That(Vector2.Distance(pose.Position - (Vector2)(pose.Rotation * Vector2.up) * size.y, pose.Anchor),
                Is.LessThan(.0001f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void GroundPoseRejectsSteepTerrainAndInsufficientContinuousSupport(bool platform)
        {
            var terrain = CreateTerrain((x, y) => platform
                ? x >= 94 && x <= 106 && y <= 96
                : y <= 95 + Mathf.FloorToInt(1.2f * (x - 100)));
            var footprint = terrain.gameObject.AddComponent<BuildingFootprint>();
            Vector2 start = World(terrain, 100.5f, 160f);
            Assert.IsFalse(BuildingGroundPose.TrySolve(terrain, start.x, start.y, start.y - 2f,
                new Vector2(.30f, .45f), footprint, out _));
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void GroundPoseSupportsAContinuousRoundedHillOrShallowCrater(int curvature)
        {
            var terrain = CreateTerrain((x, y) => x >= 54 && x <= 146 &&
                y <= 95 + curvature * ((x - 100) * (x - 100) / 100));
            var footprint = terrain.gameObject.AddComponent<BuildingFootprint>();
            Vector2 start = World(terrain, 100.5f, 135f);
            Assert.IsTrue(BuildingGroundPose.TrySolve(terrain, start.x, start.y, start.y - 1f,
                new Vector2(.30f, .45f), footprint, out var pose));
            Assert.That(pose.Surface.SlopeDegrees, Is.Zero.Within(1f));
        }

        [Test]
        public void PointUsesTopBoundaryAndReportsMissingUnavailableAndInvalidQueries()
        {
            var terrain = CreateTerrain((x, y) => x >= 50 && x < 150 && y <= 90);
            var point = Query(terrain, 80.25f, 120, 0f);
            var hit = DynamicSurfaceSolver.FindBelow(terrain, point);

            Assert.That(hit.Contact, Is.EqualTo(World(terrain, 80.25f, 91f)));
            Assert.That(hit.HasReliableSlope, Is.False);
            Assert.That(hit.SupportWidth, Is.Zero);
            Assert.That(hit.SupportedFraction, Is.EqualTo(1f));
            Assert.That(DynamicSurfaceSolver.FindBelow(terrain, Query(terrain, 80.25f, 90f, 0f)).Status,
                Is.EqualTo(SurfaceStatus.NoSurface), "Query starts inside solid");
            Assert.That(DynamicSurfaceSolver.FindBelow(terrain, Query(terrain, 400f, 130f, 1f)).Status,
                Is.EqualTo(SurfaceStatus.NoSurface));
            Assert.That(DynamicSurfaceSolver.FindBelow(terrain, new SurfaceQuery(Vector2.zero, 1f, -1f)).Status,
                Is.EqualTo(SurfaceStatus.InvalidQuery));
            Assert.That(DynamicSurfaceSolver.FindBelow((DestructibleTerrain)null, point).Status,
                Is.EqualTo(SurfaceStatus.TerrainUnavailable));
        }

        [Test]
        public void SelectsHighestTerrainAndBreaksTiesByAuthoredId()
        {
            var first = CreateTerrain((x, y) => y <= 90, 3);
            var second = CreateTerrain((x, y) => y <= 90, 2);
            var terrains = new[] { first, second };
            var query = Query(first, 80, 130, 0f);
            var tie = DynamicSurfaceSolver.FindBelow(terrains, query);
            Assert.That(tie.TerrainId, Is.EqualTo(2));

            first.transform.position += Vector3.up * Pixel;
            var highest = DynamicSurfaceSolver.FindBelow(terrains, query);
            Assert.That(highest.TerrainId, Is.EqualTo(3));
            Assert.That(highest.IsContinuationOf(tie), Is.False);
        }

        [Test]
        public void RepeatedCutsExposeNewContactsAndContinuationUsesTheSurvivingSide()
        {
            var terrain = CreateTerrain((x, y) => x >= 50 && x < 150 && y <= 90);
            var leftQuery = Query(terrain, 70.5f, 125f, 0f, 3f);
            var centerQuery = Query(terrain, 100.5f, 125f, 0f, 3f);
            var rightQuery = Query(terrain, 130.5f, 125f, 0f, 3f);
            var pristine = DynamicSurfaceSolver.FindBelow(terrain, centerQuery);

            Assert.That(terrain.ApplyDestruction(100, 90, 9), Is.Positive);
            var first = DynamicSurfaceSolver.FindBelow(terrain, centerQuery);
            Assert.That(first.Contact.y, Is.LessThan(pristine.Contact.y));
            Assert.That(first.IsContinuationOf(pristine), Is.True);
            Assert.That(terrain.ApplyDestruction(100, 90, 9), Is.Zero);
            Assert.That(DynamicSurfaceSolver.FindBelow(terrain, centerQuery).Revision, Is.EqualTo(first.Revision));

            Assert.That(terrain.ApplyDestruction(100, 90, 15), Is.Positive);
            var deeper = DynamicSurfaceSolver.FindBelow(terrain, centerQuery);
            Assert.That(deeper.Contact.y, Is.LessThan(first.Contact.y));
            Assert.That(deeper.IsContinuationOf(pristine), Is.False);
            var leftBeforeSplit = DynamicSurfaceSolver.FindBelow(terrain, leftQuery);
            for (int y = 0; y <= 90; y += 12)
                terrain.ApplyDestruction(100, y, 7);

            // The final cut above overlaps existing damage. Reuse the current labels for the split.
            var left = DynamicSurfaceSolver.FindBelow(terrain, leftQuery);
            var right = DynamicSurfaceSolver.FindBelow(terrain, rightQuery);
            var gap = DynamicSurfaceSolver.FindBelow(terrain, centerQuery);
            Assert.That(left.IsContinuationOf(right), Is.False);
            Assert.That(left.ComponentId, Is.Not.EqualTo(right.ComponentId));
            Assert.That(gap.Status, Is.EqualTo(SurfaceStatus.NoSurface));
            Assert.That(left.IsContinuationOf(leftBeforeSplit), Is.False, "Stale ids must not be guessed");
        }

        private DestructibleTerrain CreateTerrain(Func<int, int, bool> coverage, int id = 1)
        {
            var texture = new Texture2D(TerrainMask.Width, TerrainMask.Height, TextureFormat.RGBA32, false);
            objects.Add(texture);
            var pixels = new Color32[TerrainMask.Width * TerrainMask.Height];
            for (int y = 0; y < TerrainMask.Height; y++)
                for (int x = 0; x < TerrainMask.Width; x++)
                    if (coverage(x, y))
                        pixels[y * TerrainMask.Width + x] = new Color32(255, 255, 255, 255);
            texture.SetPixels32(pixels);
            texture.Apply();

            var root = new GameObject("Surface solver test terrain");
            objects.Add(root);
            root.SetActive(false);
            root.transform.position = new Vector3(12.75f, -4.25f);
            root.AddComponent<TerrainColliderBuilder>();
            root.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            var terrain = root.AddComponent<DestructibleTerrain>();
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            typeof(DestructibleTerrain).GetField("authoredCoverage", flags).SetValue(terrain, texture);
            typeof(DestructibleTerrain).GetField("terrainId", flags).SetValue(terrain, id);
            root.SetActive(true);
            return terrain;
        }

        private static SurfaceQuery Query(DestructibleTerrain terrain, float x, float y, float width, float drop = 2f) =>
            new SurfaceQuery(World(terrain, x, y), width, drop);

        private static Vector2 World(DestructibleTerrain terrain, float x, float y) =>
            (Vector2)terrain.transform.position + new Vector2(x * Pixel, y * Pixel);
    }
}
