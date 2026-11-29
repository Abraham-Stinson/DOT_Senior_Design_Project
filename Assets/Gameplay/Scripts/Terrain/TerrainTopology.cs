
using System;

namespace PirateGame.Gameplay.Terrain
{
    public sealed class TerrainTopology
    {
        private int[] labels =
            new int[TerrainMask.Width * TerrainMask.Height];

        private int[] previousLabels =
            new int[TerrainMask.Width * TerrainMask.Height];

        private readonly int[] queue =
            new int[TerrainMask.Width * TerrainMask.Height];

        public int ComponentCount { get; private set; }

        public int Revision { get; private set; }

        public int RemovedDebrisPixels { get; private set; }

        internal void Rebuild(
            TerrainMask mask,
            int minimumComponentPixels = 1)
        {
            if (mask == null)
                throw new ArgumentNullException(nameof(mask));

            minimumComponentPixels =
                Math.Max(1, minimumComponentPixels);

            var temporary = previousLabels;
            previousLabels = labels;
            labels = temporary;

            Array.Clear(labels, 0, labels.Length);

            ComponentCount = 0;
            RemovedDebrisPixels = 0;

            for (int y = 0; y < TerrainMask.Height; y++)
            {
                for (int x = 0; x < TerrainMask.Width; x++)
                {
                    int index = y * TerrainMask.Width + x;

                    if (labels[index] != 0)
                        continue;

                    if (!mask.IsSolid(x, y))
                        continue;

                    ComponentCount++;

                    int componentSize = FloodFill(
                        mask,
                        index,
                        ComponentCount);

                    if (componentSize < minimumComponentPixels)
                    {
                        for (int i = 0; i < componentSize; i++)
                        {
                            int cellIndex = queue[i];

                            mask.RemoveCell(cellIndex);
                            labels[cellIndex] = 0;
                        }

                        RemovedDebrisPixels += componentSize;

                        ComponentCount--;
                    }
                }
            }

            Revision++;
        }

        public int ResolveContinuation(
            int oldComponentId,
            ref int anchorX,
            ref int anchorY)
        {
            if (oldComponentId <= 0)
                return 0;

            if (anchorX >= 0 &&
                anchorX < TerrainMask.Width &&
                anchorY >= 0 &&
                anchorY < TerrainMask.Height)
            {
                int index =
                    anchorY * TerrainMask.Width + anchorX;

                if (previousLabels[index] == oldComponentId &&
                    labels[index] != 0)
                {
                    return labels[index];
                }
            }

            long bestDistance = long.MaxValue;

            int bestX = -1;
            int bestY = -1;
            int bestComponent = 0;

            for (int y = 0; y < TerrainMask.Height; y++)
            {
                for (int x = 0; x < TerrainMask.Width; x++)
                {
                    int index = y * TerrainMask.Width + x;

                    if (previousLabels[index] != oldComponentId ||
                        labels[index] == 0)
                    {
                        continue;
                    }

                    long dx = (long)x - anchorX;
                    long dy = (long)y - anchorY;

                    long distance = dx * dx + dy * dy;

                    bool better =
                        distance < bestDistance ||
                        (distance == bestDistance && y > bestY);

                    if (!better)
                        continue;

                    bestDistance = distance;
                    bestX = x;
                    bestY = y;
                    bestComponent = labels[index];
                }
            }

            if (bestComponent != 0)
            {
                anchorX = bestX;
                anchorY = bestY;
            }

            return bestComponent;
        }

        private int FloodFill(
            TerrainMask mask,
            int startIndex,
            int componentId)
        {
            int head = 0;
            int tail = 0;

            labels[startIndex] = componentId;
            queue[tail++] = startIndex;

            while (head < tail)
            {
                int index = queue[head++];

                int x = index % TerrainMask.Width;
                int y = index / TerrainMask.Width;

                TryVisit(
                    mask, x - 1, y,
                    componentId, ref tail);

                TryVisit(
                    mask, x + 1, y,
                    componentId, ref tail);

                TryVisit(
                    mask, x, y - 1,
                    componentId, ref tail);

                TryVisit(
                    mask, x, y + 1,
                    componentId, ref tail);
            }

            return tail;
        }

        private void TryVisit(
            TerrainMask mask,
            int x,
            int y,
            int componentId,
            ref int tail)
        {
            if (!mask.IsInside(x, y))
                return;

            int index = y * TerrainMask.Width + x;

            if (labels[index] != 0)
                return;

            if (!mask.IsSolid(x, y))
                return;

            labels[index] = componentId;
            queue[tail++] = index;
        }

        public int GetComponentId(int x, int y)
        {
            if (x < 0 || x >= TerrainMask.Width ||
                y < 0 || y >= TerrainMask.Height)
            {
                return 0;
            }

            return labels[y * TerrainMask.Width + x];
        }
    }
}
