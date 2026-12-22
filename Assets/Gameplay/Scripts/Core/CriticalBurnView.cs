using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PirateGame.Gameplay
{
    internal sealed class CriticalBurnView
    {
        [Serializable]
        internal sealed class Settings
        {
            [Min(1f)] public float flameFramesPerSecond = 12f;
            [Min(.05f)] public float flameScale = .70f;
            [Min(.08f)] public float smokeInterval = .47f;
            [Min(.01f)] public float smokeRiseSpeed = .77f;
            [Min(.05f)] public float smokeStartScale = .34f;
            [Min(.05f)] public float smokeEndScale = .92f;
            [Range(0f, 1f)] public float smokeOpacity = .82f;
            [Min(.1f)] public float smokeLifetime = 1.26f;
            [Min(.1f)] public float emberInterval = 1.18f;
        }

        internal sealed class Artwork : IDisposable
        {
            private const int Tile = 128;
            internal readonly Sprite[] Flame;
            internal readonly Sprite[] Smoke;
            internal Sprite Ember => Smoke[3];

            private Artwork(Texture2D flame, Texture2D smoke)
            {
                Flame = Slice(flame, 6, new Vector2(.5f, 27f / Tile), "Critical flame");
                Smoke = Slice(smoke, 4, Vector2.one * .5f, "Critical smoke");
                Ember.name = "Critical ember";
            }

            internal static Artwork Load()
            {
                var flame = Resources.Load<Texture2D>("CriticalBurn/Critical_Burn_Flame");
                var smoke = Resources.Load<Texture2D>("CriticalBurn/Critical_Burn_Smoke");
                return flame && smoke && flame.width == 6 * Tile && smoke.width == 4 * Tile &&
                    flame.height == Tile && smoke.height == Tile ? new Artwork(flame, smoke) : null;
            }

            private static Sprite[] Slice(Texture2D texture, int count, Vector2 pivot, string name)
            {
                var frames = new Sprite[count];
                for (int i = 0; i < count; i++)
                {
                    frames[i] = Sprite.Create(texture, new Rect(i * Tile, 0, Tile, Tile), pivot, Tile, 0, SpriteMeshType.FullRect);
                    frames[i].name = $"{name} {i + 1}";
                }
                return frames;
            }

            public void Dispose()
            {
                foreach (var frame in Flame) Object.Destroy(frame);
                foreach (var frame in Smoke) Object.Destroy(frame);
            }
        }

        private readonly BattleEffects effects;
        private readonly Settings settings;
        private readonly Artwork art;
        private readonly SpriteRenderer flame;
        private readonly int smokeOrder;
        // Tip in tile pixels, measured from the flame's (64, 101) paint anchor.
        private static readonly Vector2[] FlameTips =
        {
            new(4f, 70f), new(8f, 76f), new(6f, 72f), new(3f, 71f), new(-4f, 66f), new(4f, 66f)
        };
        private float started, nextSmoke, nextEmber;
        private int smokeIndex;

        internal CriticalBurnView(Transform parent, int healthBarOrder, BattleEffects effects, Settings settings, Artwork art)
        {
            this.effects = effects;
            this.settings = settings;
            this.art = art;
            smokeOrder = healthBarOrder - 3;
            flame = new GameObject("Critical burn flame").AddComponent<SpriteRenderer>();
            flame.transform.SetParent(parent, false);
            flame.sortingOrder = healthBarOrder - 2;
            flame.enabled = false;
        }

        internal void Present(Vector2 localAnchor)
        {
            float now = Time.time;
            if (!flame.enabled)
            {
                started = now;
                nextSmoke = now + .13f;
                nextEmber = now + .59f;
                flame.enabled = true;
            }
            flame.transform.localPosition = localAnchor;
            flame.transform.rotation = Quaternion.identity;
            flame.transform.localScale = Vector3.one * settings.flameScale;
            int frame = (int)((now - started) * settings.flameFramesPerSecond) % art.Flame.Length;
            flame.sprite = art.Flame[frame];

            if (Time.deltaTime <= 0f) return;
            Vector2 origin = flame.transform.TransformPoint(FlameTips[frame] / 128f);
            if (now >= nextSmoke)
            {
                int variant = smokeIndex;
                smokeIndex = (smokeIndex + 1) % 3;
                effects.EmitCriticalSmoke(origin, art.Smoke[variant], settings, variant, smokeOrder);
                nextSmoke = now + settings.smokeInterval * (variant == 1 ? 1.17f : .93f);
            }
            if (now >= nextEmber)
            {
                effects.EmitCriticalEmbers(origin, art.Ember, smokeOrder + 1);
                nextEmber = now + settings.emberInterval;
            }
        }

        internal void Stop()
        {
            if (flame) flame.enabled = false;
        }
    }
}
