using PirateGame.Gameplay.Economy;
using UnityEngine;

namespace PirateGame.Gameplay.Terrain
{
    public enum DepositPhase : byte { Pending, Grounded, Falling, Sliding, Settling, Blocked, Unavailable }

    [RequireComponent(typeof(GoldDeposit))]
    public sealed class TerrainDepositContact : MonoBehaviour
    {
        [SerializeField] Transform depositArt;
        [SerializeField, Min(.05f)] float baseWidth = .38f;
        [SerializeField, Range(.1f, 1f)] float minimumSupport = .60f;
        [SerializeField, Range(1f, 75f)] float maximumSlope = 60f;
        [SerializeField, Min(.01f)] float contactTolerance = .055f;
        [SerializeField, Range(0f, .10f)] float visualEmbedDepth = .03f;
        [SerializeField, Min(.1f)] float gravity = 9.81f;
        [SerializeField, Min(.1f)] float maximumFallSpeed = 7.5f;
        [SerializeField, Min(.05f)] float slideSpeed = 1.7f;
        [SerializeField, Min(.05f)] float maximumSlideDistance = 1.8f;
        [SerializeField, Min(0f)] float settlingSeconds = .20f;

        GoldDeposit deposit;
        DestructibleTerrain[] fields;
        DestructibleTerrain terrain;
        Vector2Int contactCell;
        Vector3 artLocalPosition;
        Quaternion artLocalRotation;
        Vector3 renderedPosition;
        Quaternion renderedRotation;
        bool renderInitialized;
        float fallSpeed, slideDirection, slideDistance, elapsed;
        Vector2 from, target;
        float fromAngle, targetAngle, slideAngle;
        SurfaceSampling Sampling
        {
            get
            {
                var sampling = SurfaceSampling.Default;
                sampling.supportDepth = contactTolerance;
                return sampling;
            }
        }

        internal DepositPhase Phase { get; private set; }
        internal int TerrainId { get; private set; }
        internal int ComponentId { get; private set; }
        internal int TerrainRevision { get; private set; }
        internal int InitialTerrainId { get; private set; }
        internal int InitialComponentId { get; private set; }
        internal float FootWidth => baseWidth;
        internal bool IsEmbedded => Phase is DepositPhase.Grounded or DepositPhase.Settling;
        float Angle => Mathf.DeltaAngle(0f, transform.eulerAngles.z);

        void Awake()
        {
            deposit = GetComponent<GoldDeposit>();
            if (depositArt)
            {
                artLocalPosition = depositArt.localPosition;
                artLocalRotation = depositArt.localRotation;
            }
        }

        void Start()
        {
            if (BattleSessionBootstrap.IsReplica(gameObject.scene)) return;
            fields = FindObjectsByType<DestructibleTerrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var field in fields)
                if (field.gameObject.scene == gameObject.scene) field.TerrainChanged += TerrainChanged;
            if (TryNearbyPose(transform.position, .22f, .12f, out var initial, out var anchor, out var cell))
            {
                Bind(initial, cell);
                InitialTerrainId = TerrainId;
                InitialComponentId = ComponentId;
                SetPose(anchor, initial.SlopeDegrees);
                ChangePhase(DepositPhase.Grounded);
            }
            else StartFall();
        }

        void OnDestroy()
        {
            if (fields == null) return;
            foreach (var field in fields)
                if (field) field.TerrainChanged -= TerrainChanged;
        }

        bool InScene(DestructibleTerrain field) => field && field.isActiveAndEnabled &&
            field.gameObject.scene == gameObject.scene;

        void FixedUpdate() => Step(Time.fixedDeltaTime);

        internal void Step(float dt)
        {
            var scene = gameObject.scene;
            if (fields == null || !BattleSessionBootstrap.AllowsLocalMutation(scene) || BattleMatch.IsStopped(scene))
                return;
            if (deposit.IsOccupied)
            {
                deposit.FollowCamp();
                return;
            }

            switch (Phase)
            {
                case DepositPhase.Falling: Fall(dt); break;
                case DepositPhase.Sliding: Slide(dt); break;
                case DepositPhase.Settling: Settle(dt); break;
            }
        }

