using UnityEngine;

namespace PirateGame.Gameplay.Terrain
{
    public enum DestructionReason : byte
    {
        None, DifferentTerrain, DifferentTerrainComponent, DifferentSurfaceLayer,
        SourceTerrainLost, WorldKillBoundary, DevelopmentTest, HealthDepleted, Sold, WaterDeath
    }

    public readonly struct BuildingDestruction
    {
        public readonly string Match;
        public readonly int BuildingId, TerrainSequence, SourceTerrainId, TerrainRevision;
        public readonly DestructionReason Reason;
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;

        internal BuildingDestruction(BuildingSnapshot final)
        {
            Match = final.Match;
            BuildingId = final.Building;
            TerrainSequence = final.TerrainSequence;
            SourceTerrainId = final.SourceTerrain;
            TerrainRevision = final.SourceRevision;
            Reason = final.Reason;
            Position = final.Position;
            Rotation = final.Rotation;
        }
    }
}
