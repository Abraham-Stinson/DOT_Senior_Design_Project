
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using PirateGame.Gameplay.Terrain;

namespace PirateGame.Gameplay.Buildings
{
    public sealed class CannonBallistics
    {
        public struct Impact
        {
            public DestructibleTerrain Terrain;
            public Vector2 Point;
            public Vector2 ProjectileCenter;
        }

        private readonly List<RaycastHit2D> castResults =
            new List<RaycastHit2D>(16);

        private readonly List<Collider2D> overlapResults =
            new List<Collider2D>(16);

        private ContactFilter2D filter;

        public CannonBallistics()
        {
            filter = new ContactFilter2D();

            filter.SetLayerMask(Physics2D.AllLayers);
            filter.useTriggers = false;
        }

        public bool Step(
            Scene scene,
            ref Vector2 position,
            ref Vector2 velocity,
            Vector2 gravity,
            float collisionRadius,
            float deltaTime,
            out Impact impact)
        {
            velocity += gravity * deltaTime;

            Vector2 nextPosition =
                position + velocity * deltaTime;

            if (TryFindImpact(
                scene,
                position,
                nextPosition,
                collisionRadius,
                out impact))
            {
                position = impact.ProjectileCenter;
                return true;
            }

            position = nextPosition;

            return false;
        }

        private bool TryFindImpact(
            Scene scene,
            Vector2 from,
            Vector2 to,
            float radius,
            out Impact impact)
        {
            impact = default;

            radius = Mathf.Max(0.001f, radius);

            // Handle projectiles starting inside terrain.

            overlapResults.Clear();

            Physics2D.OverlapCircle(
                from,
                radius,
                filter,
                overlapResults);

            float closestOverlap =
                float.PositiveInfinity;

            foreach (var collider in overlapResults)
            {
                DestructibleTerrain terrain =
                    GetTerrain(collider, scene);

                if (terrain == null)
                    continue;

                Vector2 point =
                    collider.ClosestPoint(from);

                float distance =
                    (point - from).sqrMagnitude;

                if (distance >= closestOverlap)
                    continue;

                closestOverlap = distance;

                impact = new Impact
                {
                    Terrain = terrain,
                    Point = point,
                    ProjectileCenter = from
                };
            }

            if (impact.Terrain != null)
                return true;

            // Sweep the projectile through the next step.

            Vector2 delta = to - from;
            float length = delta.magnitude;

            if (length < 0.000001f)
                return false;

            castResults.Clear();

            Physics2D.CircleCast(
                from,
                radius,
                delta / length,
                filter,
                castResults,
                length);

            float nearestDistance =
                float.PositiveInfinity;

            foreach (var hit in castResults)
            {
                DestructibleTerrain terrain =
                    GetTerrain(hit.collider, scene);

                if (terrain == null)
                    continue;

                if (hit.distance >= nearestDistance)
                    continue;

                nearestDistance = hit.distance;

                impact = new Impact
                {
                    Terrain = terrain,
                    Point = hit.point,
                    ProjectileCenter = hit.centroid
                };
            }

            return impact.Terrain != null;
        }

        private static DestructibleTerrain GetTerrain(
            Collider2D collider,
            Scene scene)
        {
            if (collider == null ||
                collider.isTrigger ||
                collider.gameObject.scene != scene)
            {
                return null;
            }

            DestructibleTerrain terrain =
                collider.GetComponentInParent
                    <DestructibleTerrain>();

            if (terrain == null ||
                !terrain.isActiveAndEnabled ||
                terrain.Mask == null)
            {
                return null;
            }

            return terrain;
        }

        public static bool IsOutsideWorld(Vector2 point)
        {
            return point.y < -6.5f ||
                   point.x < -12f ||
                   point.x > 12f;
        }
    }
}
