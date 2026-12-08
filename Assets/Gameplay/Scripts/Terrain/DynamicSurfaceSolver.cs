using System;
using System.Collections.Generic;
using UnityEngine;

namespace PirateGame.Gameplay.Terrain
{
    [Serializable]
    public struct SurfaceSampling
    {
        public const int MaxSamples = 21;

        [Range(3, MaxSamples)] public int sampleCount;
        [Min(0f)] public float supportDepth;
        [Min(0f)] public float fitDepth;
        [Min(0f)] public float maxStepHeight;

        public static SurfaceSampling Default => new SurfaceSampling
        {
            sampleCount = 7,
            supportDepth = 0.10f,
            fitDepth = 1f,
            maxStepHeight = 0.12f
        };
    }

    public readonly struct SurfaceQuery
    {
        public readonly Vector2 Origin;
        public readonly float FootWidth;
        public readonly float MaxDrop;
        public readonly SurfaceSampling Sampling;

        public SurfaceQuery(Vector2 origin, float footWidth, float maxDrop)
            : this(origin, footWidth, maxDrop, SurfaceSampling.Default) { }

        public SurfaceQuery(Vector2 origin, float footWidth, float maxDrop, SurfaceSampling sampling)
        {
            Origin = origin;
            FootWidth = footWidth;
            MaxDrop = maxDrop;
            Sampling = sampling;
        }
    }

    public enum SurfaceStatus
    {
        InvalidQuery,
        TerrainUnavailable,
        NoSurface,
        Found
    }

    public enum SurfaceSampleStatus
    {
        Missing,
        OtherComponent,
        OutsideFit,
        FitOnly,
        Supporting
    }

    public readonly struct SurfaceSample
    {
        public readonly Vector2 Start;
        public readonly Vector2 End;
        public readonly SurfaceSampleStatus Status;

        internal SurfaceSample(Vector2 start, Vector2 end, SurfaceSampleStatus status)
        {
            Start = start;
            End = end;
            Status = status;
        }
    }

    public readonly struct SurfaceResult
    {
        public readonly SurfaceStatus Status;
        public readonly DestructibleTerrain Terrain;
        public readonly int TerrainId;
        public readonly int ComponentId;
        public readonly int Revision;
        public readonly Vector2Int Cell;
        public readonly Vector2 Contact;
        public readonly Vector2 Normal;
        public readonly Vector2 Tangent;
        public readonly float SlopeDegrees;
        public readonly bool HasReliableSlope;
        public readonly Vector2 SupportInterval;
        public readonly float SupportedFraction;
        internal readonly Vector2Int FitColumns;

        public bool Found => Status == SurfaceStatus.Found;
        public float SupportWidth => SupportInterval.y - SupportInterval.x;

        internal SurfaceResult(SurfaceStatus status)
        {
            this = default;
            Status = status;
        }

        internal SurfaceResult(DestructibleTerrain terrain, int componentId, Vector2Int cell,
            Vector2 contact, float slope, bool hasReliableSlope, Vector2 supportInterval, float fraction,
            Vector2Int fitColumns)
        {
            Status = SurfaceStatus.Found;
            Terrain = terrain;
            TerrainId = terrain.TerrainId;
            ComponentId = componentId;
            Revision = terrain.Topology.Revision;
            Cell = cell;
            Contact = contact;
            Tangent = new Vector2(1f, slope).normalized;
            Normal = new Vector2(-Tangent.y, Tangent.x);
            SlopeDegrees = Mathf.Atan(slope) * Mathf.Rad2Deg;
            HasReliableSlope = hasReliableSlope;
            SupportInterval = supportInterval;
            SupportedFraction = fraction;
            FitColumns = fitColumns;
        }

        public bool MeetsLimits(float maxSlopeDegrees, float minSupportedFraction) =>
            Found && HasReliableSlope && Mathf.Abs(SlopeDegrees) <= maxSlopeDegrees &&
            SupportedFraction >= minSupportedFraction;

        // The topology retains labels for the current and immediately previous revisions.
        public bool IsContinuationOf(SurfaceResult previous)
        {
            if (!Found || !previous.Found || Terrain == null || Terrain != previous.Terrain ||
                Revision != Terrain.Topology.Revision)
                return false;
            if (Revision == previous.Revision)
                return ComponentId == previous.ComponentId;
            if (Revision != previous.Revision + 1)
                return false;

            int x = previous.Cell.x;
            int y = previous.Cell.y;
            return Terrain.Topology.ResolveContinuation(previous.ComponentId, ref x, ref y) == ComponentId;
        }
    }

