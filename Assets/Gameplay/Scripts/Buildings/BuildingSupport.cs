
using UnityEngine;
using PirateGame.Audio;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Economy;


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
        private float worldKillY = TerrainLandingUtility.WorldKillY;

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
        private BuildingFootprint grounding;
        private Vector2 groundAnchor, settleFrom;
        private Quaternion settleRotation;
        private BuildingGroundPose settleTarget;
        private float settleTime;
        private bool retainedContact;
        private MiningCamp depositCamp;
        private bool usingDepositContact;
        private Vector3 settleDepositFrom;
        private SeaLevel sea;
        private WaterDeathPoint waterDeathPoint;


        private const float GroundTolerance = 0.003f;

        private float FootY =>
            transform.position.y - footOffset;

        public BuildingPhase Phase => phase;
        internal bool Initialized { get; private set; }
        internal bool UsesGroundPose => grounding != null;
        internal DestructibleTerrain SourceTerrain => sourceTerrain;
        internal int SourceComponent => sourceComponent;

        internal void Initialize(DestructibleTerrain source, DestructibleTerrain[] others, float acceleration,
            float boundary, BuildingGroundPose? initialPose = null)
        {
            actor = GetComponent<BuildingActor>();
            waterDeathPoint = GetComponentInChildren<WaterDeathPoint>(true);
            if (waterDeathPoint) sea = SeaLevel.FindIn(gameObject.scene);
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

            if (initialPose.HasValue)
            {
                grounding = footprint;
                var pose = initialPose.Value;
                groundAnchor = pose.Anchor;
                SetSurfaceAnchor(pose);
                if (pose.DepositBacked)
                {
                    depositCamp = GetComponent<MiningCamp>();
                    usingDepositContact = depositCamp != null;
                }
            }
            else if (!CaptureInitialSource())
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

            if (grounding)
            {
                RecheckGroundPose();
                return;
            }

            if (phase != BuildingPhase.Grounded)
                return;

            if (sourceComponent != 0 &&
                TryFindDryFloor(
                    sourceTerrain, left, right,
                    FootY, FootY - GroundTolerance,
                    out var supportHit) &&
                UpdateAnchor(supportHit, true))
            {
                return;
            }

            phase = BuildingPhase.Falling;
            fallSpeed = 0f;
            GameAudio.PlayStructureFalling(transform.position);
            Debug.Log("[Building] Falling.");
        }

        private void FixedUpdate() => Step(Time.fixedDeltaTime);

        internal void Step(float dt)
        {
            var scene = gameObject.scene;
            if (!BattleSessionBootstrap.AllowsSharedSimulation(scene) || BattleMatch.IsStopped(scene) ||
                BattleSessionBootstrap.IsOnlineScene(scene) && !BattleSessionBootstrap.CanSimulateGameplay(scene) ||
                phase != BuildingPhase.Falling && phase != BuildingPhase.Settling)
                return;

            if (grounding)
            {
                if (phase == BuildingPhase.Settling) AdvanceSettle(dt);
                else AdvanceGroundFall(dt);
                return;
            }

            float currentFoot = FootY;
            float nextFoot = TerrainLandingUtility.Drop(currentFoot, dt, gravity,
                float.PositiveInfinity, worldKillY, ref fallSpeed);
            bool reachesWater = LimitFallAtWater(currentFoot, ref nextFoot);

            bool found =
                TryFindDryFloor(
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

                    if (!TryFindDryFloor(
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

            if (reachesWater)
                actor.TryDestroy(DestructionReason.WaterDeath);
            else if (nextFoot <= worldKillY)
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
            GameAudio.PlayStructureSettled(transform.position);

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

        private void SetSurfaceAnchor(BuildingGroundPose pose)
        {
            sourceComponent = pose.Surface.ComponentId;
            anchorX = pose.SupportCell.x;
            anchorY = pose.SupportCell.y;
        }

        private void RecheckGroundPose()
        {
            if (phase == BuildingPhase.Falling) return;

            if (usingDepositContact)
            {
                var deposit = depositCamp.Deposit;
                if (deposit && (!sea || deposit.Position.y > sea.Height) &&
                    deposit.TryGetPhysicalContact(sourceTerrain, sourceComponent, out var cell) &&
                    (!sea || sea.IsDry(sourceTerrain, cell)))
                {
                    anchorX = cell.x;
                    anchorY = cell.y;
                    return;
                }

                usingDepositContact = false;
                phase = BuildingPhase.Falling;
                fallSpeed = 0f;
                GameAudio.PlayStructureFalling(transform.position);
                LogSurface("DepositSupportLost", groundAnchor, sourceComponent);
                return;
            }

            bool settling = phase == BuildingPhase.Settling;
            Vector2 anchor = settling ? settleTarget.Anchor : groundAnchor;
            Vector2 tangent = settling ? settleTarget.Surface.Tangent : transform.right;
            if (retainedContact && TryRetainSourceContact(anchor, tangent, anchor.y, out var retained))
            {
                SetSurfaceAnchor(retained);
                return;
            }
            if (sourceComponent != 0 && DynamicSurfaceSolver.HasFootSupport(sourceTerrain, anchor, tangent,
                    grounding.HalfSize.x * 2f, grounding.GroundContactTolerance, grounding.MinimumGroundSupport,
                    sourceComponent, new Vector2Int(0, sourceTerrain.Mask.PixelWidth - 1), out var contact) &&
                (!sea || anchor.y > sea.Height && sea.IsDry(sourceTerrain, contact)))
            {
                anchorX = contact.x;
                anchorY = contact.y;
                return;
            }

            float height = anchor.y;
            float rise = grounding.HalfSize.x + .05f;
            var surfaces = new TerrainLandingUtility.ExposedSurfaces(sourceTerrain, groundAnchor.x, height + rise, height - rise);
            while (sourceComponent != 0 && surfaces.Next(out float floor, out int fragment))
            {
                if (fragment != sourceComponent || (sea && floor <= sea.Height) ||
                    !BuildingGroundPose.TrySolveAtSurface(sourceTerrain, new Vector2(groundAnchor.x, floor), fragment,
                        grounding.HalfSize, grounding, out var target, out _) ||
                    (sea && !sea.IsDry(target)) ||
                    Mathf.Abs(target.Anchor.y - height) > grounding.GroundContactTolerance * 1.5f)
                    continue;
                SetSurfaceAnchor(target);
                if (Vector2.Distance(groundAnchor, target.Anchor) > .002f ||
                    Quaternion.Angle(transform.rotation, target.Rotation) > .25f)
                    BeginSettle(target);
                else phase = BuildingPhase.Grounded;
                return;
            }

            phase = BuildingPhase.Falling;
            fallSpeed = 0f;
            GameAudio.PlayStructureFalling(transform.position);
            LogSurface("SupportLost", anchor, sourceComponent);
        }

        private void AdvanceGroundFall(float dt)
        {
            Vector2 size = grounding.HalfSize;
            float nextY = TerrainLandingUtility.Drop(groundAnchor.y, dt, gravity,
                float.PositiveInfinity, worldKillY, ref fallSpeed);
            bool reachesWater = LimitFallAtWater(groundAnchor.y, ref nextY);
            float lip = Mathf.Abs(transform.right.y) * size.x;
            float x = groundAnchor.x;
            float top = groundAnchor.y + lip + .002f;
            float bottom = nextY - lip - .002f;
            bool found = TryFindDryFloor(sourceTerrain, x - size.x, x + size.x,
                top, bottom, out var hit);
            if (otherTerrains != null)
            {
                foreach (var terrain in otherTerrains)
                {
                    if (!terrain || !terrain.isActiveAndEnabled || terrain == sourceTerrain) continue;
                    if (TryFindDryFloor(terrain, x - size.x, x + size.x, top, bottom, out var other) &&
                        (!found || other.WorldY >= hit.WorldY))
                    {
                        hit = other;
                        found = true;
                    }
                }
            }

            if (found)
            {
                DestructionReason rejection = LandingRejection(hit);
                if (rejection != DestructionReason.None)
                {
                    actor.TryDestroy(rejection);
                    return;
                }

                if (ResolveGroundImpact(top, nextY, size)) return;
            }

            ApplyGroundAnchor(new Vector2(x, nextY), transform.rotation);
            if (reachesWater)
                actor.TryDestroy(DestructionReason.WaterDeath);
            else if (nextY <= worldKillY)
            {
                LogSurface("WorldKillBoundary", groundAnchor, 0);
                actor.TryDestroy(DestructionReason.WorldKillBoundary);
            }
        }

        private bool LimitFallAtWater(float currentY, ref float nextY)
        {
            if (!sea || !waterDeathPoint) return false;
            float deathY = currentY + (sea.Height - waterDeathPoint.transform.position.y);
            if (nextY > deathY) return false;
            nextY = Mathf.Min(currentY, deathY);
            return true;
        }

        private bool TryFindDryFloor(DestructibleTerrain terrain, float fromX, float toX, float top, float bottom,
            out TerrainLandingUtility.FloorHit hit)
        {
            if (sea) bottom = Mathf.Max(bottom, sea.Height);
            return TerrainLandingUtility.TryFindFloor(terrain, fromX, toX, top, bottom, out hit) &&
                (!sea || hit.WorldY > sea.Height);
        }

        private bool ResolveGroundImpact(float top, float nextY, Vector2 size)
        {
            float x = groundAnchor.x;
            float tolerance = grounding.GroundContactTolerance;
            float reach = size.x * Mathf.Tan(grounding.MaximumSlope * Mathf.Deg2Rad) +
                tolerance;
            var surfaces = new TerrainLandingUtility.ExposedSurfaces(sourceTerrain, x, top + tolerance, nextY - reach);
            bool blocked = false;
            while (surfaces.Next(out float height, out int component))
            {
                if (sea && height <= sea.Height) break;
                var contact = new Vector2(x, height);
                bool crossedSurface = height <= groundAnchor.y + tolerance && height >= nextY;
                if (component == sourceComponent &&
                    BuildingGroundPose.TrySolveAtSurface(sourceTerrain, contact, component, size, grounding,
                        out var target, out _) && (!sea || sea.IsDry(target)))
                {
                    Vector2 oldTangent = transform.right;
                    Vector2 nextTangent = target.Surface.Tangent;
                    float clearance = size.x *
                        Mathf.Abs(oldTangent.y - oldTangent.x * nextTangent.y / nextTangent.x);
                    float contactHeight = target.Anchor.y + clearance;
                    if ((nextY <= contactHeight || crossedSurface) && groundAnchor.y >= target.Anchor.y - tolerance)
                    {
                        float stop = Mathf.Max(height, contactHeight);
                        ApplyGroundAnchor(new Vector2(x, Mathf.Min(groundAnchor.y, stop)), transform.rotation);
                        LogSurface("Landing", target.Anchor, component, target.Surface.SlopeDegrees);
                        BeginSettle(target);
                        return true;
                    }
                    if (nextY > contactHeight) return false;
                }

                if (!crossedSurface) continue;
                if (component != sourceComponent)
                {
                    LogSurface("DifferentTerrainComponent", contact, component);
                    ApplyGroundAnchor(contact, transform.rotation);
                    actor.TryDestroy(DestructionReason.DifferentTerrainComponent);
                    return true;
                }
                blocked = true;
                break;
            }

            if (TryRetainSourceContact(groundAnchor, transform.right, nextY, out var retained))
            {
                ApplyGroundAnchor(retained.Anchor, retained.Rotation);
                LogSurface("RetainedSourceContact", retained.Anchor, sourceComponent, retained.Surface.SlopeDegrees);
                BeginSettle(retained, retainContact: true);
                return true;
            }

            // An obstruction on the connected descent line cannot become a world-boundary fall.
            // A later cut can clear it; failing to find a pose does not kill the building.
            if (blocked) fallSpeed = 0f;
            return blocked;
        }

        private bool TryRetainSourceContact(Vector2 from, Vector2 tangent, float nextY,
            out BuildingGroundPose pose)
        {
            pose = default;
            if (sourceComponent == 0) return false;
            var mask = sourceTerrain.Mask;
            float cellSize = mask.CellSize;
            Vector2 origin = sourceTerrain.transform.position;
            Vector2 size = grounding.HalfSize;
            float halfWidth = tangent.x * size.x;
            float left = from.x - halfWidth, right = from.x + halfWidth;
            int first = Mathf.Max(0, Mathf.FloorToInt((left - origin.x) / cellSize));
            int last = Mathf.Min(mask.PixelWidth - 1, Mathf.CeilToInt((right - origin.x) / cellSize) - 1);
            float slope = tangent.y / tangent.x;
            float best = float.NegativeInfinity;
            Vector2Int cell = default;
            Vector2 interval = default;
            for (int column = first; column <= last; column++)
            {
                float edge = origin.x + column * cellSize;
                var span = new Vector2(Mathf.Max(left, edge), Mathf.Min(right, edge + cellSize));
                float x = (span.x + span.y) * .5f;
                float offset = slope * (x - from.x);
                var surfaces = new TerrainLandingUtility.ExposedSurfaces(sourceTerrain, x,
                    from.y + offset + GroundTolerance, nextY + offset - GroundTolerance);
                if (!surfaces.Next(out float height, out int component) || component != sourceComponent)
                    continue;
                float anchorY = height - offset;
                if (anchorY <= best || (sea && (height <= sea.Height || anchorY <= sea.Height))) continue;
                best = anchorY;
                cell = new Vector2Int(column, Mathf.RoundToInt((height - origin.y) / cellSize) - 1);
                interval = span;
            }

            if (float.IsNegativeInfinity(best)) return false;
            var anchor = new Vector2(from.x, best);
            var surface = new SurfaceResult(sourceTerrain, sourceComponent, cell, anchor, slope, false,
                interval, (interval.y - interval.x) / (2f * halfWidth), new Vector2Int(cell.x, cell.x));
            pose = new BuildingGroundPose(surface, anchor, cell, size.y);
            // Resting an existing building on physical source contact predates slope-aware placement.
            // The usual body clearance still applies, and new placements still require a full fit.
            return pose.HasClearance(sourceTerrain, size, grounding.GroundContactTolerance);
        }

        private void LogSurface(string result, Vector2 contact, int fragment, float slope = 0f)
        {
            if (!GameplayDebugTools.Enabled) return;
            Debug.Log($"[Ground support QA] actor={actor.BuildingId} result={result} position={groundAnchor} " +
                $"contact={contact} terrain={sourceTerrain.TerrainId} fragment={fragment} " +
                $"source={sourceComponent} revision={sourceTerrain.Topology.Revision} slope={slope:F1}");
        }

        private void BeginSettle(BuildingGroundPose target, bool retainContact = false)
        {
            retainedContact = retainContact;
            settleTarget = target;
            settleFrom = groundAnchor;
            settleRotation = transform.rotation;
            if (depositCamp && depositCamp.Deposit) settleDepositFrom = depositCamp.Deposit.CampOffset;
            settleTime = 0f;
            fallSpeed = 0f;
            phase = BuildingPhase.Settling;
            SetSurfaceAnchor(target);
            GameAudio.PlayStructureSettled(transform.position);
            if (grounding.SettlingSeconds <= 0f) AdvanceSettle(0f);
        }

        private void AdvanceSettle(float dt)
        {
            settleTime += dt;
            float duration = grounding.SettlingSeconds;
            float t = duration > 0f ? Mathf.Clamp01(settleTime / duration) : 1f;
            float eased = TerrainLandingUtility.EaseOut(t);
            ApplyGroundAnchor(Vector2.Lerp(settleFrom, settleTarget.Anchor, eased),
                Quaternion.Slerp(settleRotation, settleTarget.Rotation, eased));
            if (depositCamp && depositCamp.Deposit)
                depositCamp.Deposit.SetCampOffset(Vector3.Lerp(settleDepositFrom, Vector3.down * grounding.HalfSize.y, eased));
            if (t >= 1f) phase = BuildingPhase.Grounded;
        }

        private void ApplyGroundAnchor(Vector2 anchor, Quaternion rotation)
        {
            groundAnchor = anchor;
            Vector3 center = (Vector3)anchor + rotation * (Vector3.up * grounding.HalfSize.y);
            center.z = transform.position.z;
            BuildingGroundPose.Apply(transform, center, rotation);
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
