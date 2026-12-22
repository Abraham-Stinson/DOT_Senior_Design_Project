using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PirateGame.Gameplay.Terrain
{
    /// <summary>Per-terrain destruction visibility shared by immutable artwork layers.</summary>
    internal sealed class ArtworkTerrainVisual : IDisposable
    {
        internal static readonly int VisibilityMask = Shader.PropertyToID("_VisibilityMask");
        private static readonly int CutRock = Shader.PropertyToID("_CutRock");

        private readonly TerrainMask physical;
        private readonly Texture2D visibility;
        private readonly Color32[] pixels;
        private readonly (int x, int y, byte shade)[] edgeOffsets;
        private readonly Transform root;
        private readonly Sprite[] sprites = new Sprite[3];
        private bool dirty;

        internal Texture2D Visibility => visibility;
        internal bool IsVisible(int x, int y) => physical.IsInside(x, y) &&
            pixels[y * physical.PixelWidth + x].r != 0;
        internal byte EdgeShade(int x, int y) => physical.IsInside(x, y)
            ? pixels[y * physical.PixelWidth + x].g : (byte)0;

        internal ArtworkTerrainVisual(TerrainArtworkDefinition definition, TerrainMask mask, SpriteRenderer legacy)
        {
            physical = mask;
            edgeOffsets = EdgeOffsets(Mathf.Max(2, Mathf.RoundToInt(.22f * mask.Resolution)));
            pixels = new Color32[mask.PixelWidth * mask.PixelHeight];
            Array.Fill(pixels, new Color32(255, 0, 0, 255));
            for (int y = 0; y < mask.PixelHeight; y++)
            for (int x = 0; x < mask.PixelWidth; x++)
                if (mask.WasRemoved(x, y)) RecordRemoval(y * mask.PixelWidth + x);

            visibility = new Texture2D(mask.PixelWidth, mask.PixelHeight, TextureFormat.RGBA32, false, true)
            {
                name = "Runtime terrain visibility",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            dirty = true;
            Upload();

            root = new GameObject("Terrain artwork").transform;
            root.SetParent(legacy.transform, false);
            var block = new MaterialPropertyBlock();
            block.SetTexture(VisibilityMask, visibility);
            Vector2 size = new Vector2(mask.PixelWidth, mask.PixelHeight) / mask.Resolution;
            AddLayer(0, "Terrain Body", definition.Body, 0, size, legacy, definition.ArtworkMaterial, block);
            AddLayer(1, "Back Vegetation", definition.BackVegetation, definition.BackSortingOffset,
                size, legacy, definition.ArtworkMaterial, block);
            AddLayer(2, "Front Vegetation", definition.FrontVegetation, definition.FrontSortingOffset,
                size, legacy, definition.ArtworkMaterial, block);
            legacy.enabled = false;
            physical.CellRemoved += RecordRemoval;
        }

        private void AddLayer(int index, string name, Texture2D source, int depth, Vector2 size,
            SpriteRenderer legacy, Material material, MaterialPropertyBlock block)
        {
            if (!source) return;
            var layer = new GameObject(name).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(root, false);
            layer.transform.localScale = new Vector3(size.x / source.width, size.y / source.height, 1f);
            // Full rect and bottom-left pivot preserve the authored canvas and UVs, including transparent margins.
            sprites[index] = Sprite.Create(source, new Rect(0, 0, source.width, source.height),
                Vector2.zero, 1f, 0, SpriteMeshType.FullRect);
            layer.sprite = sprites[index];
            layer.sharedMaterial = material;
            layer.sortingLayerID = legacy.sortingLayerID;
            layer.sortingOrder = legacy.sortingOrder + depth;
            block.SetFloat(CutRock, index == 0 ? 1f : 0f);
            layer.SetPropertyBlock(block);
        }

        private void ClearCell(int index)
        {
            if (pixels[index].r == 0 && pixels[index].g == 0) return;
            pixels[index] = new Color32(0, 0, 0, 255);
            dirty = true;
        }

        private void RecordRemoval(int index)
        {
            ClearCell(index);
            int x = index % physical.PixelWidth, y = index / physical.PixelWidth;
            foreach (var offset in edgeOffsets)
            {
                int col = x + offset.x, row = y + offset.y;
                if (!physical.IsSolid(col, row)) continue;
                int neighbor = row * physical.PixelWidth + col;
                if (offset.shade <= pixels[neighbor].g) continue;
                pixels[neighbor].g = offset.shade;
                dirty = true;
            }
        }

        private static (int x, int y, byte shade)[] EdgeOffsets(int width)
        {
            var offsets = new List<(int, int, byte)>();
            for (int y = -width; y <= width; y++)
            for (int x = -width; x <= width; x++)
            {
                float distance = Mathf.Sqrt(x * x + y * y);
                if (distance == 0 || distance > width) continue;
                float t = 1f - (distance - 1f) / width;
                offsets.Add((x, y, (byte)Mathf.RoundToInt(255f * t * (.43f + .57f * t))));
            }
            return offsets.ToArray();
        }

        internal void ApplyCut(TerrainImpact impact)
        {
            // Overhanging artwork is clipped by the same brush. Only actual rock removals create shade.
            physical.GetCutBounds(impact.X, impact.Y, impact.Extent, out int minX, out int maxX, out int minY, out int maxY);
            for (int row = minY; row <= maxY; row++)
            for (int col = minX; col <= maxX; col++)
                if (impact.Includes(col, row))
                    ClearCell(row * physical.PixelWidth + col);
            Upload();
        }

        private void Upload()
        {
            if (!dirty) return;
            visibility.SetPixelData(pixels, 0);
            visibility.Apply(false, false);
            dirty = false;
        }

        public void Dispose()
        {
            physical.CellRemoved -= RecordRemoval;
            if (root) Object.Destroy(root.gameObject);
            foreach (var sprite in sprites)
                if (sprite) Object.Destroy(sprite);
            if (visibility) Object.Destroy(visibility);
        }
    }
}
