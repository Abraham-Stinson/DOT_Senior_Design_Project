using System;
using UnityEngine;

namespace Game.Core
{
    public enum TerrainMapPreset
    {
        CannonBrawlArena = 0,
        Level01 = 1
    }

    /// <summary>
    /// Parameterized 2D pixel occupancy mask supporting destructible solid terrain (1)
    /// and indestructible protected bedrock (2) with FNV-1a checksum verification.
    /// </summary>
    public sealed class TerrainMask
    {
        public const byte EmptyCell = 0;
        public const byte SolidCell = 1;
        public const byte ProtectedCell = 2;

        public const int Level01Width = 800;
        public const int Level01Height = 352;
        public const int Level01PixelsPerUnit = 64;

        public const int ArenaWidth = 1152;
        public const int ArenaHeight = 224;
        public const int ArenaPixelsPerUnit = 32;
        public static readonly Vector2 DefaultArenaOrigin = new(-18f, -6f);

        private readonly byte[] _cells;
        private readonly int[] _originalSurface;

        public int Width { get; }
        public int Height { get; }
        public int PixelsPerUnit { get; }
        public float WorldWidth => (float)Width / PixelsPerUnit;
        public float WorldHeight => (float)Height / PixelsPerUnit;

        private TerrainMask(int width, int height, int pixelsPerUnit)
        {
            Width = Math.Max(1, width);
            Height = Math.Max(1, height);
            PixelsPerUnit = Math.Max(1, pixelsPerUnit);
            _cells = new byte[Width * Height];
            _originalSurface = new int[Width];
        }

        public static TerrainMask CreatePreset(TerrainMapPreset preset)
        {
            return preset switch
            {
                TerrainMapPreset.Level01 => CreateLevel01(),
                _ => CreateCannonBrawlArena()
            };
        }

        public static TerrainMask CreateLevel01()
        {
            var mask = new TerrainMask(Level01Width, Level01Height, Level01PixelsPerUnit);

            for (int x = 0; x < mask.Width; x++)
            {
                int distance = Math.Min(x, mask.Width - 1 - x);
                int top = CalculateLevel01Surface(distance);
                int bottom = CalculateLevel01Bottom(distance);

                mask._originalSurface[x] = top;
                for (int y = bottom; y < top; y++)
                {
                    mask._cells[y * mask.Width + x] = SolidCell;
                }
            }

            return mask;
        }

        public static TerrainMask CreateCannonBrawlArena()
        {
            var mask = new TerrainMask(ArenaWidth, ArenaHeight, ArenaPixelsPerUnit);

            // Base (world Y: -6.0 .. -2.0 -> rows 0..127)
            FillSolidWorldRect(mask, DefaultArenaOrigin, -18f, 18f, -6f, -2f);
            // Team A platform (world X: -16 .. -6, Y: -2.0 .. -0.5 -> rows 0..175)
            FillSolidWorldRect(mask, DefaultArenaOrigin, -16f, -6f, -6f, -0.5f);
            // Team B platform (world X: +6 .. +16, Y: -2.0 .. -0.5 -> rows 0..175)
            FillSolidWorldRect(mask, DefaultArenaOrigin, 6f, 16f, -6f, -0.5f);
            // Center hill (world X: -3 .. +3, Y: -2.25 .. -1.25 -> rows 0..151)
            FillSolidWorldRect(mask, DefaultArenaOrigin, -3f, 3f, -6f, -1.25f);

            for (int x = 0; x < mask.Width; x++)
            {
                mask._originalSurface[x] = mask.TryGetHighestSolidY(x, out int topSolidY) ? topSolidY + 1 : 0;
            }

            // Protected indestructible bedrock underneath HQs and Gold Deposits.
            mask.MarkProtectedWorldRect(DefaultArenaOrigin, -14.0f, -11.0f, -6.0f, 1.0f);
            mask.MarkProtectedWorldRect(DefaultArenaOrigin, 11.0f, 14.0f, -6.0f, 1.0f);

            float[] depositCentersX = { -9.5f, -2.0f, 2.0f, 9.5f };
            for (int i = 0; i < depositCentersX.Length; i++)
            {
                float cx = depositCentersX[i];
                mask.MarkProtectedWorldRect(DefaultArenaOrigin, cx - 1.2f, cx + 1.2f, -6.0f, 1.0f);
            }

            return mask;
        }

        private static void FillSolidWorldRect(TerrainMask mask, Vector2 origin, float worldMinX, float worldMaxX, float worldMinY, float worldMaxY)
        {
            int minX = Math.Max(0, Mathf.RoundToInt((worldMinX - origin.x) * mask.PixelsPerUnit));
            int maxX = Math.Min(mask.Width, Mathf.RoundToInt((worldMaxX - origin.x) * mask.PixelsPerUnit));
            int minY = Math.Max(0, Mathf.RoundToInt((worldMinY - origin.y) * mask.PixelsPerUnit));
            int maxY = Math.Min(mask.Height, Mathf.RoundToInt((worldMaxY - origin.y) * mask.PixelsPerUnit));

            for (int y = minY; y < maxY; y++)
            {
                int rowOffset = y * mask.Width;
                for (int x = minX; x < maxX; x++)
                {
                    mask._cells[rowOffset + x] = SolidCell;
                }
            }
        }

