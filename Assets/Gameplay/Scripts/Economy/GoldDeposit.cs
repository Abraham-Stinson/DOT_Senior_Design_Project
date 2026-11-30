
using System.Collections.Generic;
using UnityEngine;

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
