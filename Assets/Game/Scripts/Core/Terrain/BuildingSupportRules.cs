using System;

namespace Game.Core
{
    /// <summary>
    /// Pure terrain support rules for narrowing grounded surface columns after cavity cuts
    /// and deciding whether a falling structure can land cleanly or must collapse.
    /// </summary>
    public static class BuildingSupportRules
    {
        public static int NarrowGroundedColumns(TerrainMask mask, TerrainSurfaceLayer.SurfaceColumn[] columns)
        {
            if (mask == null || columns == null)
            {
                return 0;
            }

            int narrowedColumns = 0;
            int length = Math.Min(columns.Length, mask.Width);

            for (int x = 0; x < length; x++)
            {
                TerrainSurfaceLayer.SurfaceColumn previous = columns[x];
                if (!previous.IsValid)
                {
                    continue;
                }

                int probeCount = previous.TopY - previous.BottomY + 1;
                if (!TerrainSurfaceLayer.TryCapture(mask, x, previous.TopY, probeCount, out TerrainSurfaceLayer.SurfaceColumn current))
                {
                    columns[x] = default;
                    continue;
                }

                int bottom = Math.Max(previous.BottomY, current.BottomY);
                int top = Math.Min(previous.TopY, current.TopY);

                if (bottom > top)
                {
                    columns[x] = default;
                    continue;
                }

                if (bottom > previous.BottomY)
                {
                    narrowedColumns++;
                }

                columns[x] = new TerrainSurfaceLayer.SurfaceColumn(x, bottom, top);
            }

            return narrowedColumns;
        }

        public static DestructionReason EvaluateLandingRejection(
            int hitTerrainId,
            int sourceTerrainId,
            int sourceComponent,
            TerrainMask sourceMask,
            TerrainTopology sourceTopology,
            TerrainSurfaceLayer.SurfaceColumn[] sourceColumns,
            int row,
            int firstX,
            int lastX)
        {
            if (hitTerrainId != sourceTerrainId)
            {
                return DestructionReason.DifferentTerrain;
            }

            if (sourceComponent == 0 || sourceMask == null || sourceTopology == null || sourceColumns == null)
            {
                return DestructionReason.SourceTerrainLost;
            }

            int clampedFirst = Math.Max(0, firstX);
            int clampedLast = Math.Min(sourceMask.Width - 1, Math.Min(sourceColumns.Length - 1, lastX));
            bool matchingLayer = false;

            for (int x = clampedFirst; x <= clampedLast; x++)
            {
                if (!sourceMask.IsSolid(x, row))
                {
                    continue;
                }

                int component = sourceTopology.GetComponentId(x, row);
                if (component != sourceComponent)
                {
                    return DestructionReason.DifferentTerrainComponent;
                }

                if (TerrainSurfaceLayer.IsSameLayer(sourceMask, sourceColumns[x], x, row))
                {
                    matchingLayer = true;
                }
            }

            return matchingLayer ? DestructionReason.None : DestructionReason.DifferentSurfaceLayer;
        }
    }
}