        bool TryNearbyPose(Vector2 current, float rise, float drop,
            out SurfaceResult result, out Vector2 anchor, out Vector2Int cell)
        {
            var query = new SurfaceQuery(current + Vector2.up * rise, baseWidth, rise + drop, Sampling);
            var top = FindSurface(query);
            if (top.Found)
                return Fit(top.Terrain, query, out result, out anchor, out cell);
            result = default;
            anchor = default;
            cell = default;
            return false;
        }

        SurfaceResult FindSurface(SurfaceQuery query)
        {
            SurfaceResult highest = default;
            foreach (var field in fields)
            {
                if (!InScene(field)) continue;
                var candidate = DynamicSurfaceSolver.FindBelow(field, query);
                if (candidate.Found && (!highest.Found || candidate.Contact.y > highest.Contact.y ||
                    (candidate.Contact.y == highest.Contact.y && candidate.TerrainId < highest.TerrainId)))
                    highest = candidate;
            }
            return highest;
        }

        bool Fit(DestructibleTerrain field, SurfaceQuery query, out SurfaceResult result,
            out Vector2 anchor, out Vector2Int cell) =>
            DynamicSurfaceSolver.TryFitFootprint(field, query, maximumSlope, minimumSupport,
                out result, out anchor, out cell);

        void TerrainChanged()
        {
            if (deposit.IsOccupied || Phase is DepositPhase.Unavailable or DepositPhase.Falling) return;
            if (Phase == DepositPhase.Sliding)
            {
                if (!ReadSlideSurface(transform.position, .12f).Found) StartFall();
                return;
            }
            RecheckSupport();
        }

        internal void RecheckSupport()
        {
            if (fields == null || BattleSessionBootstrap.IsReplica(gameObject.scene)) return;
            bool settling = Phase == DepositPhase.Settling;
            Vector2 center = settling ? target : (Vector2)transform.position;
            float angle = settling ? targetAngle : Angle;
            if (InScene(terrain))
            {
                int component = CurrentComponent();
                if (HasPhysicalContact(terrain, center, angle, component, out var cell))
                {
                    contactCell = cell;
                    ComponentId = component;
                    TerrainRevision = terrain.Topology.Revision;
                    if (!settling) ChangePhase(DepositPhase.Grounded);
                    return;
                }
            }

            if (TryNearbyPose(center, baseWidth * .55f + .02f, .15f, out var surface, out var anchor, out var contact) &&
                Mathf.Abs(anchor.y - center.y) <= contactTolerance * 1.5f)
                BeginSettle(surface, anchor, contact);
            else StartFall();
        }

        internal bool TryGetPhysicalContact(DestructibleTerrain field, int component, out Vector2Int cell) =>
            HasPhysicalContact(field, transform.position, Angle, component, out cell);

        private bool HasPhysicalContact(DestructibleTerrain field, Vector2 center, float angle, int component,
            out Vector2Int cell)
        {
            cell = default;
            if (component <= 0 || !InScene(field) || field.Mask == null) return false;
            var tangent = (Vector2)(Quaternion.Euler(0, 0, angle) * Vector2.right);
            return DynamicSurfaceSolver.HasFootSupport(field, center, tangent, baseWidth, contactTolerance,
                minimumSupport, component, new Vector2Int(0, field.Mask.PixelWidth - 1), out cell);
        }

        void StartFall()
        {
            fallSpeed = 0f;
            terrain = null;
            TerrainId = ComponentId = TerrainRevision = 0;
            ChangePhase(transform.position.y <= TerrainLandingUtility.WorldKillY
                ? DepositPhase.Unavailable : DepositPhase.Falling);
        }

