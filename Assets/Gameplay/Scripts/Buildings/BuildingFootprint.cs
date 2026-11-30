
using System.Collections.Generic;
using UnityEngine;
using PirateGame.Gameplay.Territory;

namespace PirateGame.Gameplay.Buildings
{
    public sealed class BuildingFootprint : MonoBehaviour
    {
        private static readonly HashSet<BuildingFootprint>
            activeBuildings = new();

        public static IReadOnlyCollection<BuildingFootprint>
            ActiveBuildings => activeBuildings;

        [SerializeField]
        private TerritoryOwner owner;

        [SerializeField]
        private Vector2 halfSize =
            new Vector2(0.3f, 0.3f);

        public TerritoryOwner Owner => owner;
        public Vector2 HalfSize => halfSize;
        public Vector2 Center => transform.position;

        private void OnEnable()
        {
            activeBuildings.Add(this);
        }

        private void OnDisable()
        {
            activeBuildings.Remove(this);
        }

        private void OnDestroy()
        {
            activeBuildings.Remove(this);
        }

        public void Configure(
            TerritoryOwner newOwner,
            Vector2 newHalfSize)
        {
            owner = newOwner;
            halfSize = newHalfSize;
        }

        public bool Overlaps(
            Vector2 position,
            Vector2 size)
        {
            Vector2 delta = position - Center;

            return Mathf.Abs(delta.x)
                    < halfSize.x + size.x
                && Mathf.Abs(delta.y)
                    < halfSize.y + size.y;
        }
    }
}
