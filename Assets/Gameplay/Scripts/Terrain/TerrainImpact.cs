using System;

namespace PirateGame.Gameplay.Terrain
{
    // Integer angular profile shared by physical removal and all artwork layers.
    internal readonly struct TerrainImpact
    {
        private const int Unit = 1024;
        private const int Amplitude = 315;
        private readonly int x, y, radius;
        private const int AreaCorrection = 15;
        private readonly int phase;
        private readonly short[] contour;
        internal int X => x;
        internal int Y => y;
        internal int Extent => contour == null ? radius :
            (int)Math.Min(int.MaxValue, ((long)radius * (Unit + Amplitude) + Unit - 1) / Unit);

        internal TerrainImpact(int x, int y, int radius, bool organic)
        {
            (this.x, this.y, this.radius) = (x, y, radius);
            contour = null;
            phase = 0;
            if (!organic || radius < 5) return;

            contour = new short[8];
            uint state = unchecked((uint)x * 0x9E3779B9u ^ (uint)y * 0x85EBCA6Bu ^ (uint)radius * 0xC2B2AE35u);
            phase = (int)(state >> 19) & (8 * Unit - 1);
            for (int i = 0; i < contour.Length / 2; i++)
            {
                state = unchecked(state + 0x9E3779B9u);
                uint sample = unchecked((state ^ (state >> 16)) * 0x85EBCA6Bu);
                sample ^= sample >> 13;
                int magnitude = 195 + (int)(sample % (Amplitude - 194));
                contour[i] = (short)((sample & 256) == 0 ? magnitude : -magnitude);
                // Opposite rays cancel first-order area changes.
                contour[i + 4] = (short)-contour[i];
            }
        }

        internal bool Includes(int cellX, int cellY)
        {
            long dx = (long)cellX - x, dy = (long)cellY - y;
            long ax = Math.Abs(dx), ay = Math.Abs(dy);
            if (ax > Extent || ay > Extent) return false;
            double distanceSquared = (double)dx * dx + (double)dy * dy;
            if (contour == null || distanceSquared == 0) return distanceSquared <= (double)radius * radius;

            double inner = (long)radius * (Unit - Amplitude - AreaCorrection) / (double)Unit;
            if (distanceSquared <= inner * inner) return true;
            long sum = ax + ay;
            int angle = dx >= 0
                ? dy >= 0 ? (int)(4 * Unit * ay / sum) : 12 * Unit + (int)(4 * Unit * ax / sum)
                : dy >= 0 ? 4 * Unit + (int)(4 * Unit * ax / sum) : 8 * Unit + (int)(4 * Unit * ay / sum);
            angle = (angle / 2 + phase) & (8 * Unit - 1);
            int sector = angle / Unit;
            int t = angle % Unit;
            // Linear joins keep the broad breaks angular.
            int offset = (contour[sector] * (Unit - t) + contour[(sector + 1) & 7] * t) / Unit;
            double reach = (long)radius * (Unit + offset - AreaCorrection) / (double)Unit;
            return distanceSquared <= reach * reach;
        }
    }
}
