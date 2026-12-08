using UnityEngine;

namespace PirateGame.Gameplay.Terrain
{
    /// <summary>Shared bottom-left world origin for physical cells and full-canvas artwork.</summary>
    public readonly struct TerrainGrid
    {
        public Vector2 Origin { get; }
        public Vector2Int Dimensions { get; }
        public int PixelsPerUnit { get; }
        public Vector2 Size => (Vector2)Dimensions / PixelsPerUnit;
        public Rect Bounds => new Rect(Origin, Size);

        public TerrainGrid(Vector2 origin, int width, int height, int pixelsPerUnit)
        {
            Origin = origin;
            Dimensions = new Vector2Int(width, height);
            PixelsPerUnit = pixelsPerUnit;
        }

        public Vector2Int WorldToCell(Vector2 point) => Vector2Int.FloorToInt((point - Origin) * PixelsPerUnit);
        public Vector2 CellToWorld(Vector2 cell) => Origin + cell / PixelsPerUnit;
        public Vector2 WorldToArtworkUV(Vector2 point) => (point - Origin) / Size;
        public Vector2 ArtworkUVToWorld(Vector2 uv) => Origin + Vector2.Scale(uv, Size);
    }
}
