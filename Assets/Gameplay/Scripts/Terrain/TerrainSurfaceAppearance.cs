using System;
using UnityEngine;

namespace PirateGame.Gameplay.Terrain
{
    [DisallowMultipleComponent, RequireComponent(typeof(SpriteRenderer))]
    public sealed class TerrainSurfaceAppearance : MonoBehaviour
    {
        [SerializeField] Shader surfaceShader, contactShader;
        [Header("Grass and Layers")]
        [SerializeField, Range(.04f, .42f)] float grassThickness = .26f;
        [SerializeField, Range(0f, .16f)] float grassBladeHeight = .085f;
        [SerializeField, Range(0f, .18f)] float grassOverhang = .12f;
        [SerializeField, Range(0f, 1f)] float foregroundGrassCoverage = .82f;
        [SerializeField, Range(.04f, .38f)] float damagedWidth = .28f;
        [SerializeField, Range(0f, 1f)] float damagedIntensity = .8f;
        [SerializeField] Color grass = new(.47f, .68f, .20f);
        [SerializeField] Color loam = new(.73f, .50f, .30f);
        [SerializeField] Color stone = new(.88f, .68f, .43f);
        [SerializeField] Color cut = new(.34f, .19f, .105f);

        [Header("Natural Ground Contact")]
        [SerializeField] Color footingWood = new(.57f, .35f, .19f);
        [SerializeField, Range(0f, 1f)] float groundContactShadowOpacity = .22f;
        [SerializeField, Range(.4f, 2.5f)] float soilRockTextureScale = 1f;

        [Header("Optional Art Tiles")]
        [SerializeField] Texture2D soilTile, grassTile, cutTile;
        [SerializeField, Min(.1f)] float tileWorldSize = 2.56f;
        [SerializeField, Range(0f, 1f)] float tileWeight = .85f;

        const int TileSize = 64;
        const int Width = TerrainMask.Width;
        const int Height = TerrainMask.Height;
        const int Ppu = TerrainMask.PixelsPerUnit;
        const int Padding = 25;
        const int Range = Padding * 3;
        const int Stride = TileSize + 2 * Padding;
        const int Columns = (Width + TileSize - 1) / TileSize;
        const int Rows = (Height + TileSize - 1) / TileSize;

        readonly bool[] dirty = new bool[Columns * Rows];
        readonly byte[] distance = new byte[Stride * Stride];
        readonly Color32[] tile = new Color32[TileSize * TileSize];
        readonly Color32[] rightTile = new Color32[(Width % TileSize) * TileSize];
        readonly Color32[] topTile = new Color32[TileSize * (Height % TileSize)];
        readonly Color32[] cornerTile = new Color32[(Width % TileSize) * (Height % TileSize)];
        const int AboveSurfaceCells = 12;
        const int BelowSurfaceCells = 40;
        short[] grassRoot;
        byte[] authoredDepth;
        TerrainMask mask;
        Texture2D data;
        Sprite sprite;
        Material material, foregroundMaterial;
        SpriteRenderer foreground;
        internal Material ContactMaterial { get; private set; }
        bool applySettings;

