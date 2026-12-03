
using System.Collections.Generic;
using UnityEngine;

namespace PirateGame.Gameplay.Territory
{
    public sealed class TerritorySource : MonoBehaviour
    {
        private static readonly HashSet<TerritorySource>
            activeSources = new();

        public static IReadOnlyCollection<TerritorySource>
            ActiveSources => activeSources;

        [Header("Territory Settings")]

        [SerializeField]
        private TerritoryOwner owner = TerritoryOwner.Blue;

        [SerializeField, Min(0f)]
        private float radius = 2.75f;

        public TerritoryOwner Owner => owner;

        public float Radius => radius;

        public Vector2 Center => transform.position;

        private void OnEnable()
        {
            activeSources.Add(this);
        }

        private void OnDisable()
        {
            activeSources.Remove(this);
        }

        private void OnDestroy()
        {
            activeSources.Remove(this);
        }

        public void Configure(
            TerritoryOwner newOwner,
            float newRadius)
        {
            owner = newOwner;
            radius = Mathf.Max(0f, newRadius);
        }

        public bool Contains(Vector2 point)
        {
            if (!isActiveAndEnabled ||
                owner == TerritoryOwner.None || radius <= 0f)
            {
                return false;
            }

            return (point - Center).sqrMagnitude
                <= radius * radius;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color =
                owner == TerritoryOwner.Blue
                    ? Color.cyan
                    : owner == TerritoryOwner.Red
                        ? Color.red
                        : Color.gray;

            Gizmos.DrawWireSphere(
                transform.position,
                radius);
        }
    }
}
