
namespace PirateGame.Gameplay.Terrain
{
    public static class TerrainSurfaceLayer
    {
        public readonly struct SurfaceColumn
        {
            public int X { get; }
            public int BottomY { get; }
            public int TopY { get; }
            public bool IsValid { get; }

            internal SurfaceColumn(
                int x,
                int bottomY,
                int topY)
            {
                X = x;
                BottomY = bottomY;
                TopY = topY;
                IsValid = true;
            }

            public bool Contains(int x, int y)
            {
                return IsValid &&
                       x == X &&
                       y >= BottomY &&
                       y <= TopY;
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

            if (mask == null ||
                pixelX < 0 ||
                pixelX >= TerrainMask.Width ||
                firstProbeY < 0 ||
                firstProbeY > TerrainMask.Height ||
                probePixels <= 0)
            {
                return false;
            }

            int solidY = -1;

            // Find the first solid pixel below the foot.
            for (int offset = 0;
                 offset < probePixels && offset <= firstProbeY;
                 offset++)
            {
                int y = firstProbeY - offset;

                if (mask.IsSolid(pixelX, y))
                {
                    solidY = y;
                    break;
                }
            }

            if (solidY < 0)
                return false;

            int bottomY = solidY;
            int topY = solidY;

            // Find the bottom of this continuous layer.
            while (bottomY > 0 &&
                   mask.IsSolid(pixelX, bottomY - 1))
            {
                bottomY--;
            }

            // Find the top of this continuous layer.
            while (topY < TerrainMask.Height - 1 &&
                   mask.IsSolid(pixelX, topY + 1))
            {
                topY++;
            }

            surface = new SurfaceColumn(
                pixelX,
                bottomY,
                topY);

            return true;
        }

        public static bool IsSameLayer(
            TerrainMask currentMask,
            SurfaceColumn originalSurface,
            int pixelX,
            int pixelY)
        {
            if (currentMask == null)
                return false;

            if (!currentMask.IsSolid(pixelX, pixelY))
                return false;

            return originalSurface.Contains(
                pixelX,
                pixelY);
        }
    }
}
