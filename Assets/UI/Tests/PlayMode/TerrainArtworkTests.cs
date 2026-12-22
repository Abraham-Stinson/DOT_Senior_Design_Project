#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using PirateGame.Gameplay.Terrain;
using UnityEditor;
using UnityEngine;

namespace PirateGame.UI.Tests
{
    public sealed class TerrainArtworkTests
    {
        private const string Art = "Assets/Gameplay/Art/Terrain/";
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        internal static TerrainArtworkDefinition DiagnosticIsland() =>
            AssetDatabase.LoadAssetAtPath<TerrainArtworkDefinition>(Art + "Diagnostics/Island_Artwork_Diagnostic.asset");

        [Test]
        public void OrganicImpactIsRepeatableAndStaysNearNominalCircleArea()
        {
            TerrainMask Field() => TerrainMask.CreateAuthored((x, y) => true, 160, 120, 64);
            var first = Field();
            var replay = Field();
            var circle = Field();
            var impact = new TerrainImpact(70, 60, 26, true);
            int area = first.EraseImpact(impact);
            Assert.AreEqual(area, replay.EraseImpact(new TerrainImpact(70, 60, 26, true)));
            Assert.AreEqual(first.Checksum(), replay.Checksum());
            Assert.Zero(first.EraseImpact(impact));
            int nominal = circle.EraseCircle(70, 60, 26);
            Assert.That(area, Is.InRange(nominal * .96f, nominal * 1.04f));
            Assert.AreNotEqual(first.Checksum(), circle.Checksum());
            var nearby = new TerrainImpact(71, 60, 26, true);
            bool different = false;
            for (int y = 30; y <= 90; y++)
            for (int x = 40; x <= 100; x++)
                different |= impact.Includes(x, y) != nearby.Includes(x + 1, y);
            Assert.IsTrue(different);
        }

        internal static DestructibleTerrain CreateField(TerrainArtworkDefinition definition, Vector2 origin, bool procedural = false)
        {
            var root = new GameObject(definition ? definition.name : "Procedural terrain fixture");
            root.SetActive(false);
            root.transform.position = origin;
            root.AddComponent<TerrainColliderBuilder>();
            root.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            var terrain = root.AddComponent<DestructibleTerrain>();
            typeof(DestructibleTerrain).GetField("artwork", Private).SetValue(terrain, definition);
            if (procedural)
            {
                var appearance = root.AddComponent<TerrainSurfaceAppearance>();
                typeof(TerrainSurfaceAppearance).GetField("surfaceShader", Private).SetValue(appearance,
                    AssetDatabase.LoadAssetAtPath<Shader>(Art + "TerrainSurface.shader"));
                typeof(TerrainSurfaceAppearance).GetField("contactShader", Private).SetValue(appearance,
                    AssetDatabase.LoadAssetAtPath<Shader>(Art + "TerrainContact.shader"));
                typeof(DestructibleTerrain).GetField("surfaceAppearance", Private).SetValue(terrain, appearance);
            }
            root.SetActive(true);
            return terrain;
        }

