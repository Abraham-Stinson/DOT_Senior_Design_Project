using NUnit.Framework;
using PirateGame.Gameplay.Terrain;
using UnityEditor;
using UnityEngine;

namespace PirateGame.UI.Tests
{
    public class TerrainBaselineTests
    {
        [TestCase("Campaign_02_R1", "Island_01", 281, 240)]
        [TestCase("Campaign_02_R1", "Island_02", 278, 200)]
        [TestCase("Campaign_02_R1", "Island_03", 232, 87)]
        [TestCase("Campaign_02_R1", "Island_04", 323, 286)]
        [TestCase("Campaign_03_R1", "Island_01", 230, 245)]
        [TestCase("Campaign_03_R1", "Island_02", 297, 200)]
        [TestCase("Campaign_03_R1", "Island_03", 219, 89)]
        [TestCase("Campaign_03_R1", "Island_04", 204, 90)]
        [TestCase("Campaign_03_R1", "Island_05", 298, 315)]
        public void CampaignR1ImportsArtworkAndPhysicsAtTheApprovedScale(string terrain, string island, int width, int height)
        {
            var definition = AssetDatabase.LoadAssetAtPath<TerrainArtworkDefinition>(
                $"Assets/Gameplay/Art/Terrain/{terrain}/{island}/{island}.asset");
            Assert.IsNotNull(definition);
            var grid = definition.GridAt(Vector2.zero);
            Assert.That(grid.Dimensions, Is.EqualTo(new Vector2Int(width, height)));
            Assert.That(grid.PixelsPerUnit, Is.EqualTo(64));
            foreach (var layer in new[] { definition.BackVegetation, definition.Body, definition.FrontVegetation })
            {
                Assert.IsNotNull(layer);
                Assert.That(new Vector2Int(layer.width, layer.height), Is.EqualTo(grid.Dimensions * 3));
                CheckImport(layer, 192, srgb: true, FilterMode.Bilinear);
            }
            CheckImport(definition.CollisionMask, 64, srgb: false, FilterMode.Point);
            Assert.IsTrue(definition.CollisionMask.isReadable);
        }

        private static void CheckImport(Texture2D texture, int ppu, bool srgb, FilterMode filter)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture));
            Assert.That(importer.spritePixelsPerUnit, Is.EqualTo(ppu), texture.name);
            Assert.That(importer.sRGBTexture, Is.EqualTo(srgb), texture.name);
            Assert.That(importer.filterMode, Is.EqualTo(filter), texture.name);
            Assert.That(importer.wrapMode, Is.EqualTo(TextureWrapMode.Clamp), texture.name);
            Assert.That(importer.npotScale, Is.EqualTo(TextureImporterNPOTScale.None), texture.name);
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed), texture.name);
            Assert.IsFalse(importer.mipmapEnabled, texture.name);
        }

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