        internal void Initialize(TerrainMask terrain, SpriteRenderer renderer)
        {
            mask = terrain;
            CacheAuthoredGrassRoots();

            data = new Texture2D(Width, Height, TextureFormat.RGBA32, false, true)
            {
                name = "Terrain surface data",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            sprite = Sprite.Create(data, new Rect(0, 0, Width, Height), Vector2.zero, Ppu, 0, SpriteMeshType.FullRect);
            renderer.sprite = sprite;
            material = new Material(surfaceShader);
            renderer.sharedMaterial = material;
            foregroundMaterial = new Material(surfaceShader);
            foregroundMaterial.SetFloat("_Foreground", 1f);
            // World contact foliage sits above unit bases. Its shader limits coverage to the turf.
            var front = new GameObject("Foreground grass");
            front.transform.SetParent(transform, false);
            foreground = front.AddComponent<SpriteRenderer>();
            foreground.sprite = sprite;
            foreground.sharedMaterial = foregroundMaterial;
            foreground.sortingLayerID = renderer.sortingLayerID;
            foreground.sortingOrder = 24;

            ContactMaterial = new Material(contactShader);

            mask.CellRemoved += MarkDirty;
            Array.Fill(dirty, true);
            ApplySettings();
            Refresh();
        }

        void CacheAuthoredGrassRoots()
        {
            authoredDepth = new byte[Width * Height];
            grassRoot = new short[authoredDepth.Length];
            Array.Fill(grassRoot, (short)-1);
            Array.Fill(authoredDepth, (byte)255);
            for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
            {
                if (!mask.IsSolid(x, y) || mask.IsSolid(x, y + 1)) continue;
                for (int d = 0; d <= BelowSurfaceCells && mask.IsSolid(x, y - d); d++)
                    StoreRoot(x, y - d, y);
                for (int d = 1; d <= AboveSurfaceCells && y + d < Height && !mask.IsSolid(x, y + d); d++)
                    StoreRoot(x, y + d, y);
            }
        }

        void StoreRoot(int x, int y, int root)
        {
            int index = y * Width + x;
            grassRoot[index] = (short)root;
            authoredDepth[index] = (byte)((root - y + AboveSurfaceCells) * 255 / (AboveSurfaceCells + BelowSurfaceCells));
        }

        void MarkDirty(int index)
        {
            int x = index % Width;
            int y = index / Width;
            int firstX = Mathf.Max(0, x - Padding) / TileSize;
            int lastX = Mathf.Min(Width - 1, x + Padding) / TileSize;
            int firstY = Mathf.Max(0, y - Padding) / TileSize;
            int lastY = Mathf.Min(Height - 1, y + Padding) / TileSize;
            for (int row = firstY; row <= lastY; row++)
            for (int col = firstX; col <= lastX; col++)
                dirty[row * Columns + col] = true;
        }

        internal void Refresh()
        {
            for (int row = 0; row < Rows; row++)
            for (int col = 0; col < Columns; col++)
            {
                int index = row * Columns + col;
                if (!dirty[index]) continue;
                WriteTile(col * TileSize, row * TileSize);
                dirty[index] = false;
            }
            data.Apply(false);
        }

        void WriteTile(int startX, int startY)
        {
            int width = Mathf.Min(TileSize, Width - startX);
            int height = Mathf.Min(TileSize, Height - startY);
            int scanWidth = width + 2 * Padding;
            int scanHeight = height + 2 * Padding;

            // Chamfer distance to removed cells. The halo includes neighboring tiles and debris.
            for (int y = 0; y < scanHeight; y++)
            for (int x = 0; x < scanWidth; x++)
            {
                int i = y * Stride + x;
                int best = mask.WasRemoved(startX + x - Padding, startY + y - Padding) ? 0 : Range;
                if (x > 0) best = Mathf.Min(best, distance[i - 1] + 3);
                if (y > 0)
                {
                    best = Mathf.Min(best, distance[i - Stride] + 3);
                    if (x > 0) best = Mathf.Min(best, distance[i - Stride - 1] + 4);
                    if (x + 1 < scanWidth) best = Mathf.Min(best, distance[i - Stride + 1] + 4);
                }
                distance[i] = (byte)best;
            }

            for (int y = scanHeight - 1; y >= 0; y--)
            for (int x = scanWidth - 1; x >= 0; x--)
            {
                int i = y * Stride + x;
                int best = distance[i];
                if (x + 1 < scanWidth) best = Mathf.Min(best, distance[i + 1] + 3);
                if (y + 1 < scanHeight)
                {
                    best = Mathf.Min(best, distance[i + Stride] + 3);
                    if (x > 0) best = Mathf.Min(best, distance[i + Stride - 1] + 4);
                    if (x + 1 < scanWidth) best = Mathf.Min(best, distance[i + Stride + 1] + 4);
                }
                distance[i] = (byte)best;
            }

            Color32[] pixels = width == TileSize ? (height == TileSize ? tile : topTile) :
                (height == TileSize ? rightTile : cornerTile);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int worldX = startX + x;
                int worldY = startY + y;
                bool solid = mask.IsSolid(worldX, worldY);
                int index = worldY * Width + worldX;
                byte depth = authoredDepth[index];
                bool rooted = mask.IsSolid(worldX, grassRoot[index]);
                byte damage = (byte)((Range - distance[(y + Padding) * Stride + x + Padding]) * 255 / Range);
                pixels[y * width + x] = new Color32(depth, damage, rooted ? (byte)255 : (byte)0, solid ? (byte)255 : (byte)0);
            }

            data.SetPixels32(startX, startY, width, height, pixels);
        }

        void OnValidate() => applySettings = true;

        void LateUpdate()
        {
            if (applySettings && material) ApplySettings();
        }

        void ApplySettings()
        {
            applySettings = false;
            ApplySurfaceSettings(material);
            ApplySurfaceSettings(foregroundMaterial);
            ContactMaterial.SetColor("_Wood", footingWood);
            ContactMaterial.SetFloat("_ShadowOpacity", groundContactShadowOpacity);
        }

        void ApplySurfaceSettings(Material target)
        {
            target.SetColor("_Grass", grass);
            target.SetColor("_Loam", loam);
            target.SetColor("_Stone", stone);
            target.SetColor("_Cut", cut);
            target.SetVector("_Surface", new Vector4(grassThickness, damagedWidth, damagedIntensity, tileWorldSize));
            target.SetVector("_GrassShape", new Vector4(grassBladeHeight, grassOverhang, foregroundGrassCoverage, soilRockTextureScale));
            target.SetVector("_TileWeights", new Vector4(soilTile ? tileWeight : 0, grassTile ? tileWeight : 0, cutTile ? tileWeight : 0, 0));
            target.SetTexture("_SoilTile", soilTile);
            target.SetTexture("_GrassTile", grassTile);
            target.SetTexture("_CutTile", cutTile);
        }

        void OnDestroy()
        {
            if (mask != null) mask.CellRemoved -= MarkDirty;
            Destroy(sprite);
            Destroy(data);
            Destroy(material);
            Destroy(foregroundMaterial);
            Destroy(ContactMaterial);
        }
    }
}