    /// <summary>Read-only vertical queries on the current physical terrain mask.</summary>
    public static class DynamicSurfaceSolver
    {
        internal readonly struct SupportBand
        {
            internal readonly Vector2 Anchor;
            internal readonly float Slope, Tolerance;
            internal readonly int Component;

            internal SupportBand(Vector2 anchor, Vector2 tangent, float tolerance, int component)
            {
                Anchor = anchor;
                Slope = tangent.y / Mathf.Max(.01f, tangent.x);
                Tolerance = tolerance;
                Component = component;
            }
        }

        public static SurfaceResult FindBelow(DestructibleTerrain terrain, in SurfaceQuery query) =>
            FindBelow(terrain, in query, Span<SurfaceSample>.Empty, out _);

        // Pass zero foot width to FindBelow for a single point. Sample buffers are optional.
        public static SurfaceResult FindBelow(DestructibleTerrain terrain, in SurfaceQuery query,
            Span<SurfaceSample> samples, out int written)
            => FindBelow(terrain, query, samples, out written, null);

        private static SurfaceResult FindBelow(DestructibleTerrain terrain, in SurfaceQuery query,
            Span<SurfaceSample> samples, out int written, SupportBand? band)
        {
            written = 0;
            if (!IsValid(in query))
                return new SurfaceResult(SurfaceStatus.InvalidQuery);
            if (terrain == null || terrain.Mask == null || terrain.Topology == null)
                return new SurfaceResult(SurfaceStatus.TerrainUnavailable);

            float ppu = terrain.Mask.Resolution;
            float cellSize = terrain.Mask.CellSize;
            Vector2 origin = terrain.transform.position;
            Vector2 start = query.Origin;
            float bottom = start.y - query.MaxDrop;
            bool point = query.FootWidth == 0f;
            float left = start.x - query.FootWidth * 0.5f;
            float right = start.x + query.FootWidth * 0.5f;
            int pointColumn = Mathf.FloorToInt((start.x - origin.x) * ppu);
            if (point)
            {
                left = origin.x + pointColumn * cellSize;
                right = left + cellSize;
            }

            int count = point ? 1 : Mathf.Clamp(query.Sampling.sampleCount, 3, SurfaceSampling.MaxSamples);
            written = Mathf.Min(count, samples.Length);
            // Initialise rays even when the footprint misses the terrain grid.
            for (int i = 0; i < written; i++)
            {
                float x = point ? start.x : SampleX(left, right, i, count);
                samples[i] = new SurfaceSample(new Vector2(x, start.y), new Vector2(x, bottom),
                    SurfaceSampleStatus.Missing);
            }

            if (!TerrainLandingUtility.TryGetSearchWindow(terrain, left, right, start.y, bottom,
                    out int firstX, out int lastX, out int firstY, out int lastY))
                return new SurfaceResult(SurfaceStatus.NoSurface);

            TerrainMask mask = terrain.Mask;
            TerrainTopology topology = terrain.Topology;
            Span<short> rows = stackalloc short[lastX - firstX + 1];
            int seedX = -1;
            int seedRow = -1;
            float seedDistance = float.PositiveInfinity;
            for (int x = firstX; x <= lastX; x++)
            {
                int top = firstY;
                int bottomRow = lastY;
                if (band is SupportBand support)
                {
                    float dx = origin.x + (x + .5f) * cellSize - support.Anchor.x;
                    float plane = support.Anchor.y + support.Slope * dx - origin.y;
                    top = Mathf.Min(top, Mathf.FloorToInt((plane + support.Tolerance) * ppu - 1f));
                    bottomRow = Mathf.Max(bottomRow, Mathf.CeilToInt((plane - support.Tolerance) * ppu - 1f));
                }
                int row = FindExposedRow(mask, x, top, bottomRow, topology, band?.Component ?? 0);
                rows[x - firstX] = (short)row;
                float distance = Mathf.Abs(origin.x + (x + 0.5f) * cellSize - start.x);
                if (row < 0 || row < seedRow || (row == seedRow && distance >= seedDistance))
                    continue;

                seedX = x;
                seedRow = row;
                seedDistance = distance;
            }

            if (seedX < 0)
                return new SurfaceResult(SurfaceStatus.NoSurface);

            int component = topology.GetComponentId(seedX, seedRow);
            float seedLeft = origin.x + seedX * cellSize;
            Vector2 contact = new Vector2(
                point ? start.x : (Mathf.Max(left, seedLeft) + Mathf.Min(right, seedLeft + cellSize)) * 0.5f,
                origin.y + (seedRow + 1) * cellSize);
            float fitDrop = Mathf.Max(query.Sampling.fitDepth, query.Sampling.supportDepth) * ppu;
            float maxStep = Mathf.Max(1f, query.Sampling.maxStepHeight * ppu);
            int fitLeft = ExtendFit(rows, firstX, mask, topology, component, seedX, -1, seedRow - fitDrop, maxStep);
            int fitRight = ExtendFit(rows, firstX, mask, topology, component, seedX, 1, seedRow - fitDrop, maxStep);
            float supportMinRow = seedRow - query.Sampling.supportDepth * ppu;
            Vector2 interval = FindSupport(rows, origin.x, cellSize, firstX, fitLeft, fitRight, left, right,
                supportMinRow, out float supportFraction);

            Span<Vector2Int> fit = stackalloc Vector2Int[count];
            int fitCount = 0;
            for (int i = 0; i < count; i++)
            {
                float x = point ? start.x : SampleX(left, right, i, count);
                int column = Mathf.FloorToInt((x - origin.x) * ppu);
                if (column < firstX || column > lastX || rows[column - firstX] < 0)
                    continue;

                int row = rows[column - firstX];
                var status = SurfaceSampleStatus.OtherComponent;
                if (topology.GetComponentId(column, row) == component)
                {
                    status = SurfaceSampleStatus.OutsideFit;
                    if (column >= fitLeft && column <= fitRight)
                    {
                        status = row >= supportMinRow ? SurfaceSampleStatus.Supporting : SurfaceSampleStatus.FitOnly;
                        if (fitCount == 0 || fit[fitCount - 1].x != column)
                            fit[fitCount++] = new Vector2Int(column, row);
                    }
                }

                if (i < written)
                    samples[i] = new SurfaceSample(samples[i].Start,
                        new Vector2(x, origin.y + (row + 1) * cellSize), status);
            }

            bool reliable = fitCount >= 3;
            float slope = reliable ? MedianSlope(fit.Slice(0, fitCount)) : 0f;
            return new SurfaceResult(terrain, component, new Vector2Int(seedX, seedRow), contact,
                slope, reliable, point ? new Vector2(start.x, start.x) : interval, supportFraction,
                new Vector2Int(fitLeft, fitRight));
        }

