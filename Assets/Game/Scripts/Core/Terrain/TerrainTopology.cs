using System;

namespace Game.Core
{
    /// <summary>
    /// Connected-component flood fill and debris pruning over a <see cref="TerrainMask"/>.
    /// Tracks component continuation across cuts so grounded structures detect terrain splits.
    /// </summary>
    public sealed class TerrainTopology
    {
        private int _width;
        private int _height;
        private int[] _labels;
        private int[] _previousLabels;
        private int[] _queue;

        public int ComponentCount { get; private set; }
        public int Revision { get; private set; }
        public int RemovedDebrisPixels { get; private set; }

        public TerrainTopology(int width = TerrainMask.ArenaWidth, int height = TerrainMask.ArenaHeight)
        {
            AllocateBuffers(Math.Max(1, width), Math.Max(1, height));
        }

        private void AllocateBuffers(int width, int height)
        {
            _width = width;
            _height = height;
            int count = _width * _height;
            _labels = new int[count];
            _previousLabels = new int[count];
            _queue = new int[count];
        }

        public void Rebuild(TerrainMask mask, int minimumComponentPixels = 1)
        {
            if (mask == null)
            {
                throw new ArgumentNullException(nameof(mask));
            }

            if (mask.Width != _width || mask.Height != _height)
            {
                AllocateBuffers(mask.Width, mask.Height);
            }

            minimumComponentPixels = Math.Max(1, minimumComponentPixels);

            int[] temp = _previousLabels;
            _previousLabels = _labels;
            _labels = temp;

            Array.Clear(_labels, 0, _labels.Length);

            ComponentCount = 0;
            RemovedDebrisPixels = 0;

            for (int y = 0; y < _height; y++)
            {
                int rowOffset = y * _width;
                for (int x = 0; x < _width; x++)
                {
                    int index = rowOffset + x;
                    if (_labels[index] != 0 || !mask.IsSolid(x, y))
                    {
                        continue;
                    }

                    ComponentCount++;
                    int componentSize = FloodFill(mask, index, ComponentCount, out bool containsProtected);

                    if (componentSize < minimumComponentPixels && !containsProtected)
                    {
                        for (int i = 0; i < componentSize; i++)
                        {
                            int cellIndex = _queue[i];
                            mask.RemoveCell(cellIndex);
                            _labels[cellIndex] = 0;
                        }

                        RemovedDebrisPixels += componentSize;
                        ComponentCount--;
                    }
                }
            }

            Revision++;
        }

        public int ResolveContinuation(int oldComponentId, ref int anchorX, ref int anchorY)
        {
            if (oldComponentId <= 0)
            {
                return 0;
            }

            if (anchorX >= 0 && anchorX < _width && anchorY >= 0 && anchorY < _height)
            {
                int index = anchorY * _width + anchorX;
                if (_previousLabels[index] == oldComponentId && _labels[index] != 0)
                {
                    return _labels[index];
                }
            }

            long bestDistance = long.MaxValue;
            int bestX = -1;
            int bestY = -1;
            int bestComponent = 0;

            for (int y = 0; y < _height; y++)
            {
                int rowOffset = y * _width;
                for (int x = 0; x < _width; x++)
                {
                    int index = rowOffset + x;
                    if (_previousLabels[index] != oldComponentId || _labels[index] == 0)
                    {
                        continue;
                    }

                    long dx = (long)x - anchorX;
                    long dy = (long)y - anchorY;
                    long distance = dx * dx + dy * dy;

                    bool better = distance < bestDistance || (distance == bestDistance && y > bestY);
                    if (!better)
                    {
                        continue;
                    }

                    bestDistance = distance;
                    bestX = x;
                    bestY = y;
                    bestComponent = _labels[index];
                }
            }

            if (bestComponent != 0)
            {
                anchorX = bestX;
                anchorY = bestY;
            }

            return bestComponent;
        }

        private int FloodFill(TerrainMask mask, int startIndex, int componentId, out bool containsProtected)
        {
            int head = 0;
            int tail = 0;
            containsProtected = false;

            _labels[startIndex] = componentId;
            _queue[tail++] = startIndex;

            while (head < tail)
            {
                int index = _queue[head++];
                int x = index % _width;
                int y = index / _width;

                if (mask.IsProtected(x, y))
                {
                    containsProtected = true;
                }

                TryVisit(mask, x - 1, y, componentId, ref tail);
                TryVisit(mask, x + 1, y, componentId, ref tail);
                TryVisit(mask, x, y - 1, componentId, ref tail);
                TryVisit(mask, x, y + 1, componentId, ref tail);
            }

            return tail;
        }

        private void TryVisit(TerrainMask mask, int x, int y, int componentId, ref int tail)
        {
            if (!mask.IsInside(x, y))
            {
                return;
            }

            int index = y * _width + x;
            if (_labels[index] != 0 || !mask.IsSolid(x, y))
            {
                return;
            }

            _labels[index] = componentId;
            _queue[tail++] = index;
        }

        public int GetComponentId(int x, int y)
        {
            if (x < 0 || x >= _width || y < 0 || y >= _height)
            {
                return 0;
            }

            return _labels[y * _width + x];
        }
    }
}
