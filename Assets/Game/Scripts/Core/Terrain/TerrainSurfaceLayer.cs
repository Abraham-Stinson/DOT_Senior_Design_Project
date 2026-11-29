namespace Game.Core
{
    /// <summary>
    /// Tracks continuous vertical solid columns under a structure so buildings cannot fall into
    /// separate deeper cave strata after destruction creates cavities.
    /// </summary>
    public static class TerrainSurfaceLayer
    {
        public readonly struct SurfaceColumn
        {
            public int X { get; }
            public int BottomY { get; }
            public int TopY { get; }
            public bool IsValid { get; }

            public SurfaceColumn(int x, int bottomY, int topY)
            {
                X = x;
                BottomY = bottomY;
                TopY = topY;
                IsValid = true;
            }

            public bool Contains(int x, int y)
            {
                return IsValid && x == X && y >= BottomY && y <= TopY;
            }
        }

        public static bool TryCapture(
            TerrainMask mask,
            int pixelX,
            int firstProbeY,
            int probePixels,
            out SurfaceColumn surface)
        {
            surface = default;

            if (mask == null
                || pixelX < 0
                || pixelX >= mask.Width
                || firstProbeY < 0
                || firstProbeY > mask.Height
                || probePixels <= 0)
            {
                return false;
            }

            int solidY = -1;
            for (int offset = 0; offset < probePixels && offset <= firstProbeY; offset++)
            {
                int y = firstProbeY - offset;
                if (mask.IsSolid(pixelX, y))
                {
                    solidY = y;
                    break;
                }
            }

            if (solidY < 0)
            {
                return false;
            }

            int bottomY = solidY;
            int topY = solidY;

            while (bottomY > 0 && mask.IsSolid(pixelX, bottomY - 1))
            {
                bottomY--;
            }

            while (topY < mask.Height - 1 && mask.IsSolid(pixelX, topY + 1))
            {
                topY++;
            }

            surface = new SurfaceColumn(pixelX, bottomY, topY);
            return true;
        }

        public static bool IsSameLayer(
            TerrainMask currentMask,
            SurfaceColumn originalSurface,
            int pixelX,
            int pixelY)
        {
            if (currentMask == null || !currentMask.IsSolid(pixelX, pixelY))
            {
                return false;
            }

            return originalSurface.Contains(pixelX, pixelY);
        }
    }
}
