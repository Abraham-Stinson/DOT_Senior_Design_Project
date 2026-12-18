
using System.Collections.Generic;
using UnityEngine;
using PirateGame.Audio;
using PirateGame.Gameplay.Territory;
using PirateGame.Gameplay.Terrain;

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
            Id = ShotId, Team = (byte)owner, Position = state == BattleShotPhase.Impact ? (Vector2)transform.position : position,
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
                GameAudio.StopProjectile(transform);
                if (!hasExploded) Destroy(gameObject);
                return;
            }
            bool firstReplicaPacket = !replicaShot;
            int previousReplicaLevel = currentLevel;
            replicaShot = true;
            rb.simulated = false;
            transform.position = view.Position;
            replicaVelocity = view.Velocity;
            replicaGravity = view.Gravity;
            replicaPause = view.Pause;
            currentLevel = view.Level;
            owner = (TerritoryOwner)view.Team;
            if (view.Level > 0) transform.localScale = Vector3.one * (2 * RadiusForLevel(collisionRadius,view.Level));
            if (view.Phase == BattleShotPhase.Impact)
            {
                hasExploded = true;
                GameAudio.StopProjectile(transform);
                if (view.Effect <= directHitEffectDiameter + 0.01f)
                    GameAudio.PlayCannonDirectHit(view.Position, Mathf.Max(1, view.Level));
                else
                    GameAudio.PlayCannonTerrainImpact(view.Position, Mathf.Max(1, view.Level));
                ShowExplosion(view.Effect);
            }
            else
            {
                if (firstReplicaPacket)
                {
                    GameAudio.PlayCannonFired(view.Position, Mathf.Max(1, view.Level));
                    GameAudio.TrackProjectile(transform);
                }
                else if (view.Phase == BattleShotPhase.ShieldPause || (previousReplicaLevel > 0 && view.Level < previousReplicaLevel))
                {
                    GameAudio.PlayShieldAbsorbed(view.Position);
                }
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
            transform.position += (Vector3)(replicaVelocity * dt);
        }

        void OnDestroy()
        {
            GameAudio.StopProjectile(transform);
            if (!replicaShot && online) online.ShotRemoved(this);
        }

        private readonly CannonBallistics ballistics =
            new CannonBallistics();

        public TerritoryOwner Owner => owner;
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
            GameAudio.TrackProjectile(transform);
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
                Debug.Log($"[Cannon Shield] {owner} L{before} -> L{currentLevel}");
                GameAudio.PlayShieldAbsorbed(position);
                if (currentLevel > 0) ApplyProjectileLevel();
            }

            if (collided)
            {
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
            GameAudio.StopProjectile(transform);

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
                GameAudio.PlayShieldAbsorbed(impact.Point);
                ShowExplosion(directHitEffectDiameter);
                return;
            }

            // An impact can be either a health target OR terrain.
            // A direct hit never calls ApplyDestruction.
            if (impact.Health != null)
            {
                string targetName = impact.Health.gameObject.name;
                impact.Health.ApplyDamage(damage);
                GameAudio.PlayCannonDirectHit(impact.Point, Mathf.Max(1, sourceLevel));
                Debug.Log($"[Cannon Direct Hit] {owner} -> {targetName} | Lv.{currentLevel} | Damage: {damage} | Removed: 0px");
                ShowExplosion(directHitEffectDiameter);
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

            Debug.Log(
                $"[Cannon Impact] {owner} | " +
                $"Lv.{currentLevel} | " +
                $"Damage: {damage} | " +
                $"Radius: {explosionRadius:F2} | " +
                $"Removed: {removedPixels}px");

            GameAudio.PlayCannonTerrainImpact(impact.Point, Mathf.Max(1, currentLevel));
            ShowExplosion(explosionRadius * 2f);
        }

        internal void PlayImpactOnly(float diameter)
        {
            rb.simulated = false;
            ShowExplosion(diameter);
        }

        private void ShowExplosion(float effectDiameter)
        {
            if (!replicaShot && online) online.SendShot(this,BattleShotPhase.Impact,effectDiameter);
            if (visual != null)
            {
                float diameter =
                    Mathf.Max(0.01f, effectDiameter);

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
