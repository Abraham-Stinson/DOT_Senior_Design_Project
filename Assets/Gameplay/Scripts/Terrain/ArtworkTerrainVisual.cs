using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PirateGame.Gameplay.Terrain
{
    /// <summary>Per-terrain destruction visibility shared by immutable artwork layers.</summary>
    internal sealed class ArtworkTerrainVisual : IDisposable
    {
        internal static readonly int VisibilityMask = Shader.PropertyToID("_VisibilityMask");

        private readonly TerrainMask physical;
        private readonly Texture2D visibility;
        private readonly byte[] pixels;
        private readonly int stride;
        private readonly Transform root;
        private readonly Sprite[] sprites = new Sprite[3];
        private bool dirty;

        internal Texture2D Visibility => visibility;
        internal bool IsVisible(int x, int y) => physical.IsInside(x, y) &&
            pixels[(y * physical.PixelWidth + x) * stride] != 0;

        internal ArtworkTerrainVisual(TerrainArtworkDefinition definition, TerrainMask mask, SpriteRenderer legacy)
        {
            physical = mask;
            bool singleChannel = SystemInfo.SupportsTextureFormat(TextureFormat.R8);
            stride = singleChannel ? 1 : 4;
            pixels = new byte[mask.PixelWidth * mask.PixelHeight * stride];
            Array.Fill(pixels, byte.MaxValue);
            for (int y = 0; y < mask.PixelHeight; y++)
            for (int x = 0; x < mask.PixelWidth; x++)
                if (mask.WasRemoved(x, y)) pixels[(y * mask.PixelWidth + x) * stride] = 0;

            visibility = new Texture2D(mask.PixelWidth, mask.PixelHeight,
                singleChannel ? TextureFormat.R8 : TextureFormat.RGBA32, false, true)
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
            physical.CellRemoved += ClearCell;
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
            layer.SetPropertyBlock(block);
        }

        private void ClearCell(int index)
        {
            int offset = index * stride;
            if (pixels[offset] == 0) return;
            pixels[offset] = 0;
            dirty = true;
        }

        internal void ApplyCut(int x, int y, int radius)
        {
            // The committed circle also clips art extending beyond the physical silhouette.
            physical.GetCutBounds(x, y, radius, out int minX, out int maxX, out int minY, out int maxY);
            long radiusSquared = (long)radius * radius;
            for (int row = minY; row <= maxY; row++)
            for (int col = minX; col <= maxX; col++)
                if (TerrainMask.InCut(col, row, x, y, radiusSquared))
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
            physical.CellRemoved -= ClearCell;
            if (root) Object.Destroy(root.gameObject);
            foreach (var sprite in sprites)
                if (sprite) Object.Destroy(sprite);
            if (visibility) Object.Destroy(visibility);
        }
    }
}
