using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Finds the highest solid surface row inside a horizontal footprint sweep on a <see cref="TerrainMask"/>.
    /// </summary>
    public static class TerrainLandingUtility
    {
        public readonly struct FloorHit
        {
            public int TerrainId { get; }
            public int Row { get; }
            public int FirstX { get; }
            public int LastX { get; }
            public float WorldY { get; }

            public FloorHit(int terrainId, int row, int firstX, int lastX, float worldY)
            {
                TerrainId = terrainId;
                Row = row;
                FirstX = firstX;
                LastX = lastX;
                WorldY = worldY;
            }
        }

        public static bool TryFindFloor(
            int terrainId,
            TerrainMask mask,
            Vector2 origin,
            float left,
            float right,
            float fromY,
            float toY,
            out FloorHit hit)
        {
            hit = default;

            if (mask == null || toY > fromY || right <= left)
            {
                return false;
            }

            float ppu = mask.PixelsPerUnit;
            const float epsilon = 0.001f;

            int firstX = Mathf.Max(0, Mathf.FloorToInt((left - origin.x) * ppu + epsilon));
            int lastX = Mathf.Min(mask.Width - 1, Mathf.CeilToInt((right - origin.x) * ppu - epsilon) - 1);
            int firstY = Mathf.Min(mask.Height - 1, Mathf.FloorToInt((fromY - origin.y) * ppu - epsilon));
            int lastY = Mathf.Max(0, Mathf.CeilToInt((toY - origin.y) * ppu - 1f - epsilon));

            if (firstX > lastX || firstY < lastY)
            {
                return false;
            }

            for (int y = firstY; y >= lastY; y--)
            {
                for (int x = firstX; x <= lastX; x++)
                {
                    if (!mask.IsSolid(x, y))
                    {
                        continue;
                    }

                    float surfaceY = origin.y + (y + 1) / ppu;
                    hit = new FloorHit(terrainId, y, firstX, lastX, surfaceY);
                    return true;
                }
            }

            return false;
        }
    }
}