        private static int CalculateLevel01Surface(int x)
        {
            if (x < 50) return Interpolate(x, 0, 50, 65, 143);
            if (x < 180) return 143;
            if (x < 260) return Interpolate(x, 180, 260, 143, 211);
            if (x < 332) return Interpolate(x, 260, 332, 211, 237);
            return 237;
        }

        private static int CalculateLevel01Bottom(int x)
        {
            if (x < 86) return Interpolate(x, 0, 86, 27, 0);
            return 0;
        }

        private static int Interpolate(int x, int startX, int endX, int startY, int endY)
        {
            return startY + (endY - startY) * (x - startX) / (endX - startX);
        }

        public bool IsInside(int x, int y)
        {
            return x >= 0 && x < Width && y >= 0 && y < Height;
        }

        public bool IsSolid(int x, int y)
        {
            return IsInside(x, y) && _cells[y * Width + x] != EmptyCell;
        }

        public bool IsProtected(int x, int y)
        {
            return IsInside(x, y) && _cells[y * Width + x] == ProtectedCell;
        }

        public int GetOriginalSurfaceHeight(int x)
        {
            if (x < 0 || x >= Width)
            {
                return 0;
            }

            return _originalSurface[x];
        }

        public bool TryGetHighestSolidY(int x, out int topSolidY)
        {
            topSolidY = -1;
            if (x < 0 || x >= Width)
            {
                return false;
            }

            for (int y = Height - 1; y >= 0; y--)
            {
                if (_cells[y * Width + x] != EmptyCell)
                {
                    topSolidY = y;
                    return true;
                }
            }

            return false;
        }

        public void RemoveCell(int index)
        {
            if (index < 0 || index >= _cells.Length)
            {
                return;
            }

            if (_cells[index] == ProtectedCell)
            {
                return;
            }

            _cells[index] = EmptyCell;
        }

        public void MarkProtectedRect(int minX, int maxX, int minY, int maxY)
        {
            int clampedMinX = Math.Max(0, minX);
            int clampedMaxX = Math.Min(Width - 1, maxX);
            int clampedMinY = Math.Max(0, minY);
            int clampedMaxY = Math.Min(Height - 1, maxY);

            for (int y = clampedMinY; y <= clampedMaxY; y++)
            {
                int rowOffset = y * Width;
                for (int x = clampedMinX; x <= clampedMaxX; x++)
                {
                    if (_cells[rowOffset + x] == SolidCell)
                    {
                        _cells[rowOffset + x] = ProtectedCell;
                    }
                }
            }
        }

        public void MarkProtectedWorldRect(Vector2 origin, float worldMinX, float worldMaxX, float worldMinY, float worldMaxY)
        {
            int minX = Mathf.FloorToInt((worldMinX - origin.x) * PixelsPerUnit);
            int maxX = Mathf.CeilToInt((worldMaxX - origin.x) * PixelsPerUnit) - 1;
            int minY = Mathf.FloorToInt((worldMinY - origin.y) * PixelsPerUnit);
            int maxY = Mathf.CeilToInt((worldMaxY - origin.y) * PixelsPerUnit) - 1;
            MarkProtectedRect(minX, maxX, minY, maxY);
        }

        public uint Checksum()
        {
            uint hash = 2166136261u;
            for (int i = 0; i < _cells.Length; i++)
            {
                hash = unchecked((hash ^ _cells[i]) * 16777619u);
            }

            return hash;
        }

        public int EraseCircle(int centerX, int centerY, int radius, Action beforeFirstRemoval = null)
        {
            if (radius <= 0)
            {
                return 0;
            }

            int minX = (int)Math.Max(0L, (long)centerX - radius);
            int maxX = (int)Math.Min(Width - 1L, (long)centerX + radius);
            int minY = (int)Math.Max(0L, (long)centerY - radius);
            int maxY = (int)Math.Min(Height - 1L, (long)centerY + radius);
            long radiusSquared = (long)radius * radius;

            int removedPixels = 0;
            for (int y = minY; y <= maxY; y++)
            {
                long dy = (long)y - centerY;
                long dySq = dy * dy;
                int rowOffset = y * Width;

                for (int x = minX; x <= maxX; x++)
                {
                    long dx = (long)x - centerX;
                    if (dx * dx + dySq > radiusSquared)
                    {
                        continue;
                    }

                    int index = rowOffset + x;
                    if (_cells[index] != SolidCell)
                    {
                        continue;
                    }

                    if (removedPixels == 0)
                    {
                        beforeFirstRemoval?.Invoke();
                    }

                    _cells[index] = EmptyCell;
                    removedPixels++;
                }
            }

            return removedPixels;
        }
    }
}
