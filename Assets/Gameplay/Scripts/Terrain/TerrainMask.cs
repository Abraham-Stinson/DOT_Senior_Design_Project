
using System;

namespace PirateGame.Gameplay.Terrain
{
    public sealed class TerrainMask
    {
        public const int Width = 800;
        public const int Height = 352;
        public const int PixelsPerUnit = 64;

        private readonly byte[] cells;
        private readonly int[] originalSurface;

        private TerrainMask()
        {
            cells = new byte[Width * Height];
            originalSurface = new int[Width];
        }

        public static TerrainMask CreateLevel01()
        {
            TerrainMask mask = new TerrainMask();

            for (int x = 0; x < Width; x++)
            {
                int distance = Math.Min(x, Width - 1 - x);

                int top = CalculateSurface(distance);
                int bottom = CalculateBottom(distance);

                mask.originalSurface[x] = top;

                for (int y = bottom; y < top; y++)
                {
                    mask.cells[y * Width + x] = 1;
                }
            }

            return mask;
        }

        private static int CalculateSurface(int x)
        {
            if (x < 50)
                return Interpolate(x, 0, 50, 65, 143);

            if (x < 180)
                return 143;

            if (x < 260)
                return Interpolate(x, 180, 260, 143, 211);

            if (x < 332)
                return Interpolate(x, 260, 332, 211, 237);

            return 237;
        }

        private static int CalculateBottom(int x)
        {
            if (x < 86)
                return Interpolate(x, 0, 86, 27, 0);

            return 0;
        }

        private static int Interpolate(
            int x,
            int startX,
            int endX,
            int startY,
            int endY)
        {
            return startY +
                (endY - startY) *
                (x - startX) /
                (endX - startX);
        }

        public bool IsInside(int x, int y)
        {
            return x >= 0 && x < Width &&
                   y >= 0 && y < Height;
        }

        public bool IsSolid(int x, int y)
        {
            if (!IsInside(x, y))
                return false;

            return cells[y * Width + x] == 1;
        }

        public int GetOriginalSurfaceHeight(int x)
        {
            if (x < 0 || x >= Width)
                return 0;

            return originalSurface[x];
        }

        internal void RemoveCell(int index)
        {
            if (index < 0 || index >= cells.Length)
                return;

            cells[index] = 0;
        }

        public uint Checksum()
        {
            uint hash = 2166136261u;
            foreach (byte cell in cells)
                hash = unchecked((hash ^ cell) * 16777619u);
            return hash;
        }

        internal int EraseCircle(
            int centerX,
            int centerY,
            int radius,
            Action beforeFirstRemoval = null)
        {
            if (radius <= 0)
                return 0;

            int minX = (int)Math.Max(
                0L, (long)centerX - radius);

            int maxX = (int)Math.Min(
                Width - 1L, (long)centerX + radius);

            int minY = (int)Math.Max(
                0L, (long)centerY - radius);

            int maxY = (int)Math.Min(
                Height - 1L, (long)centerY + radius);

            long radiusSquared = (long)radius * radius;

            int removedPixels = 0;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    long dx = (long)x - centerX;
                    long dy = (long)y - centerY;

                    if (dx * dx + dy * dy > radiusSquared)
                        continue;

                    int index = y * Width + x;

                    if (cells[index] == 0)
                        continue;

                    if (removedPixels == 0)
                        beforeFirstRemoval?.Invoke();

                    cells[index] = 0;
                    removedPixels++;
                }
            }

            return removedPixels;
        }
    }
}
