
using System.Collections.Generic;
using UnityEngine;
using PirateGame.Gameplay.Territory;
using PirateGame.Gameplay.Terrain;
using PirateGame.Gameplay.Combat;

namespace PirateGame.Gameplay.Buildings
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class CannonProjectile : MonoBehaviour
    {
        [Header("Projectile Settings")]

        [SerializeField, Min(0.1f)]
        private float lifetime = 8f;

        [SerializeField, Min(0.001f)]
        private float collisionRadius = 0.09f;

        [SerializeField] private BuildingUpgradeData cannonLevelData;
        private readonly int[] shotDamage = new int[4];
        private readonly float[] shotRadius = new float[4];
        [SerializeField] private int currentLevel;
        public int CurrentLevel => currentLevel;

        // The existing collisionRadius is the Level 2 radius.
        public static float RadiusForLevel(float baseRadius, int level) =>
            Mathf.Max(.001f, baseRadius * (Mathf.Clamp(level, 1, 3) == 1 ? 7f/9f : level == 2 ? 1f : 11f/9f));

        [Header("Shield Penetration")]
        [SerializeField, Min(0.02f)] private float shieldHitPause = 0.12f;
        private float shieldPauseRemaining;

        [Header("Placeholder Explosion")]

        [SerializeField, Min(0.01f)]
        private float explosionDuration = 0.15f;

        [SerializeField, Min(0.01f)]
        private float directHitEffectDiameter = 0.25f;

        [SerializeField]
        private Color explosionColor =
            new Color(1f, 0.65f, 0.15f, 0.7f);

        [SerializeField] private Sprite impactSprite;

        [Header("Level 1 flight art")]
        [SerializeField] private Sprite levelOneBlue, levelOneRed;

        [Header("Runtime State")]

        [SerializeField]
        private TerritoryOwner owner;

        [SerializeField] private int sourceLevel;
        [SerializeField] private int damage;
        [SerializeField] private float explosionRadius;
        [SerializeField] private bool hasExploded;

        private Rigidbody2D rb;
        private SpriteRenderer visual;
        private Sprite fallbackSprite;
        private Quaternion fallbackRotation;

        private Vector2 position;
        private Vector2 velocity;
        private Vector2 gravity;

        private float remainingLifetime;
        private bool launched;
        private SeaLevel sea;
        private bool enteredWater;
        private float nextTrail, trailInterval;
        OnlineBattle online;
        internal int ShotId { get; private set; }
        internal uint ShotRevision { get; set; }
        internal bool CanSample => launched && shieldPauseRemaining <= 0f;
        Vector2 replicaVelocity, replicaGravity;
        float replicaPause;
        bool replicaShot;
        Queue<BattleShotView> replicaTransitions;

        internal void BindOnline(OnlineBattle session,int id)
        {
            online = session;
            ShotId = id;
        }

        internal BattleShotView ReadShot(BattleShotPhase state, float effect = 0) => new()
        {
            Id = ShotId, Team = (byte)owner, Position = state is BattleShotPhase.Impact or BattleShotPhase.BuildingImpact ? (Vector2)transform.position : position,
            Velocity = velocity, Gravity = gravity,
            Level = (byte)currentLevel, Pause = shieldPauseRemaining, Phase = state, Effect = effect
        };

        internal void PresentShot(BattleShotView view)
        {
            if (replicaPause > 0 || replicaTransitions?.Count > 0)
            {
                // Several reliable events can arrive together after a network stall.
                if (view.Phase != BattleShotPhase.Motion)
                    (replicaTransitions ??= new Queue<BattleShotView>()).Enqueue(view);
                return;
            }
            ApplyShotView(view);
        }

        void ApplyShotView(BattleShotView view)
        {
            if (view.Phase == BattleShotPhase.Retire)
            {
                if (!hasExploded) Destroy(gameObject);
                return;
            }
            replicaShot = true;
            rb.simulated = false;
            transform.position = view.Position;
            replicaVelocity = view.Velocity;
            replicaGravity = view.Gravity;
            replicaPause = view.Pause;
            currentLevel = view.Level;
            owner = (TerritoryOwner)view.Team;
            if (view.Phase == BattleShotPhase.Spawn)
            {
                BeginFlightEffects(view.Position);
                BattleEffects.Play(gameObject.scene, BattleEffects.Cue.Muzzle, view.Position, view.Velocity);
            }
            else if (view.Phase == BattleShotPhase.ShieldPause)
                BattleEffects.Play(gameObject.scene, BattleEffects.Cue.Shield, view.Position, -view.Velocity);
            if (view.Level > 0) transform.localScale = Vector3.one * (2 * RadiusForLevel(collisionRadius,view.Level));
            if (view.Phase is BattleShotPhase.Impact or BattleShotPhase.BuildingImpact)
            {
                hasExploded = true;
                bool authoredHit = view.Phase == BattleShotPhase.BuildingImpact &&
                    BattleEffects.PlayCannonBuildingHit(gameObject.scene, view.Position, -view.Velocity, view.Effect);
                if (authoredHit)
                    BattleViewport.RequestBuildingHitShake(gameObject.scene, view.Effect);
                ShowExplosion(view.Effect, suppressReplicaImpact: authoredHit || view.Effect <= 0f);
            }
            else
            {
                ApplyFlightSprite();
                FaceFlight(replicaVelocity);
            }
        }

        void Update() => AdvanceReplica(Time.deltaTime);

        internal void AdvanceReplica(float dt)
        {
            if (!replicaShot || hasExploded) return;
            if (replicaPause > 0)
            {
                replicaPause = Mathf.Max(0f, replicaPause - dt);
                return;
            }
            if (replicaTransitions?.Count > 0)
            {
                ApplyShotView(replicaTransitions.Dequeue());
                return;
            }
            replicaVelocity += replicaGravity * dt;
            FaceFlight(replicaVelocity);
            var before = (Vector2)transform.position;
            transform.position += (Vector3)(replicaVelocity * dt);
            ShowFlightEffects(before, transform.position, replicaVelocity);
        }

        void OnDestroy()
        {
            if (!replicaShot && online) online.ShotRemoved(this);
        }

        private readonly CannonBallistics ballistics =
            new CannonBallistics();

        public TerritoryOwner Owner => owner;
        internal Vector2 FlightVelocity => velocity;
        public float Lifetime => lifetime;
        public float CollisionRadius => collisionRadius;

        public int SourceLevel => sourceLevel;
        public int Damage => damage;
        public float ExplosionRadius => explosionRadius;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            visual = GetComponentInChildren<SpriteRenderer>();
            if (visual)
            {
                fallbackSprite = visual.sprite;
                fallbackRotation = visual.transform.localRotation;
            }

            remainingLifetime = lifetime;

            // The shared ballistic solver controls movement.
            rb.bodyType = RigidbodyType2D.Kinematic;

            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        public void Launch(
            TerritoryOwner newOwner,
            Vector2 launchVelocity,
            int newSourceLevel,
            int newDamage,
            float newExplosionRadius)
        {
            if (BattleMatch.IsStopped(gameObject.scene) || launched || hasExploded)
                return;

            if (!BattleSessionBootstrap.CanSimulateGameplay(gameObject.scene))
            {
                Destroy(gameObject);
                return;
            }

            owner = newOwner;

            sourceLevel = Mathf.Clamp(newSourceLevel, 1, 3);
            currentLevel = sourceLevel;
            for (int level = 1; level <= sourceLevel; level++)
            {
                var stats = cannonLevelData != null ? cannonLevelData.GetStats(level) : null;
                shotDamage[level] = stats != null ? stats.damage : level == 1 ? 5 : level == 2 ? 7 : 10;
                shotRadius[level] = stats != null ? stats.explosionRadius : level == 1 ? .30f : level == 2 ? .45f : .60f;
            }
            // Always retain the actual firing tower's original stats.
            shotDamage[sourceLevel] = Mathf.Max(0, newDamage);
            shotRadius[sourceLevel] = Mathf.Max(0f, newExplosionRadius);
            ApplyProjectileLevel();

            position = rb.position;
            velocity = launchVelocity;
            FaceFlight(velocity);

            gravity =
                Physics2D.gravity * rb.gravityScale;

            remainingLifetime = lifetime;

            launched = true;
            BeginFlightEffects(position);
        }

        private void FixedUpdate()
        {
            if (!BattleSessionBootstrap.CanSimulateGameplay(gameObject.scene) || !launched || hasExploded)
                return;

            float dt = Time.fixedDeltaTime;

            if (shieldPauseRemaining > 0f)
            {
                shieldPauseRemaining = Mathf.Max(0f, shieldPauseRemaining - dt);
                // Private ballistic velocity is retained; no gravity or lifetime
                // is consumed while the shell is visibly halted.
                rb.linearVelocity = Vector2.zero;
                rb.position = position;
                return;
            }

            Physics2D.SyncTransforms();

            int before = currentLevel;
            Vector2 previousPosition = position;
            bool collided = ballistics.StepShielded(
                gameObject.scene,
                owner,
                ref position,
                ref velocity,
                gravity,
                collisionRadius,
                dt,
                ref currentLevel,
                null,
                out CannonBallistics.Impact impact);

            if (currentLevel != before)
            {
                if (online && impact.Layer) online.ShieldChanged(impact.Layer);
                if (impact.Layer)
                    BattleEffects.Play(gameObject.scene, BattleEffects.Cue.Shield,
                        impact.Point, impact.ProjectileCenter - impact.Point);
                Debug.Log($"[Cannon Shield] {owner} L{before} -> L{currentLevel}");
                if (currentLevel > 0) ApplyProjectileLevel();
            }

            if (collided)
            {
                ShowWaterCrossing(previousPosition, impact.ProjectileCenter);
                Explode(impact);
                return;
            }

            FaceFlight(velocity);
            if (impact.Layer != null && currentLevel > 0 && currentLevel < before)
            {
                rb.position = position;
                rb.linearVelocity = Vector2.zero;
                shieldPauseRemaining = Mathf.Max(dt, shieldHitPause);
                online?.SendShot(this,BattleShotPhase.ShieldPause);
                remainingLifetime -= dt;
                if (remainingLifetime <= 0f) { launched = false; Destroy(gameObject); }
                return;
            }

            rb.MovePosition(position);
            ShowFlightEffects(previousPosition, position, velocity);

            remainingLifetime -= dt;

            if (remainingLifetime <= 0f ||
                IsOutsideWorld(position))
            {
                launched = false;

                Destroy(gameObject);
            }
        }

        private void ApplyProjectileLevel()
        {
            damage = shotDamage[currentLevel];
            explosionRadius = shotRadius[currentLevel];
            float diameter = RadiusForLevel(collisionRadius, currentLevel) * 2f;
            transform.localScale = new Vector3(diameter, diameter, 1f);
            ApplyFlightSprite();
        }

        private void BeginFlightEffects(Vector2 origin)
        {
            sea = SeaLevel.FindIn(gameObject.scene);
            enteredWater = sea && origin.y <= sea.Height;
            trailInterval = BattleEffects.ShellTrailInterval(gameObject.scene);
            nextTrail = Time.time + trailInterval;
        }

        private void ShowWaterCrossing(Vector2 before, Vector2 after)
        {
            if (!sea || enteredWater || before.y < sea.Height || after.y >= sea.Height) return;
            enteredWater = true;
            float t = Mathf.InverseLerp(before.y, after.y, sea.Height);
            sea.ShowImpact(Vector2.Lerp(before, after, t), .62f);
        }

        private void ShowFlightEffects(Vector2 before, Vector2 after, Vector2 direction)
        {
            ShowWaterCrossing(before, after);
            if (enteredWater || Time.time < nextTrail || direction.sqrMagnitude < .1f) return;
            nextTrail = Time.time + trailInterval;
            BattleEffects.Play(gameObject.scene, BattleEffects.Cue.Trail,
                after - direction.normalized * (CollisionRadius + .06f), direction);
        }

        Sprite TeamFlightSprite => currentLevel > 0
            ? owner == TerritoryOwner.Blue ? levelOneBlue : owner == TerritoryOwner.Red ? levelOneRed : null
            : null;

        void ApplyFlightSprite()
        {
            if (!visual) return;
            var teamArt = TeamFlightSprite;
            visual.sprite = teamArt ? teamArt : fallbackSprite;
            if (!teamArt) visual.transform.localRotation = fallbackRotation;
        }

        void FaceFlight(Vector2 direction)
        {
            if (!visual || !TeamFlightSprite || direction.sqrMagnitude < .000001f) return;
            var angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            visual.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void Explode(
            CannonBallistics.Impact impact)
        {
            if (hasExploded)
                return;

            hasExploded = true;
            launched = false;

            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;

            rb.simulated = false;

            transform.position = new Vector3(
                impact.Point.x,
                impact.Point.y,
                0f);

            if (impact.Layer != null)
            {
                // A fully absorbed projectile must never damage terrain or a body.
                ShowExplosion(directHitEffectDiameter);
                return;
            }

            // An impact can be either a health target OR terrain.
            // A direct hit never calls ApplyDestruction.
            if (impact.Health != null)
            {
                string targetName = impact.Health.gameObject.name;
                var footprint = impact.Health.GetComponent<BuildingFootprint>();
                var actor = impact.Health.GetComponent<BuildingActor>();
                var target = impact.Health.GetComponent<CombatTarget>();
                bool building = footprint && target && !target.IsShip;
                bool enemy = impact.Health.Owner != owner;
                float effect = directHitEffectDiameter;
                bool authoredHit = false;
                int before = impact.Health.CurrentHealth;
                int maximum = impact.Health.MaxHealth;
                if (impact.Health.ApplyDamage(damage))
                {
                    int after = impact.Health.CurrentHealth;
                    float severity = building ? target.CannonHitSeverity(before, after, maximum) : 0f;
                    if (building && after > 0)
                    {
                        authoredHit = true;
                        BattleEffects.PlayCannonBuildingHit(gameObject.scene, impact.Point, -velocity, severity);
                        if (enemy)
                            BattleViewport.RequestBuildingHitShake(gameObject.scene, severity);
                        effect = severity;
                    }
                    else if (enemy && (!building || !(actor && actor.Destruction?.Reason == DestructionReason.HealthDepleted)))
                        BattleViewport.RequestShake(gameObject.scene, BattleViewport.Shake.Medium);

                    // The building lifecycle owns the sole demolition burst, including on replicas.
                    if (building && after == 0) effect = 0f;
                    Debug.Log($"[Cannon Direct Hit] {owner} -> {targetName} | HP: {before} -> {after}/{maximum} | Severity: {severity:F3}");
                }
                ShowExplosion(effect, authoredHit);
                return;
            }

            int removedPixels = 0;

            DestructibleTerrain terrain =
                impact.Terrain;

            if (terrain != null &&
                terrain.Mask != null &&
                explosionRadius > 0f)
            {
                Vector2Int cell = terrain.Grid.WorldToCell(impact.Point);

                int pixelRadius = Mathf.Max(
                    1,
                    Mathf.RoundToInt(
                        explosionRadius *
                        terrain.Mask.Resolution));

                // Use the existing destruction gateway.
                removedPixels = terrain.ApplyDestruction(
                    cell.x,
                    cell.y,
                    pixelRadius);
            }

            if (terrain)
            {
                BattleViewport.RequestShake(gameObject.scene, BattleViewport.Shake.Medium);
                if (!enteredWater)
                    BattleEffects.Play(gameObject.scene, BattleEffects.Cue.TerrainDust,
                        impact.Point, impact.ProjectileCenter - impact.Point, Mathf.Lerp(.8f, 1.25f, explosionRadius / .60f));
            }
            if (removedPixels > 0)
                TerrainImpactDebris.Spawn(gameObject.scene, impact.Point, impact.ProjectileCenter - impact.Point, explosionRadius);

            Debug.Log(
                $"[Cannon Impact] {owner} | " +
                $"Lv.{currentLevel} | " +
                $"Damage: {damage} | " +
                $"Radius: {explosionRadius:F2} | " +
                $"Removed: {removedPixels}px");

            ShowExplosion(explosionRadius * 2f);
        }

        private void ShowExplosion(float effect, bool authoredHit = false, bool suppressReplicaImpact = false)
        {
            if (!replicaShot && online)
                online.SendShot(this, authoredHit ? BattleShotPhase.BuildingImpact : BattleShotPhase.Impact, effect);
            if (visual && (!replicaShot || suppressReplicaImpact)) visual.enabled = false;
            if (visual && replicaShot && !suppressReplicaImpact)
            {
                float diameter =
                    Mathf.Max(0.01f, effect);

                transform.localScale = new Vector3(
                    diameter,
                    diameter,
                    1f);

                visual.transform.localRotation = fallbackRotation;
                if (impactSprite != null) visual.sprite = impactSprite;
                visual.color = explosionColor;
                visual.sortingOrder = 17;
            }

            Destroy(gameObject, explosionDuration);
        }

        public static bool IsOutsideWorld(Vector2 point)
        {
            return CannonBallistics.IsOutsideWorld(point);
        }
    }
}
