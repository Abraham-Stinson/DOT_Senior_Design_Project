using System.Collections.Generic;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Combat;
using UnityEngine;

namespace PirateGame.Gameplay.AI
{
    internal sealed class AiShotPlanner
    {
        private readonly CannonBallistics ballistics = new();
        private readonly HashSet<ShieldLayer> broken = new();
        private readonly System.Random random;
        private static readonly float[] ArcAngles = { 38f, 52f, 25f, 65f, 14f };

        internal AiShotPlanner(int seed) => random = new System.Random(seed);

        internal bool TrySolve(CannonTower tower, List<CombatTarget> targets, AiDifficultyProfile profile, out Vector2 aim)
        {
            aim = default;
            if (!tower.Muzzle || !tower.ProjectilePrefab || tower.MaxProjectileSpeed <= 0f) return false;
            float best = float.NegativeInfinity;
            for (int i = 0; i < Mathf.Min(targets.Count, profile.Targets); i++)
            {
                var target = targets[i];
                Vector2 center = target.Hitbox.bounds.center;
                for (int step = 9; step <= 105; step += 4)
                {
                    float dt = Time.fixedDeltaTime;
                    float flight = dt * step;
                    Vector2 drop = Gravity(tower) * (.5f * flight * (flight + dt));
                    Vector2 velocity = (center - (Vector2)tower.Muzzle.position - drop) / flight;
                    for (int j = 0; j < 2; j++)
                        velocity = (center - tower.MuzzleAtAngle(Angle(velocity)) - drop) / flight;
                    float speed = velocity.magnitude;
                    if (speed < tower.MinimumProjectileSpeed || speed > tower.MaxProjectileSpeed) continue;
                    var impact = Predict(tower, tower.MuzzleAtAngle(Angle(velocity)), velocity);
                    if (impact.Health != target.Health) continue;
                    float score = 100f - i * 9f - flight * 2;
                    if (score <= best) continue;
                    best = score;
                    aim = velocity / tower.MaxProjectileSpeed;
                }
            }
            if (aim == Vector2.zero && targets.Count > 0)
            {
                // A bounded fallback can remove terrain shielding the front line or an enemy support.
                Vector2 objective = targets[0].Hitbox.bounds.center;
                bool left = objective.x < tower.transform.position.x;
                foreach (float arc in ArcAngles)
                {
                    float angle = left ? 180f - arc : arc;
                    Vector2 direction = Quaternion.Euler(0, 0, angle) * Vector2.right;
                    var impact = Predict(tower, tower.MuzzleAtAngle(angle), direction * tower.MaxProjectileSpeed);
                    float score = ImpactScore(tower, impact, objective);
                    if (score <= best || score <= 0f) continue;
                    aim = direction;
                    best = score;
                }
            }
            if (aim == Vector2.zero) return false;

            float angleError = SignedError(profile.AngleError);
            float powerError = SignedError(profile.PowerError);
            aim = Vector2.ClampMagnitude((Vector2)(Quaternion.Euler(0, 0, angleError) * aim) * (1 + powerError), 1f);
            return true;
        }

        internal bool SafeToFire(CannonTower tower)
        {
            var impact = Predict(tower, tower.Muzzle.position, tower.CurrentAimVector * tower.MaxProjectileSpeed);
            return !impact.Terrain || !ThreatensFriendlySupport(tower, impact.Point);
        }

        internal static bool CouldReach(Vector2 origin, Vector2 target, float speed, float gravity)
        {
            if (speed <= 0 || gravity <= 0) return false;
            Vector2 delta = target - origin;
            float squared = speed * speed;
            return squared * squared >= gravity * (gravity * delta.x * delta.x + 2 * delta.y * squared);
        }

        private CannonBallistics.Impact Predict(CannonTower tower, Vector2 position, Vector2 velocity)
        {
            broken.Clear();
            int level = tower.CurrentLevel;
            var gravity = Gravity(tower);
            float step = Time.fixedDeltaTime;
            int limit = Mathf.CeilToInt(Mathf.Min(3f, tower.ProjectilePrefab.Lifetime) / step);
            for (int i = 0; i < limit; i++)
            {
                if (ballistics.StepShielded(tower.gameObject.scene, tower.Owner, ref position, ref velocity,
                    gravity, tower.ProjectilePrefab.CollisionRadius, step, ref level, broken, out var impact)) return impact;
                if (CannonProjectile.IsOutsideWorld(position)) break;
            }
            return default;
        }

        private static float ImpactScore(CannonTower tower, CannonBallistics.Impact impact, Vector2 objective)
        {
            if (impact.Health) return 75;
            if (impact.Layer) return 12;
            if (!impact.Terrain || ThreatensFriendlySupport(tower, impact.Point)) return 0;
            Vector2 origin = tower.Muzzle.position;
            float progress = Vector2.Distance(origin, objective) - Vector2.Distance(impact.Point, objective);
            return progress > 1.05f ? progress : 0;
        }

        private static bool ThreatensFriendlySupport(CannonTower tower, Vector2 point)
        {
            float radius = tower.ExplosionRadius + .3f;
            foreach (var building in BuildingFootprint.ActiveBuildings)
                if (building && building.Owner == tower.Owner && building.gameObject.scene == tower.gameObject.scene &&
                    !building.IsFloating && Vector2.Distance(point, building.GroundAnchor) < radius + building.HalfSize.x)
                    return true;
            return false;
        }

        private static Vector2 Gravity(CannonTower tower) =>
            Physics2D.gravity * tower.ProjectilePrefab.GetComponent<Rigidbody2D>().gravityScale;

        internal static float Angle(Vector2 vector) => Mathf.Atan2(vector.y, vector.x) * Mathf.Rad2Deg;
        private float SignedError(float max) => ((float)random.NextDouble() * 2 - 1) * max;
    }
}
