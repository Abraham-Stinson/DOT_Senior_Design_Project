using UnityEngine;

namespace PirateGame.Gameplay
{
    // Building-attached feedback. Emitted smoke fades in the battle's world-space pool.
    internal sealed class WorldFeedback : MonoBehaviour
    {
        static Texture2D texture;
        static Sprite sprite;
        static int users;
        SpriteRenderer glow, flash;
        CriticalBurnView criticalBurn;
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

        internal void Present(bool focus, bool docked, bool critical, float damageTint, bool upgraded, Vector2 anchor)
        {
            if (focus && !glow) glow = Make("Focus halo", 8);
            if (glow)
            {
                glow.enabled = focus;
                glow.color = new(.43f, .98f, .54f, docked ? .48f : .35f);
                glow.transform.localScale = Vector3.one * (docked ? 1.9f : 1.55f);
            }
            bool highlight = damageTint > 0f || upgraded;
            if (highlight && !flash) flash = Make("Hit and upgrade glow", order);
            if (flash)
            {
                flash.enabled = highlight;
                flash.color = damageTint > 0f ? new(1f,.58f,.48f,damageTint) : new(1f,.89f,.50f,.55f);
                flash.transform.localScale = Vector3.one * (1.2f + .14f * Mathf.Sin(Time.time * 22));
            }
            PresentCritical(critical, anchor);
        }

        void PresentCritical(bool active, Vector2 anchor)
        {
            if (!active)
            {
                criticalBurn?.Stop();
                return;
            }
            criticalBurn ??= BattleEffects.CreateCriticalBurn(transform, order);
            criticalBurn?.Present(anchor);
        }

        void OnDisable() => criticalBurn?.Stop();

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