        internal static bool TryFitFootprint(DestructibleTerrain terrain, in SurfaceQuery query,
            float maxSlope, float minSupport, out SurfaceResult surface,
            out Vector2 baseCenter, out Vector2Int contact, SupportBand? band = null)
        {
            baseCenter = default;
            contact = default;
            Span<SurfaceSample> samples = stackalloc SurfaceSample[SurfaceSampling.MaxSamples];
            surface = FindBelow(terrain, query, samples, out int count, band);
            if (!surface.HasReliableSlope || Mathf.Abs(surface.SlopeDegrees) > maxSlope)
                return false;

            float centerX = query.Origin.x;
            float slope = surface.Tangent.y / surface.Tangent.x;
            float cellSize = terrain.Mask.CellSize;
            Vector2 origin = terrain.transform.position;
            Span<float> heights = stackalloc float[count];
            int fitted = 0;
            for (int i = 0; i < count; i++)
            {
                SurfaceSample sample = samples[i];
                if (sample.Status != SurfaceSampleStatus.Supporting && sample.Status != SurfaceSampleStatus.FitOnly)
                    continue;
                int column = Mathf.FloorToInt((sample.End.x - origin.x) / cellSize);
                float x = origin.x + (column + .5f) * cellSize;
                InsertSorted(heights, fitted++, sample.End.y - slope * (x - centerX));
            }
            float centerY = (heights[(fitted - 1) / 2] + heights[fitted / 2]) * .5f;
            baseCenter = new Vector2(centerX, centerY);
            return HasFootSupport(terrain, baseCenter, surface.Tangent, query.FootWidth,
                query.Sampling.supportDepth, minSupport, surface.ComponentId, surface.FitColumns, out contact);
        }

