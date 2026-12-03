
using UnityEngine;
using PirateGame.Gameplay.Buildings;


namespace PirateGame.Gameplay.Terrain
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class BuildingSupport : MonoBehaviour
    {
        [Header("Terrain References")]

        [SerializeField]
        private DestructibleTerrain sourceTerrain;

        [SerializeField]
        private DestructibleTerrain[] otherTerrains;

        [Header("Falling Configuration")]

        [SerializeField, Min(0.1f)]
        private float gravity = 9.81f;

        [SerializeField]
        private float worldKillY = -6.5f;

        [Header("Runtime State")]

        [SerializeField]
        private BuildingPhase phase;

        [SerializeField]
        private int sourceComponent;

        [SerializeField]
        private float fallSpeed;

        private BuildingActor actor;
        private int anchorX;
        private int anchorY;

        private float left;
        private float right;
        private float footOffset;


        private const float GroundTolerance = 0.003f;

        private float FootY =>
            transform.position.y - footOffset;

        public BuildingPhase Phase => phase;
        internal bool Initialized { get; private set; }

        internal void Initialize(DestructibleTerrain source, DestructibleTerrain[] others, float acceleration, float boundary)
        {
            actor = GetComponent<BuildingActor>();
            sourceTerrain = source;
            otherTerrains = others;
            gravity = acceleration;
            worldKillY = boundary;
            if (sourceTerrain == null ||
                sourceTerrain.Mask == null ||
                sourceTerrain.Topology == null)
            {
                Debug.LogError(
                    "[Building] Terrain missing.");

                enabled = false;
                return;
            }

            // Runtime buildings use the same world-space footprint
            // as placement. Legacy development actors retain sprite bounds.
            var footprint = GetComponent<BuildingFootprint>();
            if (footprint != null)
            {
                left = transform.position.x - footprint.HalfSize.x;
                right = transform.position.x + footprint.HalfSize.x;
                footOffset = footprint.HalfSize.y;
            }
            else
            {
                Bounds bounds = GetComponent<SpriteRenderer>().bounds;
                left = bounds.min.x;
                right = bounds.max.x;
                footOffset = transform.position.y - bounds.min.y;
            }

            if (!CaptureInitialSource())
            {
                Debug.LogError(
                    "[Building] Initial ground support missing.");

                enabled = false;
                return;
            }

            Initialized = true;
            sourceTerrain.TerrainChanged +=
                AfterTerrainChange;

            Debug.Log("[Building] Grounded.");
        }

        private bool CaptureInitialSource()
        {
            if (!TerrainLandingUtility.TryFindFloor(
                sourceTerrain, left, right,
                FootY, FootY - GroundTolerance,
                out var hit))
            {
                return false;
            }

            // Select the actual contact nearest the centre of the foot.
            // From then on, only its connected terrain continuation is valid.
            sourceComponent = 0;
            if (!UpdateAnchor(hit, false))
                return false;

            SetFootY(hit.WorldY);
            phase = BuildingPhase.Grounded;
            fallSpeed = 0f;
            return true;
        }

        private bool UpdateAnchor(
            TerrainLandingUtility.FloorHit hit,
            bool requireCurrentComponent)
        {
            if (hit.Terrain != sourceTerrain)
                return false;

            float center = (hit.FirstX + hit.LastX) * 0.5f;
            float nearest = float.PositiveInfinity;
            int bestX = -1;
            int bestComponent = 0;

            for (int x = hit.FirstX; x <= hit.LastX; x++)
            {
                if (!sourceTerrain.Mask.IsSolid(x, hit.Row))
                    continue;

                int component = sourceTerrain.Topology.GetComponentId(
                    x, hit.Row);
                if (component == 0 ||
                    (requireCurrentComponent && component != sourceComponent))
                    continue;

                float distance = Mathf.Abs(x - center);
                if (distance >= nearest)
                    continue;

                nearest = distance;
                bestX = x;
                bestComponent = component;
            }

            if (bestX < 0)
                return false;

            anchorX = bestX;
            anchorY = hit.Row;
            sourceComponent = bestComponent;
            return true;
        }

        private void AfterTerrainChange()
        {
            if (!isActiveAndEnabled || !Initialized ||
                phase == BuildingPhase.Destroyed)
                return;

            // Component labels are rebuilt by every terrain cut. Resolve
            // the previous anchor BEFORE accepting any new support so that
            // a building cannot silently switch to a disconnected fragment.
            sourceComponent = sourceTerrain.Topology.ResolveContinuation(
                sourceComponent, ref anchorX, ref anchorY);

            if (phase != BuildingPhase.Grounded)
                return;

            if (sourceComponent != 0 &&
                TerrainLandingUtility.TryFindFloor(
                    sourceTerrain, left, right,
                    FootY, FootY - GroundTolerance,
                    out var supportHit) &&
                UpdateAnchor(supportHit, true))
            {
                return;
            }

            phase = BuildingPhase.Falling;
            fallSpeed = 0f;
            Debug.Log("[Building] Falling.");
        }

        private void FixedUpdate() => Step(Time.fixedDeltaTime);

        internal void Step(float dt)
        {
            var scene = gameObject.scene;
            if (!BattleSessionBootstrap.AllowsSharedSimulation(scene) || BattleMatch.IsStopped(scene) ||
                BattleSessionBootstrap.IsOnlineScene(scene) && !BattleSessionBootstrap.CanSimulateGameplay(scene) ||
                phase != BuildingPhase.Falling)
                return;

            fallSpeed +=
                gravity * dt;

            float currentFoot = FootY;

            float nextFoot = Mathf.Max(
                worldKillY,
                currentFoot -
                fallSpeed * dt);

            bool found =
                TerrainLandingUtility.TryFindFloor(
                    sourceTerrain,
                    left,
                    right,
                    currentFoot,
                    nextFoot,
                    out var bestHit);

            if (otherTerrains != null)
            {
                foreach (var terrain in otherTerrains)
                {
                    if (terrain == null ||
                        !terrain.isActiveAndEnabled ||
                        terrain == sourceTerrain)
                    {
                        continue;
                    }

                    if (!TerrainLandingUtility.TryFindFloor(
                        terrain,
                        left,
                        right,
                        currentFoot,
                        nextFoot,
                        out var candidate))
                    {
                        continue;
                    }

                    if (!found ||
                        candidate.WorldY >= bestHit.WorldY)
                    {
                        bestHit = candidate;
                        found = true;
                    }
                }
            }

            if (found)
            {
                SetFootY(bestHit.WorldY);

                var reason = LandingRejection(bestHit);
                if (reason == DestructionReason.None)
                {
                    Land(bestHit);
                }
                else
                {
                    actor.TryDestroy(reason);
                }

                return;
            }

            SetFootY(nextFoot);

            if (nextFoot <= worldKillY)
            {
                actor.TryDestroy(DestructionReason.WorldKillBoundary);
            }
        }

        private DestructionReason LandingRejection(
            TerrainLandingUtility.FloorHit hit)
        {
            if (hit.Terrain != sourceTerrain)
            {
                Debug.Log("[Building] Landing rejected: Different terrain.");
                return DestructionReason.DifferentTerrain;
            }

            if (sourceComponent == 0)
            {
                Debug.Log("[Building] Landing rejected: Source component lost.");
                return DestructionReason.SourceTerrainLost;
            }

            bool matchingContact = false;
            for (int x = hit.FirstX; x <= hit.LastX; x++)
            {
                if (!sourceTerrain.Mask.IsSolid(x, hit.Row))
                    continue;

                int component = sourceTerrain.Topology.GetComponentId(
                    x, hit.Row);

                // Preserve the existing rule for a disconnected piece,
                // including a simultaneous contact with a foreign piece.
                if (component != sourceComponent)
                {
                    Debug.Log($"[Building] Landing rejected: Different component. " +
                        $"Source={sourceComponent}, Contact={component}, " +
                        $"Row={hit.Row}, X={x}");
                    return DestructionReason.DifferentTerrainComponent;
                }

                matchingContact = true;
            }

            // Deliberate gameplay rule: the same connected solid terrain
            // is valid regardless of slope, crater, or vertical layer.
            // Even a single solid contact pixel can support the building.
            return matchingContact
                ? DestructionReason.None
                : DestructionReason.SourceTerrainLost;
        }

        private void Land(TerrainLandingUtility.FloorHit hit)
        {
            if (!UpdateAnchor(hit, true))
            {
                actor.TryDestroy(DestructionReason.SourceTerrainLost);
                return;
            }

            phase = BuildingPhase.Grounded;
            fallSpeed = 0f;

            Debug.Log($"[Building] Landed safely. " +
                $"Terrain={sourceTerrain.TerrainId}, " +
                $"Component={sourceComponent}, Row={hit.Row}, " +
                $"Rule=ConnectedTerrain");
        }

        private void SetFootY(float y)
        {
            Vector3 position = transform.position;

            position.y = y + footOffset;

            transform.position = position;
        }

        internal void StopForDestruction()
        {
            phase = BuildingPhase.Destroyed;
            fallSpeed = 0f;
            Unsubscribe();
            enabled = false;
        }

        private void OnDestroy() => Unsubscribe();

        private void Unsubscribe()
        {
            if (sourceTerrain == null)
                return;

            sourceTerrain.TerrainChanged -=
                AfterTerrainChange;
        }
    }
}
