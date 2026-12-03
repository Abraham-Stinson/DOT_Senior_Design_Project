using UnityEngine;

namespace PirateGame.Gameplay
{
    // Small reusable sprite emitters for context, dust, sparks and critical feedback.
    internal sealed class WorldFeedback : MonoBehaviour
    {
        static Texture2D texture;
        static Sprite sprite;
        static int users;
        SpriteRenderer glow, flash;
        readonly SpriteRenderer[] motes = new SpriteRenderer[5];
        int order;
        bool ownsResource;

        internal static WorldFeedback Create(Transform parent, int order)
        {
            var root = new GameObject("World feedback");
            root.transform.SetParent(parent, false);
            var view = root.AddComponent<WorldFeedback>();
            view.order = order;
            if (!sprite)
            {
                const int size = 48;
                texture = new Texture2D(size, size) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float r = new Vector2((x + .5f) / size - .5f, (y + .5f) / size - .5f).magnitude;
                    float falloff = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.16f, .5f, r));
                    pixels[y * size + x] = new(255, 255, 255, (byte)(255 * (1 - falloff)));
                }
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new(.5f, .5f), size);
            }
            users++;
            view.ownsResource = true;
            return view;
        }

        SpriteRenderer Make(string name, int depth)
        {
            var item = new GameObject(name).AddComponent<SpriteRenderer>();
            item.transform.SetParent(transform, false);
            item.sprite = sprite;
            item.sortingOrder = depth;
            return item;
        }

        internal void Present(bool focus, bool docked, bool constructing, bool critical, bool damaged, bool upgraded)
        {
            if (focus && !glow) glow = Make("Focus halo", 8);
            if (glow)
            {
                glow.enabled = focus;
                glow.color = new(.43f, .98f, .54f, docked ? .48f : .35f);
                glow.transform.localScale = Vector3.one * (docked ? 1.9f : 1.55f);
            }
            bool highlight = damaged || upgraded;
            if (highlight && !flash) flash = Make("Hit and completion glow", order);
            if (flash)
            {
                flash.enabled = highlight;
                flash.color = damaged ? new(1f,.58f,.48f,.50f) : new(1f,.89f,.50f,.55f);
                flash.transform.localScale = Vector3.one * (1.2f + .14f * Mathf.Sin(Time.time * 22));
            }
            for (int i = 0; i < motes.Length; i++)
            {
                if ((constructing || critical) && !motes[i]) motes[i] = Make("Dust, flame or smoke", order);
                if (!motes[i]) continue;
                motes[i].enabled = constructing || critical;
                if (!motes[i].enabled) continue;
                float t = Mathf.Repeat(Time.time * (critical ? 1.65f : 1.15f) + i * .22f, 1);
                bool smoke = critical && i >= 3;
                float x = Mathf.Sin(i * 32) * (constructing ? .2f + t * .38f : .13f);
                float y = constructing ? -.3f + .28f * t : (smoke ? .38f : .04f) + t * .42f;
                motes[i].transform.localPosition = new(x, y, 0);
                float size = .12f + .2f * t;
                motes[i].transform.localScale = new Vector3(size, critical && !smoke ? size * 1.65f : size, 1);
                Color color = constructing ? new(.84f,.72f,.55f) : smoke ? new(.19f,.22f,.24f) : new(1f,.51f + .4f * (1-t),.15f);
                color.a = (1 - t) * .7f;
                motes[i].color = color;
            }
        }

        internal void Sparkle(bool visible, Color color)
        {
            if (visible && !flash) flash = Make("Deposit sparkle", order);
            if (!flash) return;
            flash.enabled = visible;
            if (!visible) return;
            float t = Time.time * 3.8f + transform.position.x;
            color.a = .23f + .51f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(t)), 6);
            flash.color = color;
            flash.transform.localPosition = new(Mathf.Cos(t) * .16f, .18f + Mathf.Sin(t) * .08f, 0);
            flash.transform.localScale = new(.49f, .33f, 1);
        }

        void OnDestroy()
        {
            if (!ownsResource || --users != 0) return;
            Destroy(sprite);
            Destroy(texture);
            sprite = null;
            texture = null;
        }
    }
}
