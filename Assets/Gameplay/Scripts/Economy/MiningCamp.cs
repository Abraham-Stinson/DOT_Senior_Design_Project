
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
        internal const float MaximumFoundationLength = .60f;
        internal static readonly HashSet<MiningCamp> Active = new();
        internal TerritoryOwner Owner => owner;
        internal bool HasPaidGold { get; private set; }
        internal bool TutorialOperational => deposit && deposit.isActiveAndEnabled &&
            BuildingConstruction.IsComplete(this) && IsGroundedOnDeposit();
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
        private SpriteRenderer foundation;
        private Vector2 foundationContact, checkedOre;
        private int checkedTerrain, checkedComponent, checkedRevision = -1;
        private bool hasFoundationContact;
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

        internal void AttachFoundation(Sprite sprite, SpriteRenderer body)
        {
            foundation = CreateFoundation(transform, sprite, body ? body.sortingOrder - 1 : 18);
            if (body) foundation.sortingLayerID = body.sortingLayerID;
        }

        internal static SpriteRenderer CreateFoundation(Transform parent, Sprite sprite, int order)
        {
            var stem = new GameObject("Mining Camp foundation").AddComponent<SpriteRenderer>();
            stem.transform.SetParent(parent, false);
            stem.sprite = sprite;
            stem.color = new Color32(112, 77, 43, 255);
            stem.sortingOrder = order;
            stem.gameObject.SetActive(false);
            return stem;
        }

        internal static void DrawFoundation(SpriteRenderer stem, Vector2 body, Vector2 contact)
        {
            Vector2 link = body - contact;
            float length = link.magnitude;
            bool visible = length > .02f && length <= MaximumFoundationLength + .0001f;
            stem.gameObject.SetActive(visible);
            if (!visible) return;

            var angle = Quaternion.Euler(0f, 0f, Mathf.Atan2(-link.x, link.y) * Mathf.Rad2Deg);
            stem.transform.SetPositionAndRotation(contact + link * .5f, angle);
            stem.transform.localScale = new Vector3(.13f, length + .018f, 1f);
        }

        private void LateUpdate()
        {
            if (!foundation) return;
            if (!deposit || deposit.Phase != DepositPhase.Grounded)
            {
                foundation.gameObject.SetActive(false);
                checkedRevision = -1;
                return;
            }

            // The replica can resolve the same contact from the terrain and ore snapshots it has applied.
            if (checkedOre != deposit.Position || checkedTerrain != deposit.TerrainId ||
                checkedComponent != deposit.ComponentId || checkedRevision != deposit.TerrainRevision)
            {
                checkedOre = deposit.Position;
                checkedTerrain = deposit.TerrainId;
                checkedComponent = deposit.ComponentId;
                checkedRevision = deposit.TerrainRevision;
                hasFoundationContact = false;
                foreach (var terrain in terrains)
                {
                    if (!terrain || terrain.gameObject.scene != gameObject.scene || terrain.TerrainId != checkedTerrain ||
                        terrain.Topology?.Revision != checkedRevision ||
                        !deposit.TryGetPhysicalContact(terrain, checkedComponent, out var cell)) continue;
                    foundationContact = terrain.Grid.CellToWorld(new Vector2(cell.x + .5f, cell.y + 1));
                    hasFoundationContact = true;
                    break;
                }
            }

            if (hasFoundationContact) DrawFoundation(foundation, footprint.GroundAnchor, foundationContact);
            else foundation.gameObject.SetActive(false);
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

                HasPaidGold |= economy.PayMine(owner, goldPerCycle, transform.position);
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
