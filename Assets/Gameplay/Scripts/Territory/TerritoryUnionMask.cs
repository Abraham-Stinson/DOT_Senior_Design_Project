using System;
using UnityEngine;

namespace PirateGame.Gameplay.Territory
{
    // A coverage mask is written once per team. Edge distance is measured after union.
    internal sealed class TerritoryUnionMask : IDisposable
    {
        const int PixelsPerUnit = 36;
        const int EdgeRange = 4;
        readonly int width, height;
        readonly Vector2 origin;
        readonly bool[] inside;
        readonly byte[] distance;
        readonly Color32[] pixels;
        readonly Texture2D texture;
        readonly Sprite sprite;
        readonly SpriteRenderer renderer;

        internal TerritoryUnionMask(Transform parent, string name, Vector2 worldOrigin, Vector2 size)
        {
            origin = worldOrigin;
            width = Mathf.CeilToInt(size.x * PixelsPerUnit);
            height = Mathf.CeilToInt(size.y * PixelsPerUnit);
            inside = new bool[width * height];
            distance = new byte[inside.Length];
            pixels = new Color32[inside.Length];
            texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            sprite = Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.zero,
                PixelsPerUnit, 0, SpriteMeshType.FullRect);
            renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.transform.position = origin;
            renderer.sprite = sprite;
        }

        internal void Clear() => Array.Clear(inside, 0, inside.Length);
        internal void SetVisible(bool visible) => renderer.enabled = visible;
        internal void Include(Vector2 center, float radius)
        {
            Vector2 p = (center - origin) * PixelsPerUnit - Vector2.one * .5f;
            float range = radius * PixelsPerUnit;
            int firstX = Mathf.Max(0, Mathf.CeilToInt(p.x - range));
            int lastX = Mathf.Min(width - 1, Mathf.FloorToInt(p.x + range));
            int firstY = Mathf.Max(0, Mathf.CeilToInt(p.y - range));
            int lastY = Mathf.Min(height - 1, Mathf.FloorToInt(p.y + range));
            float squared = range * range;
            for (int y = firstY; y <= lastY; y++)
            {
                float dy = y - p.y;
                for (int x = firstX; x <= lastX; x++)
                {
                    float dx = x - p.x;
                    if (dx * dx + dy * dy <= squared) inside[y * width + x] = true;
                }
            }
        }

        internal void Render(Color tint, int order)
        {
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int i = y * width + x;
                bool value = inside[i];
                distance[i] = (x > 0 && inside[i - 1] != value || x + 1 < width && inside[i + 1] != value ||
                    y > 0 && inside[i - width] != value || y + 1 < height && inside[i + width] != value)
                    ? (byte)0 : (byte)EdgeRange;
            }

            for (int y = 1; y < height - 1; y++)
            for (int x = 1; x < width - 1; x++)
            {
                int i = y * width + x;
                int candidate = Mathf.Min(distance[i - 1], distance[i - width]) + 1;
                if (candidate < distance[i]) distance[i] = (byte)candidate;
            }

            for (int y = height - 2; y > 0; y--)
            for (int x = width - 2; x > 0; x--)
            {
                int i = y * width + x;
                int candidate = Mathf.Min(distance[i + 1], distance[i + width]) + 1;
                if (candidate < distance[i]) distance[i] = (byte)candidate;
            }

            Color32 color = tint;
            for (int i = 0; i < pixels.Length; i++)
            {
                int d = distance[i];
                color.a = inside[i] ? (byte)(d < EdgeRange ? 24 + 108 * (EdgeRange - d) / EdgeRange : 24)
                    : (byte)(d < EdgeRange ? 69 * (EdgeRange - d) * (EdgeRange - d) / (EdgeRange * EdgeRange) : 0);
                pixels[i] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false);
            renderer.sortingOrder = order;
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(sprite);
            UnityEngine.Object.Destroy(texture);
        }
    }
}
