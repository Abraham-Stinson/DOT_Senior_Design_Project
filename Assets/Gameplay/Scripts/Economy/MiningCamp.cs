
using UnityEngine;
using System.Collections.Generic;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Territory;
using PirateGame.Gameplay.Terrain;

namespace PirateGame.Gameplay.Economy
{
    [RequireComponent(typeof(BuildingFootprint))]
    public sealed class MiningCamp : MonoBehaviour
    {
        internal static readonly HashSet<MiningCamp> Active = new();
        internal TerritoryOwner Owner => owner;
        internal float GoldPerSecond => isProducing ? goldPerCycle / Mathf.Max(.1f, productionInterval) : 0;
        public string ProductionDescription => $"{goldPerCycle} gold / {productionInterval:0.##} s";

        [Header("Production")]

        [SerializeField, Min(1)]
        private int goldPerCycle = 5;

        [SerializeField, Min(0.1f)]
        private float productionInterval = 5f;

        [Header("Runtime State")]

        [SerializeField]
        private GoldDeposit deposit;

        [SerializeField]
        private TerritoryOwner owner;

        [SerializeField]
        private bool isProducing;

        [SerializeField]
        private float productionTimer;

        private BuildingFootprint footprint;
        private GoldEconomy economy;
        private DestructibleTerrain[] terrains;
        private BuildingSupport support;
        internal GoldDeposit Deposit => deposit;

        private void OnEnable()
        {
            if (!BattleSessionBootstrap.CanInitializeGameplay(gameObject.scene))
                return;

            footprint = GetComponent<BuildingFootprint>();
            support = GetComponent<BuildingSupport>();

            owner = footprint.Owner;

            foreach (var system in
                     FindObjectsByType<GoldEconomy>(
                         FindObjectsSortMode.None))
            {
                if (system.gameObject.scene ==
                    gameObject.scene)
                {
                    economy = system;
                    break;
                }
            }

            terrains =
                FindObjectsByType<DestructibleTerrain>(
                    FindObjectsSortMode.None);

            if (!deposit && !BattleSessionBootstrap.IsReplica(gameObject.scene)) FindDeposit();
            Active.Add(this);
        }

        private void FindDeposit()
        {
            GoldDeposit candidate = null;

            float bestDistance =
                float.PositiveInfinity;

            Vector2 footPosition = footprint.GroundAnchor;

            foreach (var source in
                     GoldDeposit.ActiveDeposits)
            {
                if (source == null ||
                    source.IsOccupied ||
                    source.gameObject.scene !=
                        gameObject.scene)
                {
                    continue;
                }

                Vector2 delta =
                    source.Position - footPosition;

                if (Mathf.Abs(delta.x) > 0.05f ||
                    Mathf.Abs(delta.y) > 0.5f)
                {
                    continue;
                }

                float distance = delta.sqrMagnitude;

                if (distance >= bestDistance)
                    continue;

                candidate = source;
                bestDistance = distance;
            }

            if (candidate) BindDeposit(candidate, false);
        }

        internal bool BindDeposit(GoldDeposit source, bool replica)
        {
            if (!source || (!replica && !source.TryClaim(this))) return false;
            deposit = source;
            return true;
        }

        private void Update()
        {
            isProducing =
                BattleSessionBootstrap.CanSimulateGameplay(gameObject.scene) &&
                BuildingConstruction.IsComplete(this) &&
                economy != null &&
                deposit != null &&
                deposit.isActiveAndEnabled &&
                (owner == TerritoryOwner.Blue ||
                 owner == TerritoryOwner.Red) &&
                IsGroundedOnDeposit();

            if (!isProducing)
            {
                productionTimer = 0f;
                return;
            }

            productionTimer += Time.deltaTime;

            float interval =
                Mathf.Max(0.1f, productionInterval);

            while (productionTimer >= interval)
            {
                productionTimer -= interval;

                economy.PayMine(owner, goldPerCycle, transform.position);
            }
        }

        private bool IsGroundedOnDeposit()
        {
            if (footprint == null || terrains == null)
                return false;

            if (support && support.UsesGroundPose)
                return support.Phase == BuildingPhase.Grounded && deposit.IsClaimedBy(this);

            float x = transform.position.x;

            float footY =
                transform.position.y -
                footprint.HalfSize.y;

            if (Mathf.Abs(x - deposit.Position.x) > 0.05f ||
                Mathf.Abs(footY - deposit.Position.y) > 0.05f)
            {
                return false;
            }

            foreach (var terrain in terrains)
            {
                if (terrain == null ||
                    !terrain.isActiveAndEnabled ||
                    terrain.Mask == null ||
                    terrain.gameObject.scene !=
                        gameObject.scene)
                {
                    continue;
                }

                if (TerrainLandingUtility.TryFindFloor(
                    terrain,
                    x - footprint.HalfSize.x,
                    x + footprint.HalfSize.x,
                    footY + 0.01f,
                    footY - 0.01f,
                    out var hit))
                {
                    if (Mathf.Abs(hit.WorldY - footY)
                        <= 0.01f)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void OnDisable()
        {
            Active.Remove(this);
            if (deposit != null && !BattleSessionBootstrap.IsReplica(gameObject.scene))
                deposit.Release(this);

            deposit = null;
            isProducing = false;
            productionTimer = 0f;
        }
    }
}
