
using System.Collections.Generic;
using UnityEngine;
using PirateGame.Gameplay.Territory;

namespace PirateGame.Gameplay.Economy
{
    public sealed class GoldDeposit : MonoBehaviour
    {
        private static readonly HashSet<GoldDeposit>
            availableDeposits = new();

        public static IReadOnlyCollection<GoldDeposit>
            ActiveDeposits => availableDeposits;

        [Header("Visual")]
        [SerializeField] private GameObject depositVisual;

        [Header("Runtime State")]
        [SerializeField] private MiningCamp occupyingCamp;
        TerritorySystem territory;
        WorldFeedback feedback;

        public Vector2 Position => transform.position;

        public bool IsOccupied => occupyingCamp != null;

        private void OnEnable()
        {
            RefreshAvailability();
        }

        private void OnDisable()
        {
            availableDeposits.Remove(this);
        }

        private void Start()
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                territory = root.GetComponentInChildren<TerritorySystem>();
                if (territory) break;
            }
            if (territory) feedback = WorldFeedback.Create(transform, 13);
        }

        private void LateUpdate()
        {
            if (!feedback) return;
            var coverage = IsOccupied ? TerritoryCoverage.None : territory.GetCoverage(Position);
            feedback.Sparkle(coverage == TerritoryCoverage.Blue || coverage == TerritoryCoverage.Red,
                coverage == TerritoryCoverage.Red ? new Color(1f, .65f, .32f) : new Color(1f, .89f, .44f));
        }

        private void OnDestroy()
        {
            availableDeposits.Remove(this);
        }

        public bool TryClaim(MiningCamp camp)
        {
            if (!isActiveAndEnabled ||
                camp == null ||
                IsOccupied)
            {
                return false;
            }

            occupyingCamp = camp;

            RefreshAvailability();

            return true;
        }

        public void Release(MiningCamp camp)
        {
            if (occupyingCamp != camp)
                return;

            occupyingCamp = null;

            RefreshAvailability();
        }

        private void RefreshAvailability()
        {
            if (isActiveAndEnabled && !IsOccupied)
                availableDeposits.Add(this);
            else
                availableDeposits.Remove(this);

            if (depositVisual != null)
                depositVisual.SetActive(!IsOccupied);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;

            Gizmos.DrawWireSphere(
                transform.position, 0.25f);
        }
    }
}
