using System;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using Game.Core;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// Server-authoritative terrain support & falling simulation for grounded structures.
    /// Steps vertical motion in FishNet TimeManager.OnTick, replicates phase & Y pose via SyncVars,
    /// and collapses undermined structures through <see cref="StructureBase.CollapseAndDespawnServer"/>.
    /// </summary>
    public sealed class StructureSupportController : NetworkBehaviour
    {
        private const float GroundTolerance = 0.08f;

        [SerializeField, Min(0.1f)] private float _gravity = 9.81f;
        [SerializeField] private float _worldKillY = -6.5f;

        private readonly SyncVar<BuildingPhase> _phase = new();
        private readonly SyncVar<float> _syncedPosY = new(new SyncTypeSettings(0.03f));
        private readonly SyncVar<bool> _supportTracked = new();

        private StructureBase _structure;
        private MatchContext _context;
        private DestructibleTerrain _sourceTerrain;
        private TerrainSurfaceLayer.SurfaceColumn[] _sourceColumns;
        private float _leftWorldX;
        private float _rightWorldX;
        private float _footOffset;
        private float _fallSpeed;
        private int _sourceComponent;
        private int _anchorX;
        private int _anchorY;
        private bool _subscribedToTerrain;
        private bool _subscribedToTick;

        public static Func<DestructibleTerrain> TestServerTerrainResolver;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTestHooks()
        {
            TestServerTerrainResolver = null;
        }

        public BuildingPhase Phase => _phase.Value;
        public bool IsSupportTracked => _supportTracked.Value;
        public DestructionReason LastCollapseReason { get; private set; } = DestructionReason.None;

        public override void OnStartServer()
        {
            base.OnStartServer();
            SubscribeServerTick();
        }

        public override void OnStopServer()
        {
            UnsubscribeServerTick();
            UnsubscribeTerrainChanged();
            base.OnStopServer();
        }

        private void OnDestroy()
        {
            UnsubscribeServerTick();
            UnsubscribeTerrainChanged();
        }

        public void InitializeSupportServer(
            StructureBase structure,
            MatchContext context,
            bool requiresGroundSupport,
            Vector2 footprintSize)
        {
            if (!IsServerInitialized || structure == null)
            {
                return;
            }

            UnsubscribeTerrainChanged();
            _structure = structure;
            _context = context;
            LastCollapseReason = DestructionReason.None;
            _fallSpeed = 0f;
            _sourceTerrain = null;
            _sourceColumns = null;
            _sourceComponent = 0;

            _footOffset = Mathf.Max(0.1f, footprintSize.y * 0.5f);
            float halfW = Mathf.Max(0.1f, footprintSize.x * 0.5f);
            _leftWorldX = transform.position.x - halfW;
            _rightWorldX = transform.position.x + halfW;

            _phase.Value = BuildingPhase.Grounded;
            _syncedPosY.Value = transform.position.y;
            _supportTracked.Value = false;

            if (!requiresGroundSupport || structure.Category == StructureCategory.Core)
            {
                return;
            }

            if (!TryCaptureInitialSupport())
            {
                return;
            }

            _supportTracked.Value = true;
            SubscribeTerrainChanged();
            SubscribeServerTick();
        }

        private float FootY => transform.position.y - _footOffset;

        private DestructibleTerrain ResolveInitialTerrain(out TerrainLandingUtility.FloorHit bestHit)
        {
            bestHit = default;
            float currentFoot = FootY;

            if (TestServerTerrainResolver != null)
            {
                DestructibleTerrain forced = TestServerTerrainResolver.Invoke();
                if (forced != null && forced.isActiveAndEnabled)
                {
                    forced.EnsureInitialized();
                    if (TerrainLandingUtility.TryFindFloor(
                        forced.TerrainId,
                        forced.Mask,
                        forced.transform.position,
                        _leftWorldX,
                        _rightWorldX,
                        currentFoot,
                        currentFoot - GroundTolerance,
                        out bestHit))
                    {
                        return forced;
                    }
                }
                return null;
            }

            DestructibleTerrain bestTerrain = null;
            var terrains = DestructibleTerrain.ActiveTerrains;
            for (int i = 0; i < terrains.Count; i++)
            {
                DestructibleTerrain candidate = terrains[i];
                if (candidate == null || !candidate.isActiveAndEnabled)
                {
                    continue;
                }

                candidate.EnsureInitialized();
                if (!TerrainLandingUtility.TryFindFloor(
                    candidate.TerrainId,
                    candidate.Mask,
                    candidate.transform.position,
                    _leftWorldX,
                    _rightWorldX,
                    currentFoot,
                    currentFoot - GroundTolerance,
                    out TerrainLandingUtility.FloorHit hit))
                {
                    continue;
                }

                if (bestTerrain == null || hit.WorldY > bestHit.WorldY)
                {
                    bestTerrain = candidate;
                    bestHit = hit;
                }
            }

            return bestTerrain;
        }

        private bool TryCaptureInitialSupport()
        {
            DestructibleTerrain matched = ResolveInitialTerrain(out TerrainLandingUtility.FloorHit hit);
            if (matched == null || matched.Mask == null || matched.Topology == null)
            {
                return false;
            }

            _sourceTerrain = matched;
            _sourceColumns = new TerrainSurfaceLayer.SurfaceColumn[_sourceTerrain.Mask.Width];

            float center = (hit.FirstX + hit.LastX) * 0.5f;
            float nearest = float.MaxValue;
            _sourceComponent = 0;

            for (int x = hit.FirstX; x <= hit.LastX; x++)
            {
                int component = _sourceTerrain.Topology.GetComponentId(x, hit.Row);
                if (component == 0)
                {
                    continue;
                }

                float dist = Mathf.Abs(x - center);
                if (dist >= nearest)
                {
                    continue;
                }

                nearest = dist;
                _anchorX = x;
                _anchorY = hit.Row;
                _sourceComponent = component;
            }

            if (_sourceComponent == 0)
            {
                _sourceTerrain = null;
                _sourceColumns = null;
                return false;
            }

            for (int x = hit.FirstX; x <= hit.LastX; x++)
            {
                if (_sourceTerrain.Topology.GetComponentId(x, hit.Row) != _sourceComponent)
                {
                    continue;
                }

                TerrainSurfaceLayer.TryCapture(_sourceTerrain.Mask, x, hit.Row, 1, out _sourceColumns[x]);
            }

            SetFootYServer(hit.WorldY);
            return true;
        }

        private void HandleTerrainChangedServer()
        {
            if (!IsServerInitialized
                || !_supportTracked.Value
                || _phase.Value == BuildingPhase.Destroyed
                || _structure == null
                || !_structure.IsAlive
                || _sourceTerrain == null
                || _sourceTerrain.Mask == null
                || _sourceTerrain.Topology == null)
            {
                return;
            }

            if (_phase.Value == BuildingPhase.Grounded)
            {
                bool supported = TerrainLandingUtility.TryFindFloor(
                    _sourceTerrain.TerrainId,
                    _sourceTerrain.Mask,
                    _sourceTerrain.transform.position,
                    _leftWorldX,
                    _rightWorldX,
                    FootY,
                    FootY - GroundTolerance,
                    out TerrainLandingUtility.FloorHit supportHit);

                if (supported && TryUpdateAnchor(supportHit, requireCurrentComponent: false))
                {
                    BuildingSupportRules.NarrowGroundedColumns(_sourceTerrain.Mask, _sourceColumns);
                    return;
                }

                _phase.Value = BuildingPhase.Falling;
                _fallSpeed = 0f;
                _structure.ForceUndockDockedAirshipServer();
                _structure.SetWeaponControlActiveServer(false);
            }

            _sourceComponent = _sourceTerrain.Topology.ResolveContinuation(_sourceComponent, ref _anchorX, ref _anchorY);
        }

        private void HandleServerTick()
        {
            if (!IsServerInitialized
                || !_supportTracked.Value
                || _phase.Value != BuildingPhase.Falling
                || _structure == null
                || !_structure.IsAlive
                || _sourceTerrain == null)
            {
                return;
            }

            if (_context != null && _context.CanPilotAirships != null && !_context.CanPilotAirships())
            {
                return;
            }

            float dt = TimeManager != null ? (float)TimeManager.TickDelta : (1f / 30f);
            _fallSpeed += _gravity * dt;

            float currentFoot = FootY;
            float nextFoot = Mathf.Max(_worldKillY, currentFoot - _fallSpeed * dt);

            bool found = TerrainLandingUtility.TryFindFloor(
                _sourceTerrain.TerrainId,
                _sourceTerrain.Mask,
                _sourceTerrain.transform.position,
                _leftWorldX,
                _rightWorldX,
                currentFoot,
                nextFoot,
                out TerrainLandingUtility.FloorHit bestHit);

            if (TestServerTerrainResolver == null)
            {
                var terrains = DestructibleTerrain.ActiveTerrains;
                for (int i = 0; i < terrains.Count; i++)
                {
                    DestructibleTerrain candidate = terrains[i];
                    if (candidate == null || !candidate.isActiveAndEnabled || candidate == _sourceTerrain || candidate.Mask == null)
                    {
                        continue;
                    }

                    if (!TerrainLandingUtility.TryFindFloor(
                        candidate.TerrainId,
                        candidate.Mask,
                        candidate.transform.position,
                        _leftWorldX,
                        _rightWorldX,
                        currentFoot,
                        nextFoot,
                        out TerrainLandingUtility.FloorHit otherHit))
                    {
                        continue;
                    }

                    if (!found || otherHit.WorldY >= bestHit.WorldY)
                    {
                        bestHit = otherHit;
                        found = true;
                    }
                }
            }

            if (found)
            {
                SetFootYServer(bestHit.WorldY);

                DestructionReason rejection = BuildingSupportRules.EvaluateLandingRejection(
                    bestHit.TerrainId,
                    _sourceTerrain.TerrainId,
                    _sourceComponent,
                    _sourceTerrain.Mask,
                    _sourceTerrain.Topology,
                    _sourceColumns,
                    bestHit.Row,
                    bestHit.FirstX,
                    bestHit.LastX);

                if (rejection == DestructionReason.None && TryUpdateAnchor(bestHit, requireCurrentComponent: true))
                {
                    _phase.Value = BuildingPhase.Grounded;
                    _fallSpeed = 0f;
                    BuildingSupportRules.NarrowGroundedColumns(_sourceTerrain.Mask, _sourceColumns);
                }
                else
                {
                    TriggerCollapseServer(rejection != DestructionReason.None ? rejection : DestructionReason.SourceTerrainLost);
                }

                return;
            }

            SetFootYServer(nextFoot);
            if (nextFoot <= _worldKillY)
            {
                TriggerCollapseServer(DestructionReason.WorldKillBoundary);
            }
        }

        private bool TryUpdateAnchor(TerrainLandingUtility.FloorHit hit, bool requireCurrentComponent)
        {
            if (hit.TerrainId != _sourceTerrain.TerrainId)
            {
                return false;
            }

            float center = (hit.FirstX + hit.LastX) * 0.5f;
            float nearest = float.MaxValue;
            int bestX = -1;
            int bestComponent = 0;

            for (int x = hit.FirstX; x <= hit.LastX; x++)
            {
                if (!_sourceTerrain.Mask.IsSolid(x, hit.Row))
                {
                    continue;
                }

                if (!TerrainSurfaceLayer.IsSameLayer(_sourceTerrain.Mask, _sourceColumns[x], x, hit.Row))
                {
                    continue;
                }

                int component = _sourceTerrain.Topology.GetComponentId(x, hit.Row);
                if (component == 0)
                {
                    continue;
                }

                if (requireCurrentComponent && component != _sourceComponent)
                {
                    continue;
                }

                float dist = Mathf.Abs(x - center);
                if (dist >= nearest)
                {
                    continue;
                }

                nearest = dist;
                bestX = x;
                bestComponent = component;
            }

            if (bestX < 0)
            {
                return false;
            }

            _anchorX = bestX;
            _anchorY = hit.Row;
            _sourceComponent = bestComponent;
            return true;
        }

        private void SetFootYServer(float footY)
        {
            Vector3 pos = transform.position;
            pos.y = footY + _footOffset;
            transform.position = pos;
            _syncedPosY.Value = pos.y;
        }

        private void TriggerCollapseServer(DestructionReason reason)
        {
            LastCollapseReason = reason;
            _phase.Value = BuildingPhase.Destroyed;
            _supportTracked.Value = false;
            UnsubscribeTerrainChanged();
            _structure?.CollapseAndDespawnServer(reason);
        }

        private void Update()
        {
            if (IsServerInitialized || !IsClientInitialized || !_supportTracked.Value || _phase.Value == BuildingPhase.Destroyed)
            {
                return;
            }

            Vector3 pos = transform.position;
            if (_phase.Value == BuildingPhase.Falling)
            {
                pos.y = Mathf.Lerp(pos.y, _syncedPosY.Value, 1f - Mathf.Exp(-24f * Time.deltaTime));
            }
            else
            {
                pos.y = _syncedPosY.Value;
            }

            transform.position = pos;
        }

        private void SubscribeServerTick()
        {
            if (_subscribedToTick || TimeManager == null)
            {
                return;
            }

            TimeManager.OnTick += HandleServerTick;
            _subscribedToTick = true;
        }

        private void UnsubscribeServerTick()
        {
            if (!_subscribedToTick || TimeManager == null)
            {
                _subscribedToTick = false;
                return;
            }

            TimeManager.OnTick -= HandleServerTick;
            _subscribedToTick = false;
        }

        private void SubscribeTerrainChanged()
        {
            if (_subscribedToTerrain || _sourceTerrain == null)
            {
                return;
            }

            _sourceTerrain.TerrainChanged += HandleTerrainChangedServer;
            _subscribedToTerrain = true;
        }

        private void UnsubscribeTerrainChanged()
        {
            if (!_subscribedToTerrain || _sourceTerrain == null)
            {
                _subscribedToTerrain = false;
                return;
            }

            _sourceTerrain.TerrainChanged -= HandleTerrainChangedServer;
            _subscribedToTerrain = false;
        }
    }
}
