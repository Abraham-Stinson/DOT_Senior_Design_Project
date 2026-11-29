
using UnityEngine;

namespace PirateGame.Gameplay.Terrain
{
    public static class TerrainLandingUtility
    {
        public readonly struct FloorHit
        {
            public DestructibleTerrain Terrain { get; }
            public int Row { get; }
            public int FirstX { get; }
            public int LastX { get; }
            public float WorldY { get; }

            public FloorHit(
                DestructibleTerrain terrain,
                int row,
                int firstX,
                int lastX,
                float worldY)
            {
                Terrain = terrain;
                Row = row;
                FirstX = firstX;
                LastX = lastX;
                WorldY = worldY;
            }
        }

        public static bool TryFindFloor(
            DestructibleTerrain terrain,
            float left,
            float right,
            float fromY,
            float toY,
            out FloorHit hit)
        {
            hit = default;

            if (terrain == null ||
                terrain.Mask == null ||
                toY > fromY ||
                right <= left)
            {
                return false;
            }

            Vector3 origin = terrain.transform.position;

            float ppu = TerrainMask.PixelsPerUnit;

            const float epsilon = 0.001f;

            int firstX = Mathf.Max(
                0,
                Mathf.FloorToInt(
                    (left - origin.x) * ppu + epsilon));

            int lastX = Mathf.Min(
                TerrainMask.Width - 1,
                Mathf.CeilToInt(
                    (right - origin.x) * ppu - epsilon) - 1);

            int firstY = Mathf.Min(
                TerrainMask.Height - 1,
                Mathf.FloorToInt(
                    (fromY - origin.y) * ppu - epsilon));

            int lastY = Mathf.Max(
                0,
                Mathf.CeilToInt(
                    (toY - origin.y) * ppu - 1f - epsilon));

            if (firstX > lastX || firstY < lastY)
                return false;

            for (int y = firstY; y >= lastY; y--)
            {
                for (int x = firstX; x <= lastX; x++)
                {
                    if (!terrain.Mask.IsSolid(x, y))
                        continue;

                    float surfaceY =
                        origin.y + (y + 1) / ppu;

                    hit = new FloorHit(
                        terrain,
                        y,
                        firstX,
                        lastX,
                        surfaceY);

                    return true;
                }
            }

            return false;
        }
    }
}
