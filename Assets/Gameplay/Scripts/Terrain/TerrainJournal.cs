[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("PirateGame.UI.PlayMode.Tests")]
namespace PirateGame.Gameplay.Terrain
{
    internal static class TerrainJournal
    {
        internal static bool Valid(DestructibleTerrain field, TerrainCut cut) =>
            cut.Terrain == field.TerrainId && field.Mask.IsInside(cut.X, cut.Y) &&
            cut.Radius > 0 && cut.Radius <= 2 * TerrainMask.PixelsPerUnit;

        internal static int Commit(DestructibleTerrain field, TerrainCut cut, ref int lastRequest, ref int sequence, out TerrainCommit message)
        {
            message = default;
            if (cut.Request <= lastRequest || !Valid(field, cut)) return 0;
            lastRequest = cut.Request;
            int removed = field.ExecuteCut(cut.X, cut.Y, cut.Radius);
            if (removed == 0) return 0;
            message = new TerrainCommit { Cut = cut, Sequence = ++sequence, Revision = field.Topology.Revision, Checksum = field.Mask.Checksum() };
            return removed;
        }

        internal static bool Replay(DestructibleTerrain field, TerrainCommit message, ref int sequence)
        {
            var cut = message.Cut;
            if (message.Sequence != sequence + 1 || !Valid(field, cut) || field.Topology.Revision + 1 != message.Revision ||
                field.ExecuteCut(cut.X, cut.Y, cut.Radius) == 0 || field.Mask.Checksum() != message.Checksum) return false;
            sequence = message.Sequence;
            return true;
        }
    }
}
