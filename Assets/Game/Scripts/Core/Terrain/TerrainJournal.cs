using System;

namespace Game.Core
{
    public struct TerrainCutRequest
    {
        public int TerrainId;
        public int X;
        public int Y;
        public int Radius;
        public int RequestId;
    }

    public struct TerrainCommitRecord
    {
        public TerrainCutRequest Cut;
        public int Sequence;
        public int Revision;
        public uint Checksum;
    }

    /// <summary>
    /// Pure deterministic commit/replay rules ensuring server and all clients apply the exact
    /// same terrain destruction sequence and post-cut topology revision & checksum.
    /// </summary>
    public static class TerrainJournal
    {
        public static bool Valid(int expectedTerrainId, TerrainMask mask, TerrainCutRequest cut)
        {
            return expectedTerrainId > 0
                && mask != null
                && cut.TerrainId == expectedTerrainId
                && mask.IsInside(cut.X, cut.Y)
                && cut.Radius > 0
                && cut.Radius <= 4 * mask.PixelsPerUnit;
        }

        public static int Commit(
            int expectedTerrainId,
            TerrainMask mask,
            TerrainTopology topology,
            TerrainCutRequest cut,
            Func<int, int, int, int> executeCut,
            ref int lastRequestId,
            ref int sequence,
            out TerrainCommitRecord record)
        {
            record = default;
            if (executeCut == null
                || topology == null
                || cut.RequestId <= lastRequestId
                || !Valid(expectedTerrainId, mask, cut))
            {
                return 0;
            }

            lastRequestId = cut.RequestId;
            int removed = executeCut(cut.X, cut.Y, cut.Radius);
            if (removed <= 0)
            {
                return 0;
            }

            record = new TerrainCommitRecord
            {
                Cut = cut,
                Sequence = ++sequence,
                Revision = topology.Revision,
                Checksum = mask.Checksum()
            };
            return removed;
        }

        public static bool Replay(
            int expectedTerrainId,
            TerrainMask mask,
            TerrainTopology topology,
            TerrainCommitRecord record,
            Func<int, int, int, int> executeCut,
            ref int sequence)
        {
            if (executeCut == null || topology == null || mask == null)
            {
                return false;
            }

            TerrainCutRequest cut = record.Cut;
            if (record.Sequence != sequence + 1
                || !Valid(expectedTerrainId, mask, cut)
                || topology.Revision + 1 != record.Revision)
            {
                return false;
            }

            int removed = executeCut(cut.X, cut.Y, cut.Radius);
            if (removed <= 0 || mask.Checksum() != record.Checksum)
            {
                return false;
            }

            sequence = record.Sequence;
            return true;
        }
    }
}