        internal static bool HasFootSupport(DestructibleTerrain terrain, Vector2 center, Vector2 tangent,
            float width, float tolerance, float minSupport, int component, Vector2Int columns, out Vector2Int contact)
            => HasFootSupport(terrain, center, tangent, width, tolerance, minSupport, component, columns,
                out contact, out _);

        internal static bool HasFootSupport(DestructibleTerrain terrain, Vector2 center, Vector2 tangent,
            float width, float tolerance, float minSupport, int component, Vector2Int columns,
            out Vector2Int contact, out Vector2 interval)
        {
            contact = default;
            interval = default;
            float cellSize = terrain.Mask.CellSize;
            Vector2 origin = terrain.transform.position;
            float halfWidth = width * tangent.x * .5f;
            float left = center.x - halfWidth;
            float right = center.x + halfWidth;
            int startX = Mathf.Max(columns.x, Mathf.FloorToInt((left - origin.x) / cellSize));
            int endX = Mathf.Min(columns.y, Mathf.CeilToInt((right - origin.x) / cellSize) - 1);
            float slope = tangent.y / tangent.x;
            float run = 0f;
            float longest = 0f;
            var mask = terrain.Mask;
            tolerance /= tangent.x;
            int lastRow = -1;
            float closest = float.PositiveInfinity;
            Vector2Int runContact = default;
            for (int x = startX; x <= endX; x++)
            {
                float edge = origin.x + x * cellSize;
                float dx = edge + .5f * cellSize - center.x;
                float relativeY = center.y + slope * dx - origin.y;
                int high = Mathf.Min(mask.PixelHeight - 1, Mathf.FloorToInt((relativeY + tolerance) / cellSize - 1f));
                int low = Mathf.Max(0, Mathf.CeilToInt((relativeY - tolerance) / cellSize - 1f));
                int row = FindExposedRow(mask, x, high, low);
                if (row < 0 || terrain.Topology.GetComponentId(x, row) != component)
                {
                    run = 0f;
                    closest = float.PositiveInfinity;
                    lastRow = -1;
                    continue;
                }

                if (lastRow >= 0 && !SharesLocalEdge(mask, x - 1, lastRow, x, row))
                {
                    run = 0f;
                    closest = float.PositiveInfinity;
                }
                lastRow = row;
                if (Mathf.Abs(dx) < closest)
                {
                    closest = Mathf.Abs(dx);
                    runContact = new Vector2Int(x, row);
                }
                run += Mathf.Min(right, edge + cellSize) - Mathf.Max(left, edge);
                if (run > longest)
                {
                    longest = run;
                    contact = runContact;
                    float end = Mathf.Min(right, edge + cellSize);
                    interval = new Vector2(end - longest, end);
                }
            }

            return longest >= (right - left) * minSupport;
        }

        public static SurfaceResult FindBelow(IReadOnlyList<DestructibleTerrain> terrains, in SurfaceQuery query)
        {
            if (!IsValid(in query))
                return new SurfaceResult(SurfaceStatus.InvalidQuery);

            var best = new SurfaceResult(SurfaceStatus.TerrainUnavailable);
            if (terrains == null)
                return best;

            for (int i = 0; i < terrains.Count; i++)
            {
                SurfaceResult candidate = FindBelow(terrains[i], in query);
                if (!best.Found && candidate.Status == SurfaceStatus.NoSurface)
                    best = candidate;
                if (candidate.Found && (!best.Found || candidate.Contact.y > best.Contact.y ||
                    (candidate.Contact.y == best.Contact.y && candidate.TerrainId < best.TerrainId)))
                    best = candidate;
            }
            return best;
        }

