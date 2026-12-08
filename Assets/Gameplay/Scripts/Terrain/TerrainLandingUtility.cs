
using UnityEngine;

namespace PirateGame.Gameplay.Terrain
{
    public static class TerrainLandingUtility
    {
        internal const float WorldKillY = -6.5f;

        internal static float Drop(float height, float dt, float gravity, float maxSpeed, float boundary,
            ref float speed)
        {
            speed = Mathf.Min(maxSpeed, speed + gravity * dt);
            return Mathf.Max(boundary, height - speed * dt);
        }

        internal static float EaseOut(float t) => t * (2f - t);

        internal struct ExposedSurfaces
        {
            private readonly DestructibleTerrain terrain;
            private readonly int column, lastRow;
            private int row;

            internal ExposedSurfaces(DestructibleTerrain terrain, float x, float top, float bottom)
            {
                this.terrain = terrain;
                column = 0;
                lastRow = 0;
                row = -1;
                if (!terrain || !terrain.isActiveAndEnabled || terrain.Mask == null ||
                    terrain.Topology == null || top < bottom) return;

                var mask = terrain.Mask;
                Vector2 origin = terrain.transform.position;
                column = Mathf.FloorToInt((x - origin.x) * mask.Resolution);
                if (column < 0 || column >= mask.PixelWidth) return;
                row = Mathf.Min(mask.PixelHeight - 1,
                    Mathf.FloorToInt((top - origin.y) * mask.Resolution - 1f + .001f));
                lastRow = Mathf.Max(0, Mathf.CeilToInt((bottom - origin.y) * mask.Resolution - 1f - .001f));
            }

            internal bool Next(out float height, out int component)
            {
                height = default;
                component = 0;
                for (; row >= lastRow; row--)
                {
                    if (!terrain.Mask.IsSolid(column, row) || terrain.Mask.IsSolid(column, row + 1)) continue;
                    component = terrain.Topology.GetComponentId(column, row);
                    height = terrain.transform.position.y + (row + 1) * terrain.Mask.CellSize;
                    row--;
                    return component != 0;
                }
                return false;
            }
        }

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

            if (!TryGetSearchWindow(terrain, left, right, fromY, toY,
                    out int firstX, out int lastX, out int firstY, out int lastY))
                return false;

            float originY = terrain.transform.position.y;
            float ppu = terrain.Mask.Resolution;

            for (int y = firstY; y >= lastY; y--)
            {
                for (int x = firstX; x <= lastX; x++)
                {
                    if (!terrain.Mask.IsSolid(x, y))
                        continue;

                    float surfaceY = originY + (y + 1) / ppu;
                    hit = new FloorHit(terrain, y, firstX, lastX, surfaceY);
                    return true;
                }
            }

            return false;
        }

        internal static bool TryGetSearchWindow(
            DestructibleTerrain terrain, float left, float right, float fromY, float toY,
            out int firstX, out int lastX, out int firstY, out int lastY)
        {
            firstX = lastX = firstY = lastY = 0;
            if (terrain == null ||
                terrain.Mask == null ||
                toY > fromY ||
                right <= left)
            {
                return false;
            }

            Vector3 origin = terrain.transform.position;

            float ppu = terrain.Mask.Resolution;

            const float epsilon = 0.001f;

            firstX = Mathf.Max(
                0,
                Mathf.FloorToInt(
                    (left - origin.x) * ppu + epsilon));

            lastX = Mathf.Min(
                terrain.Mask.PixelWidth - 1,
                Mathf.CeilToInt(
                    (right - origin.x) * ppu - epsilon) - 1);

            firstY = Mathf.Min(
                terrain.Mask.PixelHeight - 1,
                Mathf.FloorToInt(
                    (fromY - origin.y) * ppu - epsilon));

            lastY = Mathf.Max(
                0,
                Mathf.CeilToInt(
                    (toY - origin.y) * ppu - 1f - epsilon));

            return firstX <= lastX && firstY >= lastY;
        }
    }
}
