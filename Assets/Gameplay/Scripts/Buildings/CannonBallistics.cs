using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using PirateGame.Gameplay.Terrain;
using PirateGame.Gameplay.Territory;
using PirateGame.Gameplay.Combat;

namespace PirateGame.Gameplay.Buildings
{
    public sealed class CannonBallistics
    {
        public struct Impact
        {
            public DestructibleTerrain Terrain;
            public CombatHealth Health;
            public ShieldLayer Layer;
            public Vector2 Point;
            public Vector2 ProjectileCenter;
        }

        private readonly List<RaycastHit2D> castResults = new(16);
        private readonly List<Collider2D> overlapResults = new(16);
        private ContactFilter2D filter;

        public CannonBallistics()
        {
            filter = new ContactFilter2D();
            filter.SetLayerMask(Physics2D.AllLayers);
            // Combat hitboxes are triggers; terrain is not.
            filter.useTriggers = true;
        }

        // Retain the original terrain-only overload for any older callers.
        public bool Step(Scene scene, ref Vector2 position, ref Vector2 velocity,
            Vector2 gravity, float collisionRadius, float deltaTime, out Impact impact)
        {
            return Step(scene, TerritoryOwner.None, ref position, ref velocity,
                gravity, collisionRadius, deltaTime, out impact);
        }

        public bool Step(Scene scene, TerritoryOwner owner,
            ref Vector2 position, ref Vector2 velocity, Vector2 gravity,
            float collisionRadius, float deltaTime, out Impact impact)
        {
            velocity += gravity * deltaTime;
            Vector2 next = position + velocity * deltaTime;

            if (TryFindImpact(scene, owner, position, next, collisionRadius, out impact))
            {
                position = impact.ProjectileCenter;
                return true;
            }

            position = next;
            return false;
        }

        // A null preview set means real simulation. A non-null set records
        // virtual breaks across the whole predicted trajectory, without mutation.
        public bool StepShielded(Scene scene, TerritoryOwner owner,
            ref Vector2 position, ref Vector2 velocity, Vector2 gravity,
            float baseRadius, float deltaTime, ref int level,
            HashSet<ShieldLayer> previewBroken, out Impact impact)
        {
            velocity += gravity * deltaTime;
            Vector2 end = position + velocity * deltaTime;
            if (level <= 0) { impact = default; return true; }
            float radius = CannonProjectile.RadiusForLevel(baseRadius, level);
            if (!TryFindImpact(scene, owner, position, end, radius,
                out impact, true, previewBroken))
            {
                position = end;
                return false;
            }
            position = impact.ProjectileCenter;
            if (impact.Layer == null) return true;
            if (previewBroken != null) previewBroken.Add(impact.Layer);
            else if (!impact.Layer.TryBreak()) return true;
            if (previewBroken == null)
                Debug.Log($"[Cannon Shield Layer] {owner} L{level} -> L{level - 1}");
            level--;
            // Each contact ends this physics step. Real shots pause before the
            // next step; prediction skips that stationary time without mutation.
            return level == 0;
        }

        private bool TryFindImpact(Scene scene, TerritoryOwner owner,
            Vector2 from, Vector2 to, float radius, out Impact impact,
            bool includeShields = false, HashSet<ShieldLayer> previewBroken = null)
        {
            impact = default;
            radius = Mathf.Max(0.001f, radius);

            overlapResults.Clear();
            Physics2D.OverlapCircle(from, radius, filter, overlapResults);

            float nearest = float.PositiveInfinity;
            bool found = false;
            foreach (var collider in overlapResults)
            {
                if (!TryClassify(collider, scene, owner, out var candidate, includeShields, previewBroken))
                    continue;

                Vector2 point = collider.ClosestPoint(from);
                float distance = Vector2.Distance(point, from);
                if (!Prefer(candidate, impact, distance, nearest, found))
                    continue;

                candidate.Point = point;
                candidate.ProjectileCenter = from;
                impact = candidate;
                nearest = distance;
                found = true;
            }

            if (found)
                return true;

            Vector2 delta = to - from;
            float length = delta.magnitude;
            if (length < 0.000001f)
                return false;

            castResults.Clear();
            Physics2D.CircleCast(from, radius, delta / length, filter, castResults, length);

            nearest = float.PositiveInfinity;
            foreach (var hit in castResults)
            {
                if (!TryClassify(hit.collider, scene, owner, out var candidate, includeShields, previewBroken))
                    continue;

                if (!Prefer(candidate, impact, hit.distance, nearest, found))
                    continue;

                candidate.Point = hit.point;
                candidate.ProjectileCenter = hit.centroid;
                impact = candidate;
                nearest = hit.distance;
                found = true;
            }

            return found;
        }

        private static bool Prefer(Impact candidate, Impact current,
            float distance, float nearest, bool found)
        {
            if (!found) return true;
            const float epsilon = 0.00001f;
            if (distance < nearest - epsilon) return true;
            // If both surfaces are touched at effectively the same distance,
            // Prefer shield, then direct target, then terrain.
            return Mathf.Abs(distance - nearest) <= epsilon &&
                Priority(candidate) > Priority(current);
        }

        private static int Priority(Impact impact) => impact.Layer != null ? 2 : impact.Health != null ? 1 : 0;

        private static bool TryClassify(Collider2D collider, Scene scene,
            TerritoryOwner owner, out Impact impact, bool includeShields,
            HashSet<ShieldLayer> previewBroken)
        {
            impact = default;
            if (collider == null || collider.gameObject.scene != scene)
                return false;

            if (collider.isTrigger)
            {
                var layer = collider.GetComponent<ShieldLayer>();
                if (layer != null)
                {
                    if (!includeShields || !layer.IsIntact ||
                        (previewBroken != null && previewBroken.Contains(layer)) ||
                        !((owner == TerritoryOwner.Blue && layer.Owner == TerritoryOwner.Red) ||
                          (owner == TerritoryOwner.Red && layer.Owner == TerritoryOwner.Blue))) return false;
                    impact.Layer = layer;
                    return true;
                }
                var target = collider.GetComponentInParent<CombatTarget>();
                if (target == null || !target.isActiveAndEnabled ||
                    target.Hitbox != collider)
                    return false;

                var health = target.Health;
                if (health == null || !health.isActiveAndEnabled ||
                    health.IsDead || health.MaxHealth <= 0)
                    return false;

                // This prototype ignores all friendly targets.
                bool enemy = (owner == TerritoryOwner.Blue &&
                              health.Owner == TerritoryOwner.Red) ||
                             (owner == TerritoryOwner.Red &&
                              health.Owner == TerritoryOwner.Blue);
                if (!enemy) return false;

                impact.Health = health;
                return true;
            }

            var terrain = collider.GetComponentInParent<DestructibleTerrain>();
            if (terrain == null || !terrain.isActiveAndEnabled || terrain.Mask == null)
                return false;

            impact.Terrain = terrain;
            return true;
        }

        public static bool IsOutsideWorld(Vector2 point)
        {
            return point.y < -6.5f || point.x < -12f || point.x > 12f;
        }
    }
}
