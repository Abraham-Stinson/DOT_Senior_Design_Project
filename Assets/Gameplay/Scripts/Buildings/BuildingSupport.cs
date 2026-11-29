
using UnityEngine;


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

        private readonly TerrainSurfaceLayer.SurfaceColumn[]
            sourceColumns =
                new TerrainSurfaceLayer.SurfaceColumn[
                    TerrainMask.Width];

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

            Bounds bounds =
                GetComponent<SpriteRenderer>().bounds;

            left = bounds.min.x;
            right = bounds.max.x;

            footOffset =
                transform.position.y - bounds.min.y;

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
                sourceTerrain,
                left,
                right,
                FootY,
                FootY - GroundTolerance,
                out var hit))
            {
                return false;
            }

            float center =
                (hit.FirstX + hit.LastX) * 0.5f;

            float nearest = float.MaxValue;

            sourceComponent = 0;

            for (int x = hit.FirstX; x <= hit.LastX; x++)
            {
                int component =
                    sourceTerrain.Topology.GetComponentId(
                        x, hit.Row);

                if (component == 0)
                    continue;

                float distance =
                    Mathf.Abs(x - center);

                if (distance >= nearest)
                    continue;

                nearest = distance;

                anchorX = x;
                anchorY = hit.Row;
                sourceComponent = component;
            }

            if (sourceComponent == 0)
                return false;

            for (int x = hit.FirstX; x <= hit.LastX; x++)
            {
                if (sourceTerrain.Topology.GetComponentId(
                    x, hit.Row) != sourceComponent)
                {
                    continue;
                }

                TerrainSurfaceLayer.TryCapture(
                    sourceTerrain.Mask,
                    x,
                    hit.Row,
                    1,
                    out sourceColumns[x]);
            }

            SetFootY(hit.WorldY);

            return true;
        }

        private void RefreshGroundedLayers()
        {
            if (phase != BuildingPhase.Grounded)
                return;

            int narrowedColumns = 0;

            for (int x = 0;
                 x < sourceColumns.Length;
                 x++)
            {
                var previous = sourceColumns[x];

                if (!previous.IsValid)
                    continue;

                int probeCount =
                    previous.TopY -
                    previous.BottomY + 1;

                bool captured =
                    TerrainSurfaceLayer.TryCapture(
                        sourceTerrain.Mask,
                        x,
                        previous.TopY,
                        probeCount,
                        out var current);

                if (!captured)
                {
                    sourceColumns[x] = default;
                    continue;
                }

                // Never expand the permitted layer.
                int bottom = Mathf.Max(
                    previous.BottomY,
                    current.BottomY);

                int top = Mathf.Min(
                    previous.TopY,
                    current.TopY);

                if (bottom > top)
                {
                    sourceColumns[x] = default;
                    continue;
                }

                if (bottom > previous.BottomY)
                {
                    narrowedColumns++;
                }

                sourceColumns[x] =
                    new TerrainSurfaceLayer.SurfaceColumn(
                        x,
                        bottom,
                        top);
            }

            if (narrowedColumns > 0)
            {
                Debug.Log(
                    $"[Building] Source layer narrowed. " +
                    $"Columns: {narrowedColumns}");
            }
        }

        private bool UpdateAnchor(
            TerrainLandingUtility.FloorHit hit,
            bool requireCurrentComponent)
        {
            if (hit.Terrain != sourceTerrain)
                return false;

            float center =
                (hit.FirstX + hit.LastX) * 0.5f;

            float nearest = float.MaxValue;

            int bestX = -1;
            int bestComponent = 0;

            for (int x = hit.FirstX; x <= hit.LastX; x++)
            {
                if (!sourceTerrain.Mask.IsSolid(
                    x, hit.Row))
                {
                    continue;
                }

                if (!TerrainSurfaceLayer.IsSameLayer(
                    sourceTerrain.Mask,
                    sourceColumns[x],
                    x,
                    hit.Row))
                {
                    continue;
                }

                int component =
                    sourceTerrain.Topology.GetComponentId(
                        x, hit.Row);

                if (component == 0)
                    continue;

                if (requireCurrentComponent &&
                    component != sourceComponent)
                {
                    continue;
                }

                float distance =
                    Mathf.Abs(x - center);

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
            if (!isActiveAndEnabled || phase == BuildingPhase.Destroyed)
                return;

            if (phase == BuildingPhase.Grounded)
            {
                bool supported =
                    TerrainLandingUtility.TryFindFloor(
                        sourceTerrain,
                        left,
                        right,
                        FootY,
                        FootY - GroundTolerance,
                        out var supportHit);

                if (supported &&
                    UpdateAnchor(supportHit, false))
                {
                    // The building is still grounded.
                    // Detect newly formed cavities.
                    RefreshGroundedLayers();

                    return;
                }

                // Ground support was lost.
                // Preserve the last valid layer.
                phase = BuildingPhase.Falling;
                fallSpeed = 0f;

                Debug.Log("[Building] Falling.");
            }

            sourceComponent =
                sourceTerrain.Topology.ResolveContinuation(
                    sourceComponent,
                    ref anchorX,
                    ref anchorY);
        }

        private void FixedUpdate() => Step(Time.fixedDeltaTime);

        internal void Step(float dt)
        {
            if (phase != BuildingPhase.Falling)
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
                Debug.Log(
                    "[Building] Landing rejected: " +
                    "Different terrain.");

                return DestructionReason.DifferentTerrain;
            }

            if (sourceComponent == 0)
            {
                Debug.Log(
                    "[Building] Landing rejected: " +
                    "Source component lost.");

                return DestructionReason.SourceTerrainLost;
            }

            bool matchingLayer = false;

            for (int x = hit.FirstX; x <= hit.LastX; x++)
            {
                if (!sourceTerrain.Mask.IsSolid(
                    x, hit.Row))
                {
                    continue;
                }

                int component =
                    sourceTerrain.Topology.GetComponentId(
                        x, hit.Row);

                if (component != sourceComponent)
                {
                    Debug.Log(
                        "[Building] Landing rejected: " +
                        "Different component.");

                    return DestructionReason.DifferentTerrainComponent;
                }

                if (TerrainSurfaceLayer.IsSameLayer(
                    sourceTerrain.Mask,
                    sourceColumns[x],
                    x,
                    hit.Row))
                {
                    matchingLayer = true;
                }
            }

            if (!matchingLayer)
            {
                Debug.Log(
                    "[Building] Landing rejected: " +
                    "Different surface layer.");
            }

            return matchingLayer ? DestructionReason.None : DestructionReason.DifferentSurfaceLayer;
        }

        private void Land(
            TerrainLandingUtility.FloorHit hit)
        {
            if (!UpdateAnchor(hit, true))
            {
                actor.TryDestroy(DestructionReason.SourceTerrainLost);
                return;
            }

            phase = BuildingPhase.Grounded;
            fallSpeed = 0f;

            RefreshGroundedLayers();

            Debug.Log("[Building] Landed safely.");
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
