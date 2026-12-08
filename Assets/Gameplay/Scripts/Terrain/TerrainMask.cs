
using System;

namespace PirateGame.Gameplay.Terrain
{
    public sealed class TerrainMask
    {
        public const int Width = 800;
        public const int Height = 352;
        public const int PixelsPerUnit = 64;

        public int PixelWidth { get; }
        public int PixelHeight { get; }
        public int Resolution { get; }
        public float CellSize => 1f / Resolution;
        private readonly byte[] cells;
        private readonly int[] originalSurface;

        private TerrainMask(int width = Width, int height = Height, int resolution = PixelsPerUnit)
        {
            PixelWidth = width;
            PixelHeight = height;
            Resolution = resolution;
            cells = new byte[checked(width * height)];
            originalSurface = new int[width];
        }

        public static TerrainMask CreateLevel01(bool roundCorners = false)
        {
            TerrainMask mask = new TerrainMask();

            for (int x = 0; x < Width; x++)
            {
                int distance = Math.Min(x, Width - 1 - x);

                int top = roundCorners ? RoundedProfile(distance, CalculateSurface) : CalculateSurface(distance);
                int bottom = roundCorners ? RoundedProfile(distance, CalculateBottom) : CalculateBottom(distance);

                mask.originalSurface[x] = top;

                for (int y = bottom; y < top; y++)
                {
                    mask.cells[y * Width + x] = 1;
                }
            }

            return mask;
        }

        internal static TerrainMask CreateAuthored(Func<int, int, bool> solid,
            int width = Width, int height = Height, int resolution = PixelsPerUnit)
        {
            var mask = new TerrainMask(width, height, resolution);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                if (!solid(x, y)) continue;
                mask.cells[y * width + x] = 1;
                mask.originalSurface[x] = y + 1;
            }
            return mask;
        }

        // Screen-facing contours and the collider share this rounded baseline.
        private static int RoundedProfile(int x, Func<int, int> profile) =>
            (profile(Math.Max(0, x - 24)) + 4 * profile(Math.Max(0, x - 12)) +
                6 * profile(x) + 4 * profile(x + 12) + profile(x + 24) + 8) / 16;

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
            return x >= 0 && x < PixelWidth &&
                   y >= 0 && y < PixelHeight;
        }

        public bool IsSolid(int x, int y)
        {
            if (!IsInside(x, y))
                return false;

            return cells[y * PixelWidth + x] == 1;
        }

        internal bool WasRemoved(int x, int y) => IsInside(x, y) && cells[y * PixelWidth + x] == 2;

        public int GetOriginalSurfaceHeight(int x)
        {
            if (x < 0 || x >= PixelWidth)
                return 0;

            return originalSurface[x];
        }

        internal void RemoveCell(int index)
        {
            if (index < 0 || index >= cells.Length || cells[index] != 1)
                return;

            cells[index] = 2;
            CellRemoved?.Invoke(index);
        }

        internal event Action<int> CellRemoved;

        public uint Checksum()
        {
            uint hash = 2166136261u;
            foreach (byte cell in cells)
                hash = unchecked((hash ^ (cell == 1 ? 1u : 0u)) * 16777619u);
            // Preserve the existing journal identity for default grids.
            if (PixelWidth != Width || PixelHeight != Height || Resolution != PixelsPerUnit)
            {
                hash = unchecked((hash ^ (uint)PixelWidth) * 16777619u);
                hash = unchecked((hash ^ (uint)PixelHeight) * 16777619u);
                hash = unchecked((hash ^ (uint)Resolution) * 16777619u);
            }
            return hash;
        }

        internal void GetCutBounds(int x, int y, int radius, out int minX, out int maxX, out int minY, out int maxY)
        {
            minX = (int)Math.Max(0L, (long)x - radius);
            maxX = (int)Math.Min(PixelWidth - 1L, (long)x + radius);
            minY = (int)Math.Max(0L, (long)y - radius);
            maxY = (int)Math.Min(PixelHeight - 1L, (long)y + radius);
        }

        internal static bool InCut(int x, int y, int centerX, int centerY, long radiusSquared)
        {
            long dx = (long)x - centerX;
            long dy = (long)y - centerY;
            return dx * dx + dy * dy <= radiusSquared;
        }

        internal int EraseCircle(
            int centerX,
            int centerY,
            int radius,
            Action beforeFirstRemoval = null)
        {
            if (radius <= 0)
                return 0;

            GetCutBounds(centerX, centerY, radius, out int minX, out int maxX, out int minY, out int maxY);

            long radiusSquared = (long)radius * radius;

            int removedPixels = 0;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (!InCut(x, y, centerX, centerY, radiusSquared))
                        continue;

                    int index = y * PixelWidth + x;

                    if (cells[index] != 1)
                        continue;

                    if (removedPixels == 0)
                        beforeFirstRemoval?.Invoke();

                    RemoveCell(index);
                    removedPixels++;
                }
            }

            return removedPixels;
        }
    }
}
