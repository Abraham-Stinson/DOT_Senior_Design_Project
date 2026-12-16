
using UnityEngine;

namespace PirateGame.Gameplay.Territory
{
    public sealed class TerritorySystem : MonoBehaviour
    {
        [Header("Placement Grid")]

        [SerializeField, Min(0.1f)]
        private float gridSpacing = 0.8f;

        [SerializeField]
        private Vector2 gridOrigin = Vector2.zero;

        public float GridSpacing => gridSpacing;

        public Vector2 GridOrigin => gridOrigin;

        public bool IsRelevantSource(
            TerritorySource source)
        {
            return source != null &&
                   source.isActiveAndEnabled &&
                   source.Owner != TerritoryOwner.None &&
                   source.gameObject.scene ==
                       gameObject.scene;
        }

        public TerritoryCoverage GetCoverage(
            Vector2 position) => GetCoverage(position, null);

        internal TerritoryCoverage GetCoverage(Vector2 position, TerritorySource excluded)
        {
            bool blueCoverage = false;
            bool redCoverage = false;

            foreach (var source in
                     TerritorySource.ActiveSources)
            {
                if (source == excluded || !IsRelevantSource(source))
                    continue;

                if (!source.Contains(position))
                    continue;

                if (source.Owner == TerritoryOwner.Blue)
                    blueCoverage = true;

                if (source.Owner == TerritoryOwner.Red)
                    redCoverage = true;

                if (blueCoverage && redCoverage)
                {
                    return TerritoryCoverage.Contested;
                }
            }

            if (blueCoverage)
                return TerritoryCoverage.Blue;

            if (redCoverage)
                return TerritoryCoverage.Red;

            return TerritoryCoverage.None;
        }

        public bool CanBuildInTerritory(
            TerritoryOwner owner,
            Vector2 position)
        {
            TerritoryCoverage coverage =
                GetCoverage(position);

            if (owner == TerritoryOwner.Blue)
            {
                return coverage ==
                    TerritoryCoverage.Blue;
            }

            if (owner == TerritoryOwner.Red)
            {
                return coverage ==
                    TerritoryCoverage.Red;
            }

            return false;
        }

        public Vector2 SnapToGrid(Vector2 position)
        {
            Vector2 relative = position - gridOrigin;

            return gridOrigin + new Vector2(
                Mathf.Round(relative.x / gridSpacing)
                    * gridSpacing,

                Mathf.Round(relative.y / gridSpacing)
                    * gridSpacing
            );
        }
    }
}
