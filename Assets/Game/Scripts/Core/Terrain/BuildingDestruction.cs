using UnityEngine;

namespace Game.Core
{
    public enum BuildingPhase : byte
    {
        Grounded = 0,
        Falling = 1,
        Destroyed = 2
    }

    public enum DestructionReason : byte
    {
        None = 0,
        DifferentTerrain = 1,
        DifferentTerrainComponent = 2,
        DifferentSurfaceLayer = 3,
        SourceTerrainLost = 4,
        WorldKillBoundary = 5
    }

    public readonly struct BuildingCollapseResult
    {
        public readonly int StructureId;
        public readonly DestructionReason Reason;
        public readonly Vector3 Position;
        public readonly int TerrainSequence;
        public readonly int SourceTerrainId;
        public readonly int TerrainRevision;

        public BuildingCollapseResult(
            int structureId,
            DestructionReason reason,
            Vector3 position,
            int terrainSequence,
            int sourceTerrainId,
            int terrainRevision)
        {
            StructureId = structureId;
            Reason = reason;
            Position = position;
            TerrainSequence = terrainSequence;
            SourceTerrainId = sourceTerrainId;
            TerrainRevision = terrainRevision;
        }
    }
}
