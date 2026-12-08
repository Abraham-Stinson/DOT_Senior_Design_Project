
using System.Collections.Generic;
using UnityEngine;
using PirateGame.Gameplay.Territory;

namespace PirateGame.Gameplay.Buildings
{
    public sealed class BuildingFootprint : MonoBehaviour
    {
        private static readonly HashSet<BuildingFootprint>
            activeBuildings = new();

        public static IReadOnlyCollection<BuildingFootprint>
            ActiveBuildings => activeBuildings;

        [SerializeField]
        private TerritoryOwner owner;

        [SerializeField]
        private Vector2 halfSize =
            new Vector2(0.3f, 0.3f);
        internal bool IsFloating { get; private set; }

        [Header("Grounding")]
        [SerializeField, Range(0f, 75f)] private float maximumSlope = 40f;
        [SerializeField, Range(.1f, 1f)] private float minimumGroundSupport = .65f;
        [SerializeField, Min(.01f)] private float groundContactTolerance = .06f;
        [SerializeField, Min(0f)] private float settlingSeconds = .20f;
        [SerializeField, Range(0f, .1f)] private float visualEmbedDepth = .045f;
        [SerializeField] private SpriteRenderer groundBaseVisual;

        public TerritoryOwner Owner => owner;
        public Vector2 HalfSize => halfSize;
        public Vector2 Center => transform.position;
        internal Vector2 GroundAnchor => transform.TransformPoint(0f, -halfSize.y, 0f);
        internal float MaximumSlope => maximumSlope;
        internal float MinimumGroundSupport => minimumGroundSupport;
        internal float GroundContactTolerance => groundContactTolerance;
        internal float SettlingSeconds => settlingSeconds;
        internal SpriteRenderer GroundBaseVisual => groundBaseVisual;

        internal void EmbedBase(SpriteRenderer visual)
        {
            if (!visual || !visual.sprite || visualEmbedDepth <= 0f) return;
            var part = visual.transform;
            // Keep the top seam fixed while extending the base downward.
            float height = visual.sprite.bounds.size.y;
            if (height <= 0f) return;
            Vector3 scale = part.localScale;
            float yChange = visualEmbedDepth / height;
            scale.y += yChange;
            part.localScale = scale;
            part.localPosition -= Vector3.up * (visual.sprite.bounds.max.y * yChange);
        }

        private void OnEnable()
        {
            activeBuildings.Add(this);
        }

        private void OnDisable()
        {
            activeBuildings.Remove(this);
        }

        private void OnDestroy()
        {
            activeBuildings.Remove(this);
        }

        public void Configure(
            TerritoryOwner newOwner,
            Vector2 newHalfSize) => Configure(newOwner, newHalfSize, false);

        internal void Configure(TerritoryOwner newOwner, Vector2 newHalfSize, bool floating)
        {
            owner = newOwner;
            halfSize = newHalfSize;
            IsFloating = floating;
        }

        public bool Overlaps(
            Vector2 position,
            Vector2 size) => Overlaps(position, size, Quaternion.identity);

        internal bool Overlaps(Vector2 position, Vector2 size, Quaternion rotation)
        {
            Vector2 delta = position - Center;
            Vector2 a = transform.right;
            Vector2 b = rotation * Vector2.right;
            Vector2 aUp = new Vector2(-a.y, a.x);
            Vector2 bUp = new Vector2(-b.y, b.x);
            float parallel = Mathf.Abs(Vector2.Dot(a, b));
            float cross = Mathf.Abs(Vector2.Dot(a, bUp));
            return Mathf.Abs(Vector2.Dot(delta, a)) < halfSize.x + size.x * parallel + size.y * cross &&
                Mathf.Abs(Vector2.Dot(delta, aUp)) < halfSize.y + size.x * cross + size.y * parallel &&
                Mathf.Abs(Vector2.Dot(delta, b)) < size.x + halfSize.x * parallel + halfSize.y * cross &&
                Mathf.Abs(Vector2.Dot(delta, bUp)) < size.y + halfSize.x * cross + halfSize.y * parallel;
        }
    }
}