        void Fall(float dt)
        {
            Vector2 current = transform.position;
            float next = TerrainLandingUtility.Drop(current.y, dt, gravity, maximumFallSpeed,
                TerrainLandingUtility.WorldKillY, ref fallSpeed);
            float lip = Mathf.Abs(transform.right.y) * baseWidth * .5f;
            var sweep = new SurfaceQuery(current + Vector2.up * (lip + .004f), baseWidth,
                current.y - next + 2f * lip + .008f, Sampling);
            var hit = FindSurface(sweep);
            if (hit.Found)
            {
                var near = new SurfaceQuery(new Vector2(current.x, hit.Contact.y + .004f), baseWidth,
                    baseWidth * 1.75f, Sampling);
                if (Fit(hit.Terrain, near, out var fit, out var anchor, out var cell))
                {
                    Vector2 oldTangent = transform.right;
                    float correction = baseWidth * .5f *
                        Mathf.Abs(oldTangent.y - oldTangent.x * fit.Tangent.y / fit.Tangent.x);
                    float contact = anchor.y + correction;
                    if (next <= contact && current.y >= anchor.y - .025f)
                    {
                        SetPose(new Vector2(current.x, Mathf.Min(current.y, contact)), Angle);
                        BeginSettle(fit, anchor, cell);
                        return;
                    }
                    if (next > contact)
                    {
                        SetPose(new Vector2(current.x, next), Angle);
                        return;
                    }
                }

                SetPose(new Vector2(current.x, Mathf.Clamp(hit.Contact.y + lip, next, current.y)), Angle);
                BeginSlide(hit);
                return;
            }

            SetPose(new Vector2(current.x, next), Angle);
            if (next <= TerrainLandingUtility.WorldKillY) ChangePhase(DepositPhase.Unavailable);
        }

        void BeginSlide(SurfaceResult hit)
        {
            Bind(hit, hit.Cell);
            slideAngle = hit.SlopeDegrees;
            float downhill = Vector2.Dot(Vector2.down, hit.Tangent);
            float awayFromLip = transform.position.x - hit.Contact.x;
            slideDirection = Mathf.Sign(Mathf.Abs(downhill) > .07f ? downhill : awayFromLip);
            if (slideDirection == 0f) slideDirection = 1f;
            slideDistance = 0f;
            ChangePhase(DepositPhase.Sliding);
        }

        SurfaceResult ReadSlideSurface(Vector2 position, float drop)
        {
            if (!InScene(terrain)) return default;
            float lip = Mathf.Abs(transform.right.y) * baseWidth * .5f;
            float up = lip + contactTolerance;
            return DynamicSurfaceSolver.FindBelow(terrain,
                new SurfaceQuery(position + Vector2.up * up, baseWidth, up + drop, Sampling));
        }

        void Slide(float dt)
        {
            if (!InScene(terrain)) { StartFall(); return; }
            Vector2 current = transform.position;
            float step = Mathf.Min(slideSpeed * dt * Mathf.Max(.25f, Mathf.Cos(slideAngle * Mathf.Deg2Rad)),
                maximumSlideDistance - slideDistance);
            float stepDrop = slideSpeed * dt + 2f / terrain.Mask.Resolution;
            Vector2 next = current + Vector2.right * (slideDirection * step);
            var front = ReadSlideSurface(next, .16f);
            if (!front.Found)
            {
                SetPose(next, Angle);
                StartFall();
                return;
            }

            int expected = CurrentComponent();
            if (front.ComponentId != expected)
            {
                StartFall();
                return;
            }

            var query = new SurfaceQuery(new Vector2(next.x, front.Contact.y + .004f), baseWidth,
                baseWidth * 1.75f, Sampling);
            if (Fit(terrain, query, out var fit, out var anchor, out var cell) &&
                anchor.y <= current.y + .016f && anchor.y >= current.y - .16f && fit.ComponentId == expected)
            {
                SetPose(next, Angle);
                BeginSettle(fit, anchor, cell);
                return;
            }

            if (front.HasReliableSlope) slideAngle = front.SlopeDegrees;
            float angle = Mathf.MoveTowardsAngle(Angle, Mathf.Clamp(slideAngle, -75f, 75f), 240f * dt);
            float lip = Mathf.Abs(Mathf.Sin(angle * Mathf.Deg2Rad)) * baseWidth * .5f;
            var atCenter = DynamicSurfaceSolver.FindBelow(terrain,
                new SurfaceQuery(new Vector2(next.x, current.y + .025f), 0f, .19f));
            float lowEdgeY = front.Contact.y + lip;
            if (atCenter.Found && atCenter.ComponentId == expected && front.HasReliableSlope)
                lowEdgeY = Mathf.Max(atCenter.Contact.y, front.Contact.y - lip);
            if (step <= .0001f || lowEdgeY > current.y + .025f)
            {
                ChangePhase(DepositPhase.Blocked);
                return;
            }

            if (lowEdgeY < current.y - stepDrop)
            {
                SetPose(next, angle);
                StartFall();
                return;
            }

            next.y = Mathf.Min(current.y, lowEdgeY);
            SetPose(next, angle);
            Bind(front, front.Cell);
            slideDistance += step;
        }

