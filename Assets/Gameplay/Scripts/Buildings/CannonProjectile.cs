
using UnityEngine;
using UnityEngine.SceneManagement;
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

        [Header("Runtime State")]

        [SerializeField]
        private TerritoryOwner owner;

        [SerializeField] private int sourceLevel;
        [SerializeField] private int damage;
        [SerializeField] private float explosionRadius;
        [SerializeField] private bool hasExploded;

        private Rigidbody2D rb;
        private SpriteRenderer visual;

        private Vector2 position;
        private Vector2 velocity;
        private Vector2 gravity;

        private float remainingLifetime;
        private bool launched;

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
            if (launched || hasExploded)
                return;

            // Current gameplay prototype is local Editor only.
            if (!Application.isEditor ||
                SceneManager.sceneCount != 1 ||
                gameObject.scene !=
                    SceneManager.GetActiveScene() ||
                gameObject.scene.name != "Level_01")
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

            gravity =
                Physics2D.gravity * rb.gravityScale;

            remainingLifetime = lifetime;

            launched = true;
        }

        private void FixedUpdate()
        {
            if (!launched || hasExploded)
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
                Debug.Log($"[Cannon Shield] {owner} L{before} -> L{currentLevel}");
                if (currentLevel > 0) ApplyProjectileLevel();
            }

            if (collided)
            {
                Explode(impact);
                return;
            }

            if (impact.Layer != null && currentLevel > 0 && currentLevel < before)
            {
                rb.position = position;
                rb.linearVelocity = Vector2.zero;
                shieldPauseRemaining = Mathf.Max(dt, shieldHitPause);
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
                impact.Health.ApplyDamage(damage);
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
                Vector3 localPoint =
                    terrain.transform.InverseTransformPoint(
                        new Vector3(
                            impact.Point.x,
                            impact.Point.y,
                            terrain.transform.position.z));

                int pixelX = Mathf.FloorToInt(
                    localPoint.x *
                    TerrainMask.PixelsPerUnit);

                int pixelY = Mathf.FloorToInt(
                    localPoint.y *
                    TerrainMask.PixelsPerUnit);

                int pixelRadius = Mathf.Max(
                    1,
                    Mathf.RoundToInt(
                        explosionRadius *
                        TerrainMask.PixelsPerUnit));

                // Use the existing destruction gateway.
                removedPixels = terrain.ApplyDestruction(
                    pixelX,
                    pixelY,
                    pixelRadius);
            }

            Debug.Log(
                $"[Cannon Impact] {owner} | " +
                $"Lv.{currentLevel} | " +
                $"Damage: {damage} | " +
                $"Radius: {explosionRadius:F2} | " +
                $"Removed: {removedPixels}px");

            ShowExplosion(explosionRadius * 2f);
        }

        private void ShowExplosion(float effectDiameter)
        {
            if (visual != null)
            {
                float diameter =
                    Mathf.Max(0.01f, effectDiameter);

                transform.localScale = new Vector3(
                    diameter,
                    diameter,
                    1f);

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