        [Test]
        public void IndependentArtworkMasksAndNonDefaultCollisionGridAgreeWithPhysics()
        {
            var definition = DiagnosticIsland();
            Assert.IsNotNull(definition);
            var a = CreateField(definition, new Vector2(-4.25f, 15.75f));
            var b = CreateField(definition, new Vector2(3f, 18f));
            try
            {
                Assert.That(definition.ArtworkResolution, Is.EqualTo(new Vector2Int(768, 384)));
                Assert.That(a.Grid.Dimensions, Is.EqualTo(new Vector2Int(192, 96)));
                Assert.That(a.Grid.PixelsPerUnit, Is.EqualTo(48));
                Assert.That(a.Grid.Size, Is.EqualTo(new Vector2(4, 2)));
                Assert.That(a.Grid.WorldToArtworkUV(a.Grid.Origin + a.Grid.Size), Is.EqualTo(Vector2.one));
                Assert.That(a.Grid.WorldToCell(a.Grid.ArtworkUVToWorld(new Vector2(.5f, .5f))),
                    Is.EqualTo(new Vector2Int(96, 48)));
                Assert.That(a.Grid.WorldToCell(a.Grid.CellToWorld(new Vector2(105.5f, 64.5f))),
                    Is.EqualTo(new Vector2Int(105, 64)));
                Assert.That(a.Topology.ComponentCount, Is.EqualTo(1));
                Assert.That(a.Mask.IsSolid(96, 48), Is.True, "Transparent artwork rectangle is physically solid");
                Assert.AreNotSame(a.ArtworkVisual.Visibility, b.ArtworkVisual.Visibility);
                Assert.AreNotSame(a.Mask, b.Mask);
                var aRenderer = a.transform.Find("Terrain artwork/Terrain Body").GetComponent<SpriteRenderer>();
                var bRenderer = b.transform.Find("Terrain artwork/Terrain Body").GetComponent<SpriteRenderer>();
                Assert.AreSame(definition.Body, aRenderer.sprite.texture);
                Assert.AreSame(aRenderer.sharedMaterial, bRenderer.sharedMaterial);
                Assert.IsNull(a.transform.Find("Terrain artwork/Front Vegetation"));
                Assert.IsNull(a.transform.Find("Terrain artwork/Back Vegetation"));
                Assert.That(Vector2.Distance(aRenderer.bounds.min, a.Grid.Origin), Is.LessThan(.0001f));
                Assert.That(Vector2.Distance(aRenderer.bounds.max, a.Grid.Bounds.max), Is.LessThan(.0001f));

                Physics2D.SyncTransforms();
                var origin = a.Grid.CellToWorld(new Vector2(96.5f, 100f));
                var surface = DynamicSurfaceSolver.FindBelow(a, new SurfaceQuery(origin, 0f, 2f));
                var hit = Physics2D.Raycast(origin, Vector2.down, 2f);
                Assert.That(hit.collider, Is.SameAs(a.GetComponent<CustomCollider2D>()));
                Assert.That(hit.point.y, Is.EqualTo(surface.Contact.y).Within(.0001f));
                Assert.That(a.ApplyDestruction(96, 48, 8), Is.Positive);
                Assert.That(definition.CollisionMask.GetPixel(96, 48).a, Is.EqualTo(1));
                Assert.IsFalse(a.ArtworkVisual.IsVisible(96, 48));
                Assert.Zero(a.ArtworkVisual.EdgeShade(96, 48));
                int rim = 49;
                while (a.Mask.WasRemoved(96, rim)) rim++;
                Assert.Positive(a.ArtworkVisual.EdgeShade(96, rim));
                Assert.Less(a.ArtworkVisual.EdgeShade(96, rim + 2), a.ArtworkVisual.EdgeShade(96, rim));
                Assert.Zero(a.ArtworkVisual.EdgeShade(96, 70));
                Assert.Positive(a.ApplyDestruction(96, rim, 6));
                Assert.Zero(a.ArtworkVisual.EdgeShade(96, rim), "Overlapping cut removes the old scar");
                Assert.IsFalse(a.ArtworkVisual.IsVisible(96, rim));
                Assert.IsTrue(b.ArtworkVisual.IsVisible(96, 48));
                Assert.IsTrue(b.Mask.IsSolid(96, 48));
            }
            finally
            {
                Object.DestroyImmediate(a.gameObject);
                Object.DestroyImmediate(b.gameObject);
            }
        }

        [Test]
        public void ProceduralAppearanceStillWorksWithoutArtwork()
        {
            var terrain = CreateField(null, new Vector2(-4f, 15f), true);
            try
            {
                Assert.IsFalse(terrain.UsesArtwork);
                var surface = terrain.GetComponent<SpriteRenderer>();
                Assert.IsTrue(surface.enabled);
                Assert.AreEqual("PirateGame/Terrain Surface", surface.sharedMaterial.shader.name);
                Assert.IsNotNull(terrain.transform.Find("Foreground grass"));
                Assert.That(terrain.ApplyDestruction(350, 200, 13), Is.Positive);
                Assert.That(surface.sprite.texture.GetPixel(350, 200).a, Is.Zero);
                Assert.That(surface.sprite.texture.GetPixel(350, 185).g, Is.Positive);
            }
            finally { Object.DestroyImmediate(terrain.gameObject); }
        }
    }
}
#endif
