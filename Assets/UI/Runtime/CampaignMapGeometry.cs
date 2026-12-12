using System;
using Newtonsoft.Json;
using UnityEngine;

namespace PirateGame.UI
{
    public sealed class CampaignMapGeometry : ScriptableObject
    {
        [SerializeField] private TextAsset world, levelNodes, cameraBounds, seaRoute;
        [SerializeField] private Vector2 shipStartPixels;
        [SerializeField] private float shipStartAngle, shipStartArcPixels;

        [Serializable] public sealed class Level
        {
            public string id, name, initial_state, gameplay_scene;
            public int sequence;
            public float[] position_px;
            public float arc_distance_px, spline_t;
            public float[] approach_interval_px, retention_interval_px;

            public Vector2 Pixels => Point(position_px);
            public bool Playable => initial_state == "open" && !string.IsNullOrEmpty(gameplay_scene);
            public bool CanApproach(float routeDistance) => Playable && InRange(approach_interval_px, routeDistance);
            public bool CanRetain(float routeDistance) => InRange(retention_interval_px, routeDistance) || CanApproach(routeDistance);

            private static bool InRange(float[] interval, float distance) => interval?.Length == 2 &&
                distance >= interval[0] && distance <= interval[1];
        }

        [Serializable] private sealed class World
        {
            public float[] world_size_px, camera_size_px;
            public UnitMapping unity_map_space;
        }
        [Serializable] private sealed class UnitMapping { public float pixels_per_unit; }
        [Serializable] private sealed class LevelFile { public Level[] levels; }
        [Serializable] private sealed class CameraFile
        {
            public Bounds center_limits_px;
            public Frame[] example_frames;
            public float[] following_offset_px, safe_rect_screen_px;
        }
        [Serializable] private sealed class Bounds { public float[] min, max; }
        [Serializable] private sealed class Frame { public string id; public float[] rect_px; }

        private World worldData;
        private LevelFile levelData;
        private CameraFile cameraData;
        private CampaignSeaRoute route;
        public bool TryInitialize()
        {
            if (route != null) return true;
            try
            {
                var worldCandidate = Read<World>(world);
                var levelsCandidate = Read<LevelFile>(levelNodes);
                var cameraCandidate = Read<CameraFile>(cameraBounds);
                if (!HasValues(worldCandidate.world_size_px, 2) || !HasValues(worldCandidate.camera_size_px, 2) ||
                    Point(worldCandidate.world_size_px).x <= 0 || Point(worldCandidate.world_size_px).y <= 0 ||
                    Point(worldCandidate.camera_size_px).x <= 0 || Point(worldCandidate.camera_size_px).y <= 0 ||
                    !(worldCandidate.unity_map_space?.pixels_per_unit > 0) ||
                    !HasValues(cameraCandidate.center_limits_px?.min, 2) ||
                    !HasValues(cameraCandidate.center_limits_px?.max, 2) ||
                    !HasValues(cameraCandidate.following_offset_px, 2) ||
                    !HasValues(cameraCandidate.safe_rect_screen_px, 4) ||
                    cameraCandidate.example_frames == null ||
                    Array.Exists(cameraCandidate.example_frames, frame => frame == null || !HasValues(frame.rect_px, 4)) ||
                    levelsCandidate.levels == null || levelsCandidate.levels.Length == 0 ||
                    Array.Exists(levelsCandidate.levels, level => level == null || !HasValues(level.position_px, 2)) ||
                    Array.Find(cameraCandidate.example_frames, frame => frame.id == levelsCandidate.levels[0].id) == null)
                    throw new FormatException("World, camera or level metadata is incomplete.");

                var routeCandidate = new CampaignSeaRoute(Source(seaRoute));
                if (shipStartArcPixels < 0 || shipStartArcPixels > routeCandidate.Length)
                    throw new FormatException("Ship start distance is outside the route.");

                worldData = worldCandidate;
                levelData = levelsCandidate;
                cameraData = cameraCandidate;
                route = routeCandidate;
                return true;
            }
            catch (Exception error) when (error is JsonException or FormatException)
            {
                Debug.LogError($"Campaign metadata initialization failed for {name}: {error.Message}", this);
                return false;
            }
        }

        private static T Read<T>(TextAsset asset) where T : class =>
            JsonConvert.DeserializeObject<T>(Source(asset)) ?? throw new FormatException($"{asset.name} has no metadata.");
        private static string Source(TextAsset asset) =>
            asset ? asset.text : throw new FormatException("A Campaign metadata TextAsset is missing.");
        private static bool HasValues(float[] values, int length) => values?.Length == length &&
            !Array.Exists(values, value => float.IsNaN(value) || float.IsInfinity(value));

        private void EnsureInitialized()
        {
            if (!TryInitialize()) throw new InvalidOperationException("Campaign metadata is unavailable.");
        }

        private World WorldData { get { EnsureInitialized(); return worldData; } }
        private CameraFile CameraData { get { EnsureInitialized(); return cameraData; } }
        public Level[] Levels { get { EnsureInitialized(); return levelData.levels; } }
        public Vector2 WorldSize => Point(WorldData.world_size_px);
        public Vector2 ViewportSize => Point(WorldData.camera_size_px);
        public Vector2 ShipStartPixels => shipStartPixels;
        public float ShipStartAngle => shipStartAngle;
        public float ShipStartArcPixels => shipStartArcPixels;
        public TextAsset SeaRoute => seaRoute;
        public CampaignSeaRoute Route { get { EnsureInitialized(); return route; } }
        public Vector2 CameraFollowOffset => Point(CameraData.following_offset_px);
        public Rect CameraSafeArea
        {
            get
            {
                var safe = CameraData.safe_rect_screen_px;
                return Rect.MinMaxRect(safe[0], safe[1], safe[2], safe[3]);
            }
        }

        public Vector2 ToMapLocal(Vector2 pixels) => new Vector2(pixels.x, WorldSize.y - pixels.y) - WorldSize * .5f;
        public Vector2 ToWorldUnits(Vector2 pixels) => ToMapLocal(pixels) / WorldData.unity_map_space.pixels_per_unit;

        public Vector2 CameraCenter(string levelId)
        {
            var frame = Array.Find(CameraData.example_frames, item => item.id == levelId);
            return new Vector2((frame.rect_px[0] + frame.rect_px[2]) * .5f, (frame.rect_px[1] + frame.rect_px[3]) * .5f);
        }

        public Vector2 ClampCamera(Vector2 center)
        {
            var limit = CameraData.center_limits_px;
            return new Vector2(Mathf.Clamp(center.x, limit.min[0], limit.max[0]), Mathf.Clamp(center.y, limit.min[1], limit.max[1]));
        }

        private static Vector2 Point(float[] values) => new Vector2(values[0], values[1]);
    }
}
