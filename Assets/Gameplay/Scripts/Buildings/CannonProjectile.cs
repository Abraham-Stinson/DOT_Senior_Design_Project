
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

        [Header("Placeholder Explosion")]

        [SerializeField, Min(0.01f)]
        private float explosionDuration = 0.15f;

        [SerializeField, Min(0.01f)]
        private float directHitEffectDiameter = 0.25f;

        [SerializeField]
        private Color explosionColor =
            new Color(1f, 0.65f, 0.15f, 0.7f);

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

            sourceLevel = newSourceLevel;
            damage = Mathf.Max(0, newDamage);

            explosionRadius =
                Mathf.Max(0f, newExplosionRadius);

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

            Physics2D.SyncTransforms();

            bool collided = ballistics.Step(
                gameObject.scene,
                owner,
                ref position,
                ref velocity,
                gravity,
                collisionRadius,
                dt,
                out CannonBallistics.Impact impact);

            if (collided)
            {
                Explode(impact);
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

            // An impact can be either a health target OR terrain.
            // A direct hit never calls ApplyDestruction.
            if (impact.Health != null)
            {
                string targetName = impact.Health.gameObject.name;
                impact.Health.ApplyDamage(damage);
                Debug.Log($"[Cannon Direct Hit] {owner} -> {targetName} | Lv.{sourceLevel} | Damage: {damage} | Removed: 0px");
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
                $"Lv.{sourceLevel} | " +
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
