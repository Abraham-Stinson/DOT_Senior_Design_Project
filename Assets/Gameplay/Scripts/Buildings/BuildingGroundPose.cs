using PirateGame.Gameplay.Terrain;
using UnityEngine;

namespace PirateGame.Gameplay.Buildings
{
    internal readonly struct BuildingGroundPose
    {
        internal readonly SurfaceResult Surface;
        internal readonly Vector2 Anchor;
        internal readonly Vector2Int SupportCell;
        internal readonly Vector2 Position;
        internal readonly Quaternion Rotation;

        private BuildingGroundPose(SurfaceResult surface, Vector2 anchor, Vector2Int supportCell, float halfHeight)
        {
            Surface = surface;
            Anchor = anchor;
            SupportCell = supportCell;
            Position = anchor + surface.Normal * halfHeight;
            Rotation = Quaternion.Euler(0f, 0f, surface.SlopeDegrees);
        }

        internal static bool TrySolve(DestructibleTerrain terrain, float x, float top, float bottom,
            Vector2 halfSize, BuildingFootprint settings, out BuildingGroundPose pose)
        {
            var sampling = SurfaceSampling.Default;
            sampling.supportDepth = settings.GroundContactTolerance;
            var query = new SurfaceQuery(new Vector2(x, top), halfSize.x * 2f, top - bottom, sampling);
            if (DynamicSurfaceSolver.TryFitFootprint(terrain, query, settings.MaximumSlope,
                    settings.MinimumGroundSupport, out var surface, out var anchor, out var supportCell))
            {
                pose = new BuildingGroundPose(surface, anchor, supportCell, halfSize.y);
                return pose.HasClearance(terrain, halfSize, settings.GroundContactTolerance);
            }

            pose = default;
            return false;
        }

        internal bool HasClearance(DestructibleTerrain terrain, Vector2 halfSize, float tolerance)
        {
            Vector2 tangent = Surface.Tangent;
            Vector2 normal = Surface.Normal;
            Vector2 extents = new Vector2(Mathf.Abs(tangent.x) * halfSize.x + Mathf.Abs(normal.x) * halfSize.y,
                Mathf.Abs(tangent.y) * halfSize.x + normal.y * halfSize.y);
            Vector2 origin = terrain.transform.position;
            float pixel = terrain.Mask.CellSize;
            Vector2 min = (Position - extents - origin) / pixel;
            Vector2 max = (Position + extents - origin) / pixel;
            int firstX = Mathf.Max(0, Mathf.FloorToInt(min.x));
            int lastX = Mathf.Min(terrain.Mask.PixelWidth - 1, Mathf.FloorToInt(max.x));
            int lastY = Mathf.Min(terrain.Mask.PixelHeight - 1, Mathf.FloorToInt(max.y));
            for (int y = Mathf.Max(0, Mathf.FloorToInt(min.y)); y <= lastY; y++)
            for (int x = firstX; x <= lastX; x++)
            {
                if (!terrain.Mask.IsSolid(x, y)) continue;
                Vector2 delta = origin + new Vector2(x + .5f, y + .5f) * pixel - Position;
                float above = Vector2.Dot(delta, normal);
                if (Mathf.Abs(Vector2.Dot(delta, tangent)) < halfSize.x &&
                    above > -halfSize.y + tolerance && above < halfSize.y)
                    return false;
            }
            return true;
        }

        internal static void Apply(Transform root, Vector3 position, Quaternion rotation)
        {
            root.SetPositionAndRotation(position, rotation);
            if (root.TryGetComponent<CannonTower>(out var cannon)) cannon.RefreshWorldAim();
            if (root.TryGetComponent<ShieldTower>(out var shield)) shield.RefreshWorldAim();
        }
    }
}