        void BeginSettle(SurfaceResult surface, Vector2 anchor, Vector2Int cell)
        {
            Bind(surface, cell);
            from = transform.position;
            fromAngle = Angle;
            target = anchor;
            targetAngle = surface.SlopeDegrees;
            elapsed = 0f;
            ChangePhase(DepositPhase.Settling);
            if (settlingSeconds <= 0f) Settle(0f);
        }

        void Settle(float dt)
        {
            elapsed += dt;
            float t = settlingSeconds > 0f ? Mathf.Clamp01(elapsed / settlingSeconds) : 1f;
            float ease = TerrainLandingUtility.EaseOut(t);
            SetPose(Vector2.Lerp(from, target, ease), Mathf.LerpAngle(fromAngle, targetAngle, ease));
            if (t >= 1f) ChangePhase(DepositPhase.Grounded);
        }

        void Bind(SurfaceResult surface, Vector2Int cell)
        {
            terrain = surface.Terrain;
            TerrainId = surface.TerrainId;
            ComponentId = surface.ComponentId;
            TerrainRevision = surface.Revision;
            contactCell = cell;
        }

        int CurrentComponent()
        {
            if (TerrainRevision == terrain.Topology.Revision) return ComponentId;
            if (TerrainRevision != terrain.Topology.Revision - 1) return 0;
            int x = contactCell.x;
            int y = contactCell.y;
            return terrain.Topology.ResolveContinuation(ComponentId, ref x, ref y);
        }

        internal void Follow(Vector3 position, Quaternion rotation, BuildingSupport support)
        {
            transform.SetPositionAndRotation(position, rotation);
            if (!support) return;
            terrain = support.SourceTerrain;
            TerrainId = terrain ? terrain.TerrainId : 0;
            ComponentId = support.SourceComponent;
            TerrainRevision = terrain ? terrain.Topology.Revision : 0;
            // The building's own anchor can move to a new component during a cut.
            contactCell = new Vector2Int(-1, -1);
            ChangePhase(support.Phase switch
            {
                BuildingPhase.Falling => DepositPhase.Falling,
                BuildingPhase.Settling => DepositPhase.Settling,
                _ => DepositPhase.Grounded
            });
        }

        internal void PresentReplica(BattleDepositView view)
        {
            if (Phase == DepositPhase.Pending && view.Phase == DepositPhase.Grounded)
            {
                InitialTerrainId = view.TerrainId;
                InitialComponentId = view.ComponentId;
            }
            SetPose(view.Position, view.Angle);
            TerrainId = view.TerrainId;
            ComponentId = view.ComponentId;
            TerrainRevision = view.TerrainRevision;
            ChangePhase(view.Phase);
        }

        void SetPose(Vector2 position, float angle) =>
            transform.SetPositionAndRotation(new Vector3(position.x, position.y, transform.position.z),
                Quaternion.Euler(0f, 0f, angle));

        void ChangePhase(DepositPhase phase)
        {
            if (Phase == phase) return;
            Phase = phase;
            deposit.RefreshAvailability();
        }

        void LateUpdate()
        {
            if (!depositArt) return;
            Vector3 local = artLocalPosition - Vector3.up * (IsEmbedded ? visualEmbedDepth : 0f);
            if (!BattleSessionBootstrap.IsReplica(gameObject.scene))
            {
                depositArt.SetLocalPositionAndRotation(local, artLocalRotation);
                return;
            }

            Vector3 world = transform.TransformPoint(local);
            Quaternion rotation = transform.rotation * artLocalRotation;
            float t = renderInitialized && depositArt.gameObject.activeInHierarchy
                ? 1f - Mathf.Exp(-22f * Time.unscaledDeltaTime) : 1f;
            renderedPosition = Vector3.Lerp(renderedPosition, world, t);
            renderedRotation = Quaternion.Slerp(renderedRotation, rotation, t);
            renderInitialized = true;
            depositArt.SetPositionAndRotation(renderedPosition, renderedRotation);
        }
    }
}