        private static bool IsValid(in SurfaceQuery query) =>
            float.IsFinite(query.Origin.x) && float.IsFinite(query.Origin.y) &&
            float.IsFinite(query.FootWidth) && query.FootWidth >= 0f &&
            float.IsFinite(query.MaxDrop) && query.MaxDrop >= 0f &&
            float.IsFinite(query.Sampling.supportDepth) && query.Sampling.supportDepth >= 0f &&
            float.IsFinite(query.Sampling.fitDepth) && query.Sampling.fitDepth >= 0f &&
            float.IsFinite(query.Sampling.maxStepHeight) && query.Sampling.maxStepHeight >= 0f;

        private static float SampleX(float left, float right, int index, int count) =>
            Mathf.Lerp(left, right, (index + 0.5f) / count);

        private static int FindExposedRow(TerrainMask mask, int x, int top, int bottom,
            TerrainTopology topology = null, int component = 0)
        {
            // Entering the search from inside solid does not create an exposed surface.
            bool solidAbove = mask.IsSolid(x, top + 1);
            for (int y = top; y >= bottom; y--)
            {
                bool solid = mask.IsSolid(x, y);
                if (solid && !solidAbove && (component == 0 || topology.GetComponentId(x, y) == component))
                    return y;
                solidAbove = solid;
            }
            return -1;
        }

        private static int ExtendFit(ReadOnlySpan<short> rows, int firstX, TerrainMask mask, TerrainTopology topology,
            int component, int seedX, int direction, float minRow, float maxStep)
        {
            int current = seedX - firstX;
            for (int next = current + direction; next >= 0 && next < rows.Length; next += direction)
            {
                int row = rows[next];
                int currentRow = rows[current];
                if (row < 0 || row < minRow || Mathf.Abs(row - currentRow) > maxStep ||
                    topology.GetComponentId(next + firstX, row) != component ||
                    !SharesLocalEdge(mask, firstX + current, currentRow, firstX + next, row))
                    break;

                current = next;
            }
            return current + firstX;
        }

        private static bool SharesLocalEdge(TerrainMask mask, int a, int rowA, int b, int rowB)
        {
            int highColumn = rowA > rowB ? a : b;
            int lowRow = Mathf.Min(rowA, rowB);
            for (int y = Mathf.Max(rowA, rowB) - 1; y >= lowRow; y--)
                if (!mask.IsSolid(highColumn, y))
                    return false;
            return true;
        }

        private static Vector2 FindSupport(ReadOnlySpan<short> rows, float originX, float cellSize, int firstX, int fitLeft,
            int fitRight, float left, float right, float minRow, out float fraction)
        {
            float total = 0f;
            float runWidth = 0f;
            float runStart = 0f;
            var widest = new Vector2(left, left);
            for (int x = fitLeft; x <= fitRight; x++)
            {
                if (rows[x - firstX] < minRow)
                {
                    runWidth = 0f;
                    continue;
                }

                float a = Mathf.Max(left, originX + x * cellSize);
                float b = Mathf.Min(right, originX + (x + 1) * cellSize);
                float width = b - a;
                if (runWidth == 0f)
                    runStart = a;
                runWidth += width;
                total += width;
                if (runWidth > widest.y - widest.x)
                    widest = new Vector2(runStart, b);
            }

            fraction = Mathf.Clamp01(total / (right - left));
            return widest;
        }

        private static float MedianSlope(ReadOnlySpan<Vector2Int> points)
        {
            int pairs = points.Length * (points.Length - 1) / 2;
            Span<float> slopes = stackalloc float[pairs];
            int count = 0;
            for (int i = 0; i < points.Length - 1; i++)
            {
                for (int j = i + 1; j < points.Length; j++)
                {
                    Vector2Int delta = points[j] - points[i];
                    float slope = (float)delta.y / delta.x;
                    // Insertion sort keeps this small, bounded stack buffer allocation-free.
                    InsertSorted(slopes, count++, slope);
                }
            }
            return (slopes[(count - 1) / 2] + slopes[count / 2]) * 0.5f;
        }

        private static void InsertSorted(Span<float> values, int index, float value)
        {
            while (index > 0 && values[index - 1] > value)
            {
                values[index] = values[index - 1];
                index--;
            }
            values[index] = value;
        }
    }
}
