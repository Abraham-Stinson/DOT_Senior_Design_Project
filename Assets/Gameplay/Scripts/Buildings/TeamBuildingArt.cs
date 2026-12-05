using PirateGame.Gameplay.Territory;
using UnityEngine;

namespace PirateGame.Gameplay.Buildings
{
    public sealed class TeamBuildingArt : MonoBehaviour
    {
        [System.Serializable]
        private struct TeamPart
        {
            public SpriteRenderer renderer;
            public Sprite blue, red;
            public Sprite For(TerritoryOwner team) => team == TerritoryOwner.Red ? red : blue;
        }

        [SerializeField] private TeamPart[] parts;
        [SerializeField] private Sprite blueIcon, redIcon;

        private void OnEnable()
        {
            if (TryGetComponent<TerritorySource>(out var source)) ApplyTeam(source.Owner);
            else if (TryGetComponent<BuildingFootprint>(out var footprint)) ApplyTeam(footprint.Owner);
        }

        internal void ApplyTeam(TerritoryOwner team)
        {
            foreach (var part in parts) part.renderer.sprite = part.For(team);
        }

        internal Sprite CarrySprite(SpriteRenderer renderer, TerritoryOwner team)
        {
            foreach (var part in parts)
                if (part.renderer == renderer) return part.For(team);
            return renderer.sprite;
        }

        public Sprite IconFor(TerritoryOwner team) => team == TerritoryOwner.Red ? redIcon : blueIcon;
    }
}
