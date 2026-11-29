using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    public sealed class DestructibleTerrainCoreTests
    {
        [Test]
        public void Level01MaskHasExpectedInitialChecksum()
        {
            TerrainMask mask = TerrainMask.CreateLevel01();
            Assert.That(mask.Width, Is.EqualTo(TerrainMask.Level01Width));
            Assert.That(mask.Height, Is.EqualTo(TerrainMask.Level01Height));
            Assert.That(mask.PixelsPerUnit, Is.EqualTo(TerrainMask.Level01PixelsPerUnit));
            Assert.That(mask.Checksum(), Is.EqualTo(0x3F3A8259u));
        }

        [Test]
        public void CannonBrawlArenaMaskMatchesPlatformElevationsAndProtectsHqAndGoldDepositBedrock()
        {
            TerrainMask mask = TerrainMask.CreateCannonBrawlArena();
            Vector2 origin = TerrainMask.DefaultArenaOrigin;
            int ppu = mask.PixelsPerUnit;

            float SampleSurfaceY(float worldX)
            {
                int px = Mathf.FloorToInt((worldX - origin.x) * ppu);
                Assert.That(mask.TryGetHighestSolidY(px, out int topY), Is.True, $"Missing solid column at worldX={worldX}");
                return origin.y + (topY + 1) / (float)ppu;
            }

            Assert.That(SampleSurfaceY(-12.5f), Is.EqualTo(-0.5f).Within(0.04f));
            Assert.That(SampleSurfaceY(-9.5f), Is.EqualTo(-0.5f).Within(0.04f));
            Assert.That(SampleSurfaceY(-4.5f), Is.EqualTo(-2.0f).Within(0.04f));
            Assert.That(SampleSurfaceY(0.0f), Is.EqualTo(-1.25f).Within(0.04f));
            Assert.That(SampleSurfaceY(9.5f), Is.EqualTo(-0.5f).Within(0.04f));
            Assert.That(SampleSurfaceY(12.5f), Is.EqualTo(-0.5f).Within(0.04f));

            uint initialChecksum = mask.Checksum();

            // HQs (-12.5, +12.5) and all 4 Gold Deposits (-9.5, -2.0, +2.0, +9.5) sit on protected bedrock.
            float[] protectedXs = { -12.5f, -9.5f, -2.0f, 2.0f, 9.5f, 12.5f };
            for (int i = 0; i < protectedXs.Length; i++)
            {
                int px = Mathf.RoundToInt((protectedXs[i] - origin.x) * ppu);
                Assert.That(mask.TryGetHighestSolidY(px, out int topY), Is.True);
                Assert.That(mask.IsProtected(px, topY), Is.True, $"Top cell at x={protectedXs[i]} should be protected bedrock.");

                int removedProtected = mask.EraseCircle(px, topY - 4, radius: 10);
                Assert.That(removedProtected, Is.Zero, $"Protected bedrock under x={protectedXs[i]} must not be carved.");
            }

            Assert.That(mask.Checksum(), Is.EqualTo(initialChecksum));

            // Open terrain (x = -4.5, y = -2.0) must carve cleanly.
            int openPx = Mathf.RoundToInt((-4.5f - origin.x) * ppu);
            Assert.That(mask.TryGetHighestSolidY(openPx, out int openTopY), Is.True);
            int removedOpen = mask.EraseCircle(openPx, openTopY, radius: 16);
            Assert.That(removedOpen, Is.GreaterThan(0));
            Assert.That(mask.Checksum(), Is.Not.EqualTo(initialChecksum));
        }

        [Test]
        public void TerrainTopologySplitsComponentsPrunesSmallDebrisAndPreservesProtectedBedrock()
        {
            TerrainMask mask = TerrainMask.CreateLevel01();
            var topology = new TerrainTopology(mask.Width, mask.Height);
            topology.Rebuild(mask, minimumComponentPixels: 16);
            Assert.That(topology.ComponentCount, Is.EqualTo(1));

            // Isolate a 1px unprotected cell in open Level_01 area; debris pruning removes it.
            for (int y = 99; y <= 101; y++)
            {
                for (int x = 99; x <= 101; x++)
                {
                    if (x != 100 || y != 100)
                    {
                        mask.RemoveCell(y * mask.Width + x);
                    }
                }
            }

            topology.Rebuild(mask, minimumComponentPixels: 16);
            Assert.That(mask.IsSolid(100, 100), Is.False);
            Assert.That(topology.RemovedDebrisPixels, Is.EqualTo(1));

            // Isolate a 1px protected cell; debris pruning must NOT remove protected bedrock.
            mask.MarkProtectedRect(120, 120, 100, 100);
            for (int y = 99; y <= 101; y++)
            {
                for (int x = 119; x <= 121; x++)
                {
                    if (x != 120 || y != 100)
                    {
                        mask.RemoveCell(y * mask.Width + x);
                    }
                }
            }

            topology.Rebuild(mask, minimumComponentPixels: 16);
            Assert.That(mask.IsSolid(120, 100), Is.True);
        }

        [Test]
        public void TerrainSurfaceLayerDetectsInitialSurfaceNormalCraterAndCavitySeparation()
        {
            const int x = 400;
            TerrainMask mask = TerrainMask.CreateLevel01();

            Assert.That(TerrainSurfaceLayer.TryCapture(mask, x, 236, 3, out TerrainSurfaceLayer.SurfaceColumn originalSurface), Is.True);
            Assert.That(originalSurface.BottomY, Is.EqualTo(0));
            Assert.That(originalSurface.TopY, Is.EqualTo(236));
            Assert.That(TerrainSurfaceLayer.IsSameLayer(mask, originalSurface, x, 236), Is.True);

            // Cavity below column 400 splits the original continuous column into an upper slab and lower floor.
            mask.EraseCircle(x, 100, 30);
            var columns = new TerrainSurfaceLayer.SurfaceColumn[mask.Width];
            columns[x] = originalSurface;
            int narrowed = BuildingSupportRules.NarrowGroundedColumns(mask, columns);
            Assert.That(narrowed, Is.EqualTo(1));
            Assert.That(columns[x].BottomY, Is.EqualTo(131));
            Assert.That(TerrainSurfaceLayer.IsSameLayer(mask, columns[x], x, 200), Is.True);
            Assert.That(TerrainSurfaceLayer.IsSameLayer(mask, columns[x], x, 69), Is.False);
        }

        [Test]
        public void TerrainJournalCommitsValidCutsReplaysDeterministicallyAndRejectsBadSequenceOrChecksum()
        {
            TerrainMask hostMask = TerrainMask.CreateCannonBrawlArena();
            TerrainTopology hostTopology = new TerrainTopology(hostMask.Width, hostMask.Height);
            hostTopology.Rebuild(hostMask, 16);

            TerrainMask guestMask = TerrainMask.CreateCannonBrawlArena();
            TerrainTopology guestTopology = new TerrainTopology(guestMask.Width, guestMask.Height);
            guestTopology.Rebuild(guestMask, 16);

            int Cut(TerrainMask m, TerrainTopology t, int cx, int cy, int r)
            {
                int removed = m.EraseCircle(cx, cy, r);
                if (removed <= 0) return 0;
                t.Rebuild(m, 16);
                return removed + t.RemovedDebrisPixels;
            }

            int lastReq = 0, hostSeq = 0, guestSeq = 0;
            int openX = Mathf.RoundToInt((-4.5f - TerrainMask.DefaultArenaOrigin.x) * hostMask.PixelsPerUnit);
            int openY = 127;

            // Out-of-bounds or invalid radius rejected cleanly.
            Assert.That(TerrainJournal.Commit(1, hostMask, hostTopology,
                new TerrainCutRequest { TerrainId = 1, X = -1, Y = openY, Radius = 12, RequestId = 1 },
                (cx, cy, r) => Cut(hostMask, hostTopology, cx, cy, r), ref lastReq, ref hostSeq, out _), Is.Zero);
            Assert.That(TerrainJournal.Commit(1, hostMask, hostTopology,
                new TerrainCutRequest { TerrainId = 1, X = openX, Y = openY, Radius = 512, RequestId = 1 },
                (cx, cy, r) => Cut(hostMask, hostTopology, cx, cy, r), ref lastReq, ref hostSeq, out _), Is.Zero);

            int committed = TerrainJournal.Commit(1, hostMask, hostTopology,
                new TerrainCutRequest { TerrainId = 1, X = openX, Y = openY, Radius = 16, RequestId = 1 },
                (cx, cy, r) => Cut(hostMask, hostTopology, cx, cy, r), ref lastReq, ref hostSeq, out TerrainCommitRecord first);
            Assert.That(committed, Is.GreaterThan(0));

            // Stale request ID is rejected.
            Assert.That(TerrainJournal.Commit(1, hostMask, hostTopology,
                new TerrainCutRequest { TerrainId = 1, X = openX, Y = openY, Radius = 16, RequestId = 1 },
                (cx, cy, r) => Cut(hostMask, hostTopology, cx, cy, r), ref lastReq, ref hostSeq, out _), Is.Zero);

            // Corrupt checksum fails replay.
            TerrainCommitRecord corrupted = first;
            corrupted.Checksum ^= 0x1u;
            int tempSeq = 0;
            Assert.That(TerrainJournal.Replay(1, guestMask, guestTopology, corrupted,
                (cx, cy, r) => Cut(guestMask, guestTopology, cx, cy, r), ref tempSeq), Is.False);

            // Valid replay succeeds and matches checksum & revision (note first fail didn't mutate guest because checksum failed after cut, so test fresh guest).
            TerrainMask cleanGuestMask = TerrainMask.CreateCannonBrawlArena();
            TerrainTopology cleanGuestTopology = new TerrainTopology(cleanGuestMask.Width, cleanGuestMask.Height);
            cleanGuestTopology.Rebuild(cleanGuestMask, 16);
            Assert.That(TerrainJournal.Replay(1, cleanGuestMask, cleanGuestTopology, first,
                (cx, cy, r) => Cut(cleanGuestMask, cleanGuestTopology, cx, cy, r), ref guestSeq), Is.True);
            Assert.That(cleanGuestMask.Checksum(), Is.EqualTo(hostMask.Checksum()));
            Assert.That(cleanGuestTopology.Revision, Is.EqualTo(hostTopology.Revision));
        }

        [Test]
        public void BuildingSupportRulesRejectsDifferentTerrainComponentAndSurfaceLayer()
        {
            TerrainMask mask = TerrainMask.CreateLevel01();
            var topology = new TerrainTopology(mask.Width, mask.Height);
            topology.Rebuild(mask, 16);

            var columns = new TerrainSurfaceLayer.SurfaceColumn[mask.Width];
            Assert.That(TerrainSurfaceLayer.TryCapture(mask, 400, 236, 3, out columns[400]), Is.True);

            Assert.That(BuildingSupportRules.EvaluateLandingRejection(
                hitTerrainId: 2, sourceTerrainId: 1, sourceComponent: 1,
                mask, topology, columns, row: 236, firstX: 400, lastX: 400),
                Is.EqualTo(DestructionReason.DifferentTerrain));

            Assert.That(BuildingSupportRules.EvaluateLandingRejection(
                hitTerrainId: 1, sourceTerrainId: 1, sourceComponent: 99,
                mask, topology, columns, row: 236, firstX: 400, lastX: 400),
                Is.EqualTo(DestructionReason.DifferentTerrainComponent));

            Assert.That(BuildingSupportRules.EvaluateLandingRejection(
                hitTerrainId: 1, sourceTerrainId: 1, sourceComponent: topology.GetComponentId(400, 236),
                mask, topology, columns, row: 236, firstX: 400, lastX: 400),
                Is.EqualTo(DestructionReason.None));
        }
    }
}
