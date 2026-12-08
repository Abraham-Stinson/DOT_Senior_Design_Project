using PirateGame.Gameplay.Terrain;
using PirateGame.Gameplay.Economy;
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
        internal readonly bool DepositBacked;
        internal bool IsCurrent => Surface.Terrain && Surface.Terrain.isActiveAndEnabled &&
            Surface.Terrain.Topology.Revision == Surface.Revision;

        internal BuildingGroundPose(SurfaceResult surface, Vector2 anchor, Vector2Int supportCell, float halfHeight,
            bool depositBacked = false)
        {
            Surface = surface;
            Anchor = anchor;
            SupportCell = supportCell;
            Position = anchor + surface.Normal * halfHeight;
            Rotation = Quaternion.Euler(0f, 0f, surface.SlopeDegrees);
            DepositBacked = depositBacked;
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

        internal static bool TrySolveAtSurface(DestructibleTerrain terrain, Vector2 contact, int component,
            Vector2 halfSize, BuildingFootprint settings, out BuildingGroundPose pose, out string rejection)
        {
            float tolerance = settings.GroundContactTolerance;
            float reach = halfSize.x * Mathf.Tan(settings.MaximumSlope * Mathf.Deg2Rad) + tolerance + terrain.Mask.CellSize;
            var sampling = SurfaceSampling.Default;
            sampling.supportDepth = tolerance;
            var band = new DynamicSurfaceSolver.SupportBand(contact, Vector2.right, reach, component);
            var query = new SurfaceQuery(contact + Vector2.up * reach, halfSize.x * 2f, 2f * reach, sampling);
            if (DynamicSurfaceSolver.TryFitFootprint(terrain, query, settings.MaximumSlope,
                    settings.MinimumGroundSupport, out var surface, out var anchor, out var cell, band))
            {
                pose = new BuildingGroundPose(surface, anchor, cell, halfSize.y);
                if (Mathf.Abs(Vector2.Dot(contact - anchor, surface.Normal)) <= tolerance &&
                    pose.HasClearance(terrain, halfSize, tolerance))
                { rejection = null; return true; }
                rejection = "TerrainClearance";
            }
            else rejection = FitRejection(surface, settings);
            return TryFitContact(terrain, contact, component, halfSize, settings, out pose, ref rejection);
        }

        private static string FitRejection(SurfaceResult surface, BuildingFootprint settings) =>
            !surface.Found ? "NoSurface" : !surface.HasReliableSlope ? "UnreliableSurface" :
            Mathf.Abs(surface.SlopeDegrees) > settings.MaximumSlope ? "SlopeLimit" : "InsufficientSupport";

        internal bool HasClearance(DestructibleTerrain terrain, Vector2 halfSize, float tolerance, bool fullCells = false)
        {
            Vector2 tangent = Surface.Tangent;
            Vector2 normal = Surface.Normal;
            Vector2 extents = new Vector2(Mathf.Abs(tangent.x) * halfSize.x + Mathf.Abs(normal.x) * halfSize.y,
                Mathf.Abs(tangent.y) * halfSize.x + normal.y * halfSize.y);
            Vector2 origin = terrain.transform.position;
            float pixel = terrain.Mask.CellSize;
            float halfCell = fullCells ? pixel * .5f : 0f;
            float localCell = halfCell * (Mathf.Abs(tangent.x) + Mathf.Abs(tangent.y));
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
                if (fullCells && (Mathf.Abs(delta.x) >= extents.x + halfCell ||
                                  Mathf.Abs(delta.y) >= extents.y + halfCell)) continue;
                float above = Vector2.Dot(delta, normal);
                if (Mathf.Abs(Vector2.Dot(delta, tangent)) < halfSize.x + localCell &&
                    above > -halfSize.y + tolerance - localCell && above < halfSize.y + localCell)
                    return false;
            }
            return true;
        }

        internal static bool TrySolveAtDeposit(DestructibleTerrain terrain, GoldDeposit deposit,
            DestructibleTerrain[] fields, Vector2 halfSize, BuildingFootprint settings,
            out BuildingGroundPose pose, out string rejection)
        {
            pose = default;
            rejection = "NoPhysicalDepositContact";
            if (!deposit.HasCurrentSupport(terrain) ||
                !deposit.TryGetPhysicalContact(terrain, deposit.ComponentId, out var cell))
                return false;

            Vector2 ore = deposit.Position;
            Vector2 contact = terrain.Grid.CellToWorld(new Vector2(cell.x + .5f, cell.y + 1));
            // Use the local samples for orientation only. The ore contact is what carries the camp.
            float reach = deposit.SupportWidth * .6f;
            var local = DynamicSurfaceSolver.FindBelow(terrain,
                new SurfaceQuery(ore + Vector2.up * reach, deposit.SupportWidth, 2f * reach));
            float angle = local.HasReliableSlope && local.ComponentId == deposit.ComponentId ? local.SlopeDegrees :
                Mathf.DeltaAngle(0f, deposit.transform.eulerAngles.z);
            angle = Mathf.Clamp(angle, -settings.MaximumSlope, settings.MaximumSlope);
            var surface = new SurfaceResult(terrain, deposit.ComponentId, cell, contact,
                Mathf.Tan(angle * Mathf.Deg2Rad), true, default, 0f, new Vector2Int(cell.x, cell.x));
            float maxLength = MiningCamp.MaximumFoundationLength;
            float horizontal = contact.x - ore.x;
            float maxLift = contact.y - ore.y + Mathf.Sqrt(Mathf.Max(0, maxLength * maxLength - horizontal * horizontal));
            float scale = terrain.Mask.CellSize;
            rejection = "FoundationTooLongOrTerrainClearance";
            for (float lift = 0f; maxLift >= 0f; lift = Mathf.Min(maxLift, lift + scale))
            {
                var candidate = new BuildingGroundPose(surface, ore + Vector2.up * lift, cell, halfSize.y, depositBacked: true);
                if (Vector2.Distance(candidate.Anchor, contact) <= maxLength && HasCampClearance(candidate, terrain, fields, halfSize))
                {
                    // Refine the first clear terrain-pixel step to put the body as low as it fits.
                    float lower = Mathf.Max(0f, lift - scale);
                    for (int i = 0; lift - lower > .001f && i < 5; i++)
                    {
                        float mid = (lower + lift) * .5f;
                        var lowerPose = new BuildingGroundPose(surface, ore + Vector2.up * mid, cell, halfSize.y, depositBacked: true);
                        if (Vector2.Distance(lowerPose.Anchor, contact) <= maxLength && HasCampClearance(lowerPose, terrain, fields, halfSize))
                        {
                            candidate = lowerPose;
                            lift = mid;
                        }
                        else lower = mid;
                    }
                    pose = candidate;
                    rejection = null;
                    return true;
                }
                if (lift >= maxLift) break;
            }
            return false;
        }

        private static bool HasCampClearance(BuildingGroundPose pose, DestructibleTerrain source,
            DestructibleTerrain[] fields, Vector2 halfSize)
        {
            foreach (var field in fields)
                if (field && field.isActiveAndEnabled && field.Mask != null &&
                    field.gameObject.scene == source.gameObject.scene && !pose.HasClearance(field, halfSize, 0f, fullCells: true))
                    return false;
            return true;
        }

        private static bool TryFitContact(DestructibleTerrain terrain, Vector2 point, int component,
            Vector2 halfSize, BuildingFootprint settings, out BuildingGroundPose pose, ref string rejection)
        {
            // A crater lip can win the first fit even when a lower, continuously supported plane exists.
            float width = halfSize.x * 2f;
            float tolerance = settings.GroundContactTolerance;
            int angles = Mathf.Max(1, Mathf.CeilToInt(settings.MaximumSlope / 5f));
            int heights = Mathf.Max(1, Mathf.CeilToInt(tolerance / terrain.Mask.CellSize));
            var cols = new Vector2Int(0, terrain.Mask.PixelWidth - 1);
            for (int angleStep = 0; angleStep <= 2 * angles; angleStep++)
            {
                float degrees = SignedStep(angleStep) * settings.MaximumSlope / angles;
                float radians = degrees * Mathf.Deg2Rad;
                var tangent = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
                for (int heightStep = 0; heightStep <= 2 * heights; heightStep++)
                {
                    Vector2 anchor = point + Vector2.up * (SignedStep(heightStep) * tolerance / (tangent.x * heights));
                    if (!DynamicSurfaceSolver.HasFootSupport(terrain, anchor, tangent, width, tolerance,
                            settings.MinimumGroundSupport, component, cols, out var contact, out var interval))
                        continue;

                    var surface = new SurfaceResult(terrain, component, contact, anchor, tangent.y / tangent.x,
                        true, interval, (interval.y - interval.x) / (width * tangent.x), cols);
                    pose = new BuildingGroundPose(surface, anchor, contact, halfSize.y);
                    if (pose.HasClearance(terrain, halfSize, tolerance))
                    { rejection = null; return true; }
                    rejection = "TerrainClearance";
                }
            }

            pose = default;
            return false;
        }

        private static int SignedStep(int step) => step % 2 == 0 ? -step / 2 : (step + 1) / 2;

        internal static void Apply(Transform root, Vector3 position, Quaternion rotation)
        {
            root.SetPositionAndRotation(position, rotation);
            if (root.TryGetComponent<CannonTower>(out var cannon)) cannon.RefreshWorldAim();
            if (root.TryGetComponent<ShieldTower>(out var shield)) shield.RefreshWorldAim();
        }
    }
}
