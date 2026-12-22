using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PirateGame.Gameplay
{
    // All particles are owned by the battle viewport. Nothing survives a scene reload.
    internal sealed class BattleEffects : IDisposable
    {
        internal enum Cue { Muzzle, Trail, TerrainDust, Hit, Shield, Construction, BalloonOpen, Demolition, Headquarters, BalloonBurst, Water, Wake }
        private enum Shape { Puff, Ring, Shard, Flare }

        [Serializable]
        internal struct Burst
        {
            [Min(.01f)] public float duration;
            [Range(0, 2)] public float intensity;
            public Burst(float duration, float intensity = 1f) =>
                (this.duration, this.intensity) = (duration, intensity);
        }

        [Serializable]
        internal sealed class Settings
        {
            public Burst muzzleFlash = new(.105f), muzzle = new(.42f);
            public Burst shellTrail = new(.23f), impactFlash = new(.11f), terrainDust = new(.59f);
            public Burst buildingHit = new(.19f), shieldContact = new(.27f);
            public Burst construction = new(.43f), balloonOpening = new(.29f);
            public Burst demolition = new(.83f), headquarters = new(.98f), balloonBurst = new(.32f);
            public Burst water = new(.40f), tenderWake = new(.50f);
            public Burst cannonContactFlash = new(.126f), cannonContactSparks = new(.19f), cannonContactSmoke = new(.46f);
            public CriticalBurnView.Settings criticalBurn = new();
            [Min(.05f)] public float cannonContactWidth = .60f;
            [Min(.03f)] public float shellTrailInterval = .073f;
        }

        private struct Particle
        {
            public SpriteRenderer renderer;
            public Vector2 position, velocity, size;
            public Color color;
            public float age, life, growth, gravity, spin;
        }

        private struct CannonHit
        {
            public SpriteRenderer renderer;
            public float age, duration;
            public int startedFrame;
        }

        private const int Capacity = 144;
        private const int HitCell = 256;
        private const int HitColumns = 4;
        private const string HitSheetResource = "Cannon_Building_Hit";
        private const int HitFrameCount = 7;
        // The two fully lit frames have a maximum horizontal painted span of 115 pixels.
        private const float HitPeakPixels = 115f;
        // Both the projectile (15) and world health bar (19+) stay above flight smoke.
        private const int FlightOrder = 14;
        private static readonly Color Dust = new(.79f, .63f, .44f, .69f);
        private static readonly Color SandLight = new(.92f, .77f, .54f, .75f);
        private static readonly Color Flame = new(1f, .48f, .14f, .97f);
        private static readonly Color HotCore = new(1f, .97f, .77f, 1f);
        private static readonly Color Spark = new(1f, .82f, .44f, .97f);
        private static readonly Color Water = new(.70f, .91f, 1f, .85f);
        private readonly List<Particle> live = new(Capacity);
        private readonly List<CannonHit> cannonHits = new();
        private readonly Sprite[] cannonHitFrames;
        private readonly Stack<SpriteRenderer> free = new();
        private readonly Sprite[] sprites = new Sprite[4];
        private readonly GameObject root;
        private readonly Settings settings;
        private readonly System.Random random = new();
        private Texture2D atlas;
        private CriticalBurnView.Artwork criticalArt;
        private bool triedCriticalArt;

        internal BattleEffects(Transform parent, Settings settings)
        {
            this.settings = settings;
            root = new GameObject("Battle VFX");
            root.transform.SetParent(parent, false);
            var sheet = Resources.Load<Texture2D>(HitSheetResource);
            if (!sheet || sheet.width != HitColumns * HitCell || sheet.height != 2 * HitCell) return;
            cannonHitFrames = new Sprite[HitFrameCount];
            for (int i = 0; i < cannonHitFrames.Length; i++)
            {
                int x = i % HitColumns * HitCell;
                int y = sheet.height - (i / HitColumns + 1) * HitCell;
                var sprite = Sprite.Create(sheet, new Rect(x, y, HitCell, HitCell),
                    new Vector2(117f / HitCell, .5f), HitPeakPixels, 0, SpriteMeshType.FullRect);
                sprite.name = $"Cannon building hit {i + 1}";
                cannonHitFrames[i] = sprite;
            }
        }

        internal static bool HasCannonBuildingHit(Scene scene) => For(scene) != null;

        internal static bool PlayCannonBuildingHit(Scene scene, Vector2 point, Vector2 outward, float severity)
        {
            var effects = For(scene);
            if (effects == null) return false;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null ||
                effects.cannonHits.Count >= Capacity) return true;
            effects.EmitCannonContact(point, outward.sqrMagnitude > .0001f ? outward.normalized : Vector2.up, Mathf.Clamp01(severity));
            return true;
        }

        internal static CriticalBurnView CreateCriticalBurn(Transform parent, int healthBarOrder)
        {
            var effects = For(parent.gameObject.scene);
            if (effects == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            if (!effects.triedCriticalArt)
            {
                effects.triedCriticalArt = true;
                effects.criticalArt = CriticalBurnView.Artwork.Load();
            }
            return effects.criticalArt == null ? null :
                new CriticalBurnView(parent, healthBarOrder, effects, effects.settings.criticalBurn, effects.criticalArt);
        }

        internal void EmitCriticalSmoke(Vector2 origin, Sprite artwork, CriticalBurnView.Settings style, int variant, int order)
        {
            float scale = Mathf.Max(.05f, style.smokeStartScale);
            float growth = Mathf.Max(0f, style.smokeEndScale / scale - 1f);
            Vector2 drift = new(.11f + (variant - 1) * .075f, style.smokeRiseSpeed);
            Add(Shape.Puff, origin, drift, Vector2.one * scale, new Color(1f, 1f, 1f, style.smokeOpacity),
                new Burst(style.smokeLifetime), 1f, -.06f, growth, (variant - 1) * 11f, 10f - 9f * variant,
                order: order, artwork: artwork, name: "Critical burn smoke");
        }

        internal void EmitCriticalEmbers(Vector2 origin, Sprite artwork, int order)
        {
            Add(Shape.Shard, origin, new Vector2(-.23f, .64f), Vector2.one * .22f, Color.white,
                new Burst(.39f), 1f, .31f, -.45f, -24f, 90f, order: order, artwork: artwork, name: "Critical burn ember");
            Add(Shape.Shard, origin, new Vector2(.24f, .82f), Vector2.one * .19f, Color.white,
                new Burst(.48f), 1f, .31f, -.45f, 29f, -110f, order: order, artwork: artwork, name: "Critical burn ember");
        }

        private void EmitCannonContact(Vector2 point, Vector2 outward, float severity)
        {
            Burst flash = settings.cannonContactFlash;
            float width = settings.cannonContactWidth * Mathf.Lerp(.51f, 1.79f, severity);
            if (cannonHitFrames == null)
                Flash(point, outward, new(width, width * .76f), flash, 1f, order: 17);
            else if (flash.intensity > 0f && flash.duration > 0f)
            {
                var renderer = AcquireRenderer();
                renderer.name = "Cannon building hit";
                renderer.sprite = cannonHitFrames[0];
                renderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01(flash.intensity));
                renderer.sortingOrder = 18; // Below the health bar.
                float angle = Mathf.Atan2(outward.y, outward.x) * Mathf.Rad2Deg;
                renderer.transform.SetPositionAndRotation(point, Quaternion.Euler(0f, 0f, angle));
                renderer.transform.localScale = Vector3.one * width * Mathf.Sqrt(flash.intensity);
                renderer.enabled = true;
                cannonHits.Add(new CannonHit { renderer = renderer, duration = flash.duration, startedFrame = Time.frameCount });
            }

            int count = 2 + Mathf.RoundToInt(severity * 7f);
            float particleSize = Mathf.Lerp(.63f, 1.48f, severity);
            for (int i = 0; i < count; i++)
            {
                float spread = Mathf.Lerp(-43f, 43f, (i + Random01()) / count);
                Vector2 ray = Quaternion.Euler(0f, 0f, spread) * outward;
                Add(Shape.Shard, point, ray * (1.7f + 1.4f * Random01()) * particleSize, new Vector2(.14f, .047f) * particleSize,
                    Color.Lerp(Flame, HotCore, Random01()), settings.cannonContactSparks,
                    .80f + .20f * Random01(), 2.4f, -.48f, Mathf.Atan2(ray.y, ray.x) * Mathf.Rad2Deg, 0f);
            }

            count = 2 + Mathf.RoundToInt(severity * 5f);
            for (int i = 0; i < count; i++)
            {
                float spread = Mathf.Lerp(-32f, 32f, (i + Random01()) / count);
                Vector2 ray = Quaternion.Euler(0f, 0f, spread) * outward;
                var tint = i % 2 == 0 ? new Color(.27f, .22f, .24f, .77f) : new Color(.51f, .42f, .41f, .69f);
                float size = (.24f + .14f * Random01()) * particleSize;
                Add(Shape.Puff, point, ray * (.52f + .48f * Random01()) * particleSize, new(size, size * .82f),
                    tint, settings.cannonContactSmoke, .77f + .23f * Random01(), -.35f, .85f,
                    Random01() * 360f, 24f * (Random01() - .5f), delay: .048f + .012f * i, order: 16);
            }
        }

        internal static void Play(Scene scene, Cue cue, Vector2 point, Vector2 direction = default, float scale = 1f)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            For(scene)?.Emit(cue, point, direction, scale);
        }

        internal static float ShellTrailInterval(Scene scene) => For(scene)?.settings.shellTrailInterval ?? .073f;

        private static BattleEffects For(Scene scene)
        {
            var camera = Camera.main;
            return camera && camera.gameObject.scene == scene && camera.TryGetComponent<BattleViewport>(out var view)
                ? view.Effects : null;
        }

        private void Emit(Cue cue, Vector2 p, Vector2 direction, float scale)
        {
            Vector2 forward = direction.sqrMagnitude > .0001f ? direction.normalized : Vector2.up;
            switch (cue)
            {
                case Cue.Muzzle:
                    Flash(p + forward * .24f, forward, new(.95f, .39f), settings.muzzleFlash, scale, order: FlightOrder - 1);
                    Spray(Shape.Puff, p + forward * .12f, forward, new Color(.53f, .48f, .43f, .76f),
                        5, .32f, 1.45f, settings.muzzle, scale, delay: .055f, order: FlightOrder);
                    break;
                case Cue.Trail:
                    Add(Shape.Puff, p, -forward * .12f, new(.21f, .135f), new Color(.39f, .37f, .35f, .52f),
                        settings.shellTrail, 1f, -.12f, .6f, Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg,
                        0f, order: FlightOrder);
                    break;
                case Cue.TerrainDust:
                    Flash(p + forward * .10f, forward, new(.88f, .72f), settings.impactFlash, scale);
                    Spray(Shape.Puff, p + forward * .07f, forward, SandLight, 8, .42f, 1.68f,
                        settings.terrainDust, scale, delay: .058f);
                    break;
                case Cue.Hit:
                    Mark(Shape.Ring, p, Vector2.right, Spark, new(.24f, .24f), settings.buildingHit, scale);
                    Spray(Shape.Shard, p, Vector2.up, Spark, 5, .09f, 1.9f, settings.buildingHit, scale);
                    break;
                case Cue.Shield:
                    Mark(Shape.Ring, p, new(forward.y, -forward.x), new Color(.65f, .95f, 1f, .94f),
                        new(.64f, .26f), settings.shieldContact, scale);
                    Spray(Shape.Shard, p, forward, Water, 4, .065f, 1.35f, settings.shieldContact, scale);
                    break;
                case Cue.Construction:
                    ConstructionDust(p, scale);
                    break;
                case Cue.BalloonOpen:
                    Spray(Shape.Puff, p, Vector2.up, new Color(.95f, .91f, .80f, .67f),
                        4, .25f, 1.15f, settings.balloonOpening, scale);
                    break;
                case Cue.Demolition:
                    Destruction(p, settings.demolition, 1.20f, 8);
                    break;
                case Cue.Headquarters:
                    Destruction(p, settings.headquarters, 1.9f, 11);
                    break;
                case Cue.BalloonBurst:
                    Destruction(p, settings.balloonBurst, .58f, 4);
                    break;
                case Cue.Water:
                    Mark(Shape.Ring, p, Vector2.right, Water, new(.82f, .20f), settings.water, scale);
                    Spray(Shape.Puff, p, Vector2.up, Water, 7, .11f, 1.8f, settings.water, scale);
                    break;
                case Cue.Wake:
                    float lift = (Random01() - .47f) * .22f;
                    Add(Shape.Puff, p, forward * .24f + Vector2.up * lift, new Vector2(.46f, .38f) * scale,
                        new Color(.94f, .95f, .92f, .86f * Mathf.Clamp01(scale)), settings.tenderWake,
                        .86f + .14f * Random01(), -.12f, .76f, Random01() * 360f, 0f, order: FlightOrder);
                    break;
            }
        }

        private void Destruction(Vector2 p, Burst burst, float scale, int count)
        {
            Flash(p, Vector2.right, new(1.44f, 1.25f), burst, scale, .155f);
            Spray(Shape.Shard, p, Vector2.up, new Color(.39f, .26f, .16f),
                count, .20f, 2.7f, burst, scale, delay: .032f);
            Spray(Shape.Puff, p, Vector2.up, new Color(.25f, .19f, .19f, .75f), count,
                .57f, 1.35f, burst, scale, delay: .13f, order: 16);
        }

        private void Flash(Vector2 p, Vector2 direction, Vector2 size, Burst burst, float scale,
            float life = 1f, int order = 17)
        {
            Mark(Shape.Flare, p, direction, Flame, size, burst, scale, life, order);
            Mark(Shape.Flare, p - direction * (.11f * scale), direction, HotCore,
                size * .58f, burst, scale, life * .82f, order + 1);
        }

        private void ConstructionDust(Vector2 p, float width)
        {
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 5; i++)
            {
                float across = (i + .5f) / 5f;
                Vector2 center = p + new Vector2(side * across * width * .48f, .045f + .04f * Random01());
                Vector2 drift = new(side * (.25f + across * 1.35f), .25f + .30f * Random01());
                var size = new Vector2(width * (.55f + .24f * Random01()), .31f + .20f * Random01());
                Add(Shape.Puff, center, drift, size, Color.Lerp(Dust, SandLight, Random01()), settings.construction,
                    .82f + .18f * Random01(), -.18f, .63f, 0f, 0f);
            }
        }

        private void Mark(Shape shape, Vector2 p, Vector2 direction, Color color, Vector2 size,
            Burst burst, float scale, float life = 1f, int order = 17)
        {
            Add(shape, p, Vector2.zero, size * scale, color, burst, life, 0f, shape == Shape.Ring ? 1.35f : .65f,
                Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg, 0f, order: shape == Shape.Ring ? 25 : order);
        }

        private void Spray(Shape shape, Vector2 p, Vector2 direction, Color tint, int count,
            float size, float speed, Burst burst, float scale, float delay = 0f, int order = 17)
        {
            bool fragments = shape == Shape.Shard;
            bool sprayWater = tint == Water && !fragments;
            float cone = fragments || sprayWater ? 80f : 67f;
            for (int i = 0; i < count; i++)
            {
                float angle = (Random01() * 2f - 1f) * cone;
                var velocity = (Vector2)(Quaternion.Euler(0f, 0f, angle) * direction) * (speed * scale * (.48f + Random01() * .52f));
                float width = size * scale * (.72f + Random01() * .56f);
                Add(shape, p, velocity, new Vector2(width, width * (fragments ? .72f : 1f)), tint, burst,
                    .64f + Random01() * .36f, fragments || sprayWater ? 6f : -.45f,
                    fragments || sprayWater ? -.23f : .94f, Random01() * 360f, fragments ? 540f * (Random01() - .5f) : 0f,
                    delay, order);
            }
        }

        private void Add(Shape shape, Vector2 p, Vector2 velocity, Vector2 size, Color color, Burst burst,
            float life, float gravity, float growth, float rotation, float spin, float delay = 0f, int order = 17,
            Sprite artwork = null, string name = "VFX particle")
        {
            if (live.Count >= Capacity || burst.intensity <= 0f || burst.duration <= 0f || size.x <= 0f) return;
            if (!artwork && !atlas) CreateSprites();
            var renderer = AcquireRenderer();
            renderer.name = name;
            renderer.sprite = artwork ? artwork : sprites[(int)shape];
            renderer.sortingOrder = order;
            renderer.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, 0f, rotation));
            size *= Mathf.Sqrt(burst.intensity);
            renderer.transform.localScale = new Vector3(size.x, size.y, 1f);
            color.a = Mathf.Clamp01(color.a * burst.intensity);
            renderer.color = color;
            renderer.enabled = delay <= 0f;
            live.Add(new Particle { renderer = renderer, position = p, velocity = velocity, size = size, color = color,
                age = -delay, life = burst.duration * life, gravity = gravity, growth = growth, spin = spin });
        }

        private SpriteRenderer AcquireRenderer()
        {
            if (free.TryPop(out var renderer)) return renderer;
            var item = new GameObject("VFX particle", typeof(SpriteRenderer));
            item.transform.SetParent(root.transform, false);
            return item.GetComponent<SpriteRenderer>();
        }

        internal void Tick(float dt)
        {
            for (int i = cannonHits.Count - 1; i >= 0; i--)
            {
                var hit = cannonHits[i];
                if (hit.startedFrame == Time.frameCount) continue;
                hit.age += dt;
                int frame = (int)(hit.age / hit.duration * HitFrameCount);
                if (frame >= HitFrameCount)
                {
                    hit.renderer.enabled = false;
                    free.Push(hit.renderer);
                    cannonHits[i] = cannonHits[cannonHits.Count - 1];
                    cannonHits.RemoveAt(cannonHits.Count - 1);
                    continue;
                }
                hit.renderer.sprite = cannonHitFrames[frame];
                cannonHits[i] = hit;
            }

            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                float previousAge = p.age;
                p.age += dt;
                if (p.age < 0f)
                {
                    live[i] = p;
                    continue;
                }
                if (p.age >= p.life)
                {
                    p.renderer.enabled = false;
                    free.Push(p.renderer);
                    live[i] = live[live.Count - 1];
                    live.RemoveAt(live.Count - 1);
                    continue;
                }
                float t = p.age / p.life;
                float step = p.age - Mathf.Max(previousAge, 0f);
                p.velocity.y -= p.gravity * step;
                p.position += p.velocity * step;
                var piece = p.renderer.transform;
                piece.position = p.position;
                piece.Rotate(0f, 0f, p.spin * step);
                float size = 1f + p.growth * t;
                piece.localScale = new Vector3(p.size.x * size, p.size.y * size, 1f);
                var color = p.color;
                color.a *= p.renderer.sprite == sprites[(int)Shape.Flare] ? (1f - t) * (1f - t) : 1f - t * t;
                p.renderer.color = color;
                p.renderer.enabled = true;
                live[i] = p;
            }
        }

        private float Random01() => (float)random.NextDouble();

        private void CreateSprites()
        {
            const int side = 32;
            atlas = new Texture2D(side * sprites.Length, side, TextureFormat.RGBA32, false)
            {
                name = "Shared battle particles", wrapMode = TextureWrapMode.Clamp
            };
            var colors = new Color32[atlas.width * side];
            for (int i = 0; i < sprites.Length; i++)
            {
                for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    var point = (new Vector2(x + .5f, y + .5f) / side - Vector2.one * .5f) * 2f;
                    float radius = point.magnitude;
                    float angle = Mathf.Atan2(point.y, point.x);
                    float alpha = (Shape)i switch
                    {
                        Shape.Ring => 1f - Mathf.Clamp01(Mathf.Abs(radius - .73f) / .16f),
                        Shape.Shard => Mathf.Clamp01((.84f - Mathf.Abs(point.x + .25f * point.y) - .75f * Mathf.Abs(point.y)) * 16f),
                        Shape.Flare => Mathf.Clamp01((.51f + .42f * Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 3f)), 6f) - radius) * 18f),
                        _ => 1f - Mathf.SmoothStep(.19f, 1f, radius / (.94f + .055f * Mathf.Cos(angle * 5f)))
                    };
                    colors[y * atlas.width + i * side + x] = new Color32(255, 255, 255, (byte)(255f * alpha));
                }
            }
            atlas.SetPixels32(colors);
            atlas.Apply(false, true);
            for (int i = 0; i < sprites.Length; i++)
            {
                sprites[i] = Sprite.Create(atlas, new Rect(i * side, 0f, side, side), Vector2.one * .5f, side,
                    0, SpriteMeshType.FullRect);
                sprites[i].name = $"Battle VFX {(Shape)i}";
            }
        }

        public void Dispose()
        {
            if (root) UnityEngine.Object.Destroy(root);
            foreach (var sprite in sprites)
                if (sprite) UnityEngine.Object.Destroy(sprite);
            if (cannonHitFrames != null)
                foreach (var sprite in cannonHitFrames)
                    if (sprite) UnityEngine.Object.Destroy(sprite);
            criticalArt?.Dispose();
            if (atlas) UnityEngine.Object.Destroy(atlas);
        }
    }
}
