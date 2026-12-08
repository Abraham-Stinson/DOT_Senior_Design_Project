
using System.Collections.Generic;
using UnityEngine;
using PirateGame.Gameplay.Terrain;
using PirateGame.Gameplay.Buildings;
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
        [SerializeField, Min(1)] private int depositId;

        [Header("Runtime State")]
        [SerializeField] private MiningCamp occupyingCamp;
        TerritorySystem territory;
        WorldFeedback feedback;
        TerrainDepositContact contact;
        Vector3 campOffset;
        Quaternion campRotation;
        BuildingSupport campSupport;
        int replicaCampId;
        BattleDepositView pending, sent;
        uint presented;

        public Vector2 Position => transform.position;
        public int DepositId => depositId;
        public Vector3 InitialPosition { get; private set; }
        public Quaternion InitialRotation { get; private set; }
        public DepositPhase Phase => contact ? contact.Phase : DepositPhase.Grounded;
        public int TerrainId => contact ? contact.TerrainId : 0;
        public int ComponentId => contact ? contact.ComponentId : 0;
        public int InitialTerrainId => contact ? contact.InitialTerrainId : 0;
        public int InitialComponentId => contact ? contact.InitialComponentId : 0;
        public bool IsAvailable => isActiveAndEnabled && Phase == DepositPhase.Grounded && !IsOccupied;
        internal int TerrainRevision => contact ? contact.TerrainRevision : 0;
        internal float SupportWidth => contact.FootWidth;
        internal bool HasCurrentSupport(DestructibleTerrain terrain) => IsAvailable && contact &&
            terrain && terrain.isActiveAndEnabled && terrain.Topology != null &&
            TerrainId == terrain.TerrainId && ComponentId > 0 && TerrainRevision == terrain.Topology.Revision;

        internal bool TryGetPhysicalContact(DestructibleTerrain terrain, int component, out Vector2Int cell)
        {
            cell = default;
            return contact && contact.TryGetPhysicalContact(terrain, component, out cell);
        }

        public bool IsOccupied => occupyingCamp != null || replicaCampId != 0;

        private void Awake()
        {
            InitialPosition = transform.position;
            InitialRotation = transform.rotation;
            contact = GetComponent<TerrainDepositContact>();
        }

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
            var coverage = IsAvailable ? territory.GetCoverage(Position) : TerritoryCoverage.None;
            feedback.Sparkle(coverage == TerritoryCoverage.Blue || coverage == TerritoryCoverage.Red,
                coverage == TerritoryCoverage.Red ? new Color(1f, .65f, .32f) : new Color(1f, .89f, .44f));
        }

        private void OnDestroy()
        {
            availableDeposits.Remove(this);
        }

        public bool TryClaim(MiningCamp camp)
        {
            if (!IsAvailable || !camp || camp.gameObject.scene != gameObject.scene ||
                !BattleSessionBootstrap.AllowsLocalMutation(gameObject.scene) || BattleMatch.IsStopped(gameObject.scene))
            {
                return false;
            }

            occupyingCamp = camp;
            campOffset = camp.transform.InverseTransformPoint(transform.position);
            campRotation = Quaternion.Inverse(camp.transform.rotation) * transform.rotation;
            campSupport = camp.GetComponent<BuildingSupport>();

            RefreshAvailability();

            return true;
        }

        public void Release(MiningCamp camp)
        {
            if (occupyingCamp != camp)
                return;

            FollowCamp();
            occupyingCamp = null;
            campSupport = null;
            if (contact && !BattleMatch.IsStopped(gameObject.scene)) contact.RecheckSupport();
            RefreshAvailability();
        }

        internal void FollowCamp()
        {
            if (!occupyingCamp || !contact) return;
            Transform root = occupyingCamp.transform;
            contact.Follow(root.TransformPoint(campOffset), root.rotation * campRotation, campSupport);
        }

        internal bool IsClaimedBy(MiningCamp camp) => occupyingCamp == camp;

        internal Vector3 CampOffset => campOffset;
        internal void SetCampOffset(Vector3 offset) => campOffset = offset;

        internal bool TryReadSnapshot(int terrainSequence, out BattleDepositView view)
        {
            FollowCamp();
            view = new BattleDepositView
            {
                Deposit = depositId, TerrainSequence = terrainSequence,
                Position = Position, Angle = Mathf.DeltaAngle(0f, transform.eulerAngles.z),
                Phase = Phase, TerrainId = TerrainId, ComponentId = ComponentId,
                TerrainRevision = contact ? contact.TerrainRevision : 0,
                Camp = occupyingCamp && occupyingCamp.TryGetComponent<BuildingActor>(out var actor) ? actor.BuildingId : 0
            };
            if (sent.Sequence > 0 && view.Position.Equals(sent.Position) && view.Angle == sent.Angle &&
                view.Phase == sent.Phase && view.TerrainId == sent.TerrainId && view.ComponentId == sent.ComponentId &&
                view.TerrainRevision == sent.TerrainRevision && view.Camp == sent.Camp)
                return false;
            view.Sequence = sent.Sequence + 1;
            sent = view;
            return true;
        }

        internal void OfferReplica(BattleDepositView view)
        {
            if (view.Deposit == depositId && view.Sequence > pending.Sequence &&
                view.TerrainSequence >= pending.TerrainSequence && view.Phase <= DepositPhase.Unavailable &&
                pending.Phase != DepositPhase.Unavailable)
                pending = view;
        }

        internal void PresentReplica(int terrainSequence)
        {
            if (!contact || pending.Sequence <= presented || pending.TerrainSequence > terrainSequence) return;
            presented = pending.Sequence;
            replicaCampId = pending.Camp;
            contact.PresentReplica(pending);
            RefreshAvailability();
        }

        internal void RefreshAvailability()
        {
            if (IsAvailable)
                availableDeposits.Add(this);
            else
                availableDeposits.Remove(this);

            if (depositVisual != null)
                depositVisual.SetActive(!IsOccupied && Phase is not (DepositPhase.Pending or DepositPhase.Unavailable));
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;

            Gizmos.DrawWireSphere(
                transform.position, 0.25f);
        }
    }
}
