using System.Collections;
using NUnit.Framework;
using PirateGame.Gameplay.Terrain;
using UnityEngine;
using UnityEngine.TestTools;

namespace PirateGame.UI.Tests
{
    public class TerrainJournalTests
    {
        [UnityTest]
        public IEnumerator DeterministicCutsAndValidation()
        {
            var host = CreateField();
            var guest = CreateField();
            try
            {
                int seq = 0, replay = 0, last = 0, changed = 0, before = 0;
                host.TerrainChanged += () => changed++;
                host.TerrainWillChange += () => before++;
                var cut = new TerrainCut { Terrain = host.TerrainId, X = 300, Y = 100, Radius = 20, Request = 1 };
                Assert.AreEqual(host.Mask.Checksum(), guest.Mask.Checksum());
                cut.X = -1;
                Assert.Zero(TerrainJournal.Commit(host,cut,ref last,ref seq,out _));
                cut.X = 300; cut.Radius = 129;
                Assert.Zero(TerrainJournal.Commit(host,cut,ref last,ref seq,out _));
                cut.Radius = 20; cut.Terrain++;
                Assert.Zero(TerrainJournal.Commit(host,cut,ref last,ref seq,out _));
                cut.Terrain--; cut.Y = 340;
                Assert.Zero(TerrainJournal.Commit(host,cut,ref last,ref seq,out _));
                cut.Request++; cut.Y = 100;
                Assert.Positive(TerrainJournal.Commit(host,cut,ref last,ref seq,out var first));
                Assert.Zero(TerrainJournal.Commit(host,cut,ref last,ref seq,out _));
                cut.X += 22; cut.Request++;
                Assert.Positive(TerrainJournal.Commit(host,cut,ref last,ref seq,out var second));
                Assert.IsFalse(TerrainJournal.Replay(guest,second,ref replay));
                Assert.IsTrue(TerrainJournal.Replay(guest,first,ref replay));
                Assert.IsFalse(TerrainJournal.Replay(guest,first,ref replay));
                Assert.IsTrue(TerrainJournal.Replay(guest,second,ref replay));
                Assert.AreEqual(host.Mask.Checksum(),guest.Mask.Checksum());
                Assert.AreEqual(2,before); Assert.AreEqual(2,changed);
                cut.X += 22; cut.Request++;
                TerrainJournal.Commit(host,cut,ref last,ref seq,out var bad);
                bad.Checksum++;
                Assert.IsFalse(TerrainJournal.Replay(guest,bad,ref replay));
            }
            finally { Object.Destroy(host.gameObject); Object.Destroy(guest.gameObject); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator OfflineCutAndDetachedDebrisMatch()
        {
            var a = CreateField();
            var b = CreateField();
            try
            {
                foreach (var field in new[] { a,b })
                {
                    // Isolate one solid cell behind a one-pixel gap.
                    for (int y=99; y<=101; y++)
                        for (int x=99; x<=101; x++)
                            if (x!=100 || y!=100) field.Mask.RemoveCell(y*TerrainMask.Width+x);
                    Assert.Positive(field.ApplyDestruction(200,100,5));
                    Assert.IsFalse(field.Mask.IsSolid(100,100));
                    Assert.Positive(field.Topology.RemovedDebrisPixels);
                }
                Assert.AreEqual(a.Mask.Checksum(),b.Mask.Checksum());
            }
            finally { Object.Destroy(a.gameObject); Object.Destroy(b.gameObject); }
            yield return null;
        }

        static DestructibleTerrain CreateField()
        {
            var obj = new GameObject("Terrain test");
            obj.AddComponent<TerrainColliderBuilder>();
            return obj.AddComponent<DestructibleTerrain>();
        }
    }
}
