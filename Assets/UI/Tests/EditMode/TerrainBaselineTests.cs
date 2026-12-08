using NUnit.Framework;
using PirateGame.Gameplay.Terrain;
using UnityEditor;
using UnityEngine;

namespace PirateGame.UI.Tests
{
    public class TerrainBaselineTests
    {
        [Test]
        public void DiagnosticLevelArtworkUsesIndependentImportedDimensionsAndTheExistingPhysicalMask()
        {
            var definition = AssetDatabase.LoadAssetAtPath<TerrainArtworkDefinition>(
                "Assets/Gameplay/Art/Terrain/Diagnostics/Level01_Artwork_Diagnostic.asset");
            Assert.IsNotNull(definition);
            Assert.That(definition.ArtworkResolution, Is.EqualTo(new Vector2Int(2048, 1024)));
            Assert.That(definition.CollisionResolution, Is.EqualTo(new Vector2Int(800, 352)));
            Assert.That(definition.GridAt(new Vector2(-6.25f, -4.2f)).Bounds.size, Is.EqualTo(new Vector2(12.5f, 5.5f)));
            Assert.IsFalse(definition.Body.isReadable);
            Assert.IsTrue(definition.CollisionMask.isReadable);
            var mask = TerrainMask.CreateLevel01(roundCorners: true);
            var pixels = definition.CollisionMask.GetPixels32();
            for (int y = 0; y < TerrainMask.Height; y++)
            for (int x = 0; x < TerrainMask.Width; x++)
                if ((pixels[y * TerrainMask.Width + x].a >= 128) != mask.IsSolid(x,y))
                    Assert.Fail($"The authored mask differs from the previous Level_01 mask at {x},{y}.");
        }

        [Test]
        public void Level01MaskHasExpectedInitialContents()
        {
            Assert.AreEqual(0x3F3A8259u,TerrainMask.CreateLevel01().Checksum());
        }

        [Test]
        public void RoundedLevel01BaselineIsDeterministicAndKeepsAllThreePlateaus()
        {
            var mask=TerrainMask.CreateLevel01(roundCorners:true);
            Assert.AreEqual(0x3024A2D1u,mask.Checksum());
            Assert.AreEqual(143,mask.GetOriginalSurfaceHeight(80));
            Assert.AreEqual(237,mask.GetOriginalSurfaceHeight(400));
            Assert.AreEqual(143,mask.GetOriginalSurfaceHeight(720));
            for (int x=0;x<TerrainMask.Width;x++)
                Assert.AreEqual(mask.GetOriginalSurfaceHeight(x),
                    mask.GetOriginalSurfaceHeight(TerrainMask.Width-x-1));
        }
    }
}
