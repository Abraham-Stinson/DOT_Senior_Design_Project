using System;
using UnityEngine;

namespace PirateGame.Gameplay.Territory
{
    // Shade the boundary after the team's disks have been rasterized into one union.
    internal sealed class TerritoryUnionMask : IDisposable
    {
        const int PixelsPerUnit = 36;
        const int AxialStep = 3;
        const int DiagonalStep = 4;
        const int DistanceLimit = PixelsPerUnit;
        const float InnerFalloff = .32f;

        readonly int width, height;
        readonly Vector2 origin;
        readonly bool[] inside;
        readonly byte[] distance;
        readonly Color32[] pixels;
        readonly Color32[] insideShades = new Color32[DistanceLimit + 1];
        readonly Color32[] outsideShades = new Color32[DistanceLimit + 1];
        readonly Texture2D texture;
        readonly Sprite sprite;
        readonly SpriteRenderer renderer;

        RectInt coverageBounds;
        RectInt previousBounds;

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

        internal void Clear()
        {
            Array.Clear(inside, 0, inside.Length);
            coverageBounds = default;
        }

        internal void SetVisible(bool visible) => renderer.enabled = visible;

        internal void Include(Vector2 center, float radius)
        {
            Vector2 p = (center - origin) * PixelsPerUnit - Vector2.one * .5f;
            float range = radius * PixelsPerUnit;
            int firstX = Mathf.Max(0, Mathf.CeilToInt(p.x - range));
            int lastX = Mathf.Min(width - 1, Mathf.FloorToInt(p.x + range));
            int firstY = Mathf.Max(0, Mathf.CeilToInt(p.y - range));
            int lastY = Mathf.Min(height - 1, Mathf.FloorToInt(p.y + range));
            if (firstX > lastX || firstY > lastY) return;

            coverageBounds = Enclose(coverageBounds,
                new RectInt(firstX, firstY, lastX - firstX + 1, lastY - firstY + 1));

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

        internal void Render(Color tint, int order, float fill, float contourWidth,
            float contourOpacity, float glowWidth, float glowOpacity)
        {
            renderer.sortingOrder = order;
            UpdateShades(tint, fill, contourWidth, contourOpacity, glowWidth, glowOpacity);

            const int padding = DistanceLimit / AxialStep + 2;
            RectInt bounds = coverageBounds.width == 0 ? default : new RectInt(
                coverageBounds.xMin - padding, coverageBounds.yMin - padding,
                coverageBounds.width + padding * 2, coverageBounds.height + padding * 2);
            RectInt dirty = Enclose(previousBounds, bounds);
            previousBounds = bounds;
            // Include the previous area to erase pixels as sources move or disappear.
            int left = Mathf.Max(0, dirty.xMin);
            int right = Mathf.Min(width, dirty.xMax);
            int bottom = Mathf.Max(0, dirty.yMin);
            int top = Mathf.Min(height, dirty.yMax);

            for (int y = bottom; y < top; y++)
            for (int x = left; x < right; x++)
            {
                int i = y * width + x;
                bool value = inside[i];
                distance[i] = (x > 0 && inside[i - 1] != value || x + 1 < width && inside[i + 1] != value ||
                    y > 0 && inside[i - width] != value || y + 1 < height && inside[i + width] != value)
                    ? (byte)0 : (byte)DistanceLimit;
            }

            // Diagonal neighbors keep the halo width consistent around the circles.
            for (int y = bottom; y < top; y++)
            for (int x = left; x < right; x++)
            {
                int i = y * width + x;
                if (distance[i] == 0) continue;
                int best = distance[i];
                if (x > left) best = Mathf.Min(best, distance[i - 1] + AxialStep);
                if (y > bottom)
                {
                    best = Mathf.Min(best, distance[i - width] + AxialStep);
                    if (x > left) best = Mathf.Min(best, distance[i - width - 1] + DiagonalStep);
                    if (x + 1 < right) best = Mathf.Min(best, distance[i - width + 1] + DiagonalStep);
                }
                distance[i] = (byte)best;
            }

            for (int y = top - 1; y >= bottom; y--)
            for (int x = right - 1; x >= left; x--)
            {
                int i = y * width + x;
                int best = distance[i];
                if (best != 0)
                {
                    if (x + 1 < right) best = Mathf.Min(best, distance[i + 1] + AxialStep);
                    if (y + 1 < top)
                    {
                        best = Mathf.Min(best, distance[i + width] + AxialStep);
                        if (x > left) best = Mathf.Min(best, distance[i + width - 1] + DiagonalStep);
                        if (x + 1 < right) best = Mathf.Min(best, distance[i + width + 1] + DiagonalStep);
                    }
                    distance[i] = (byte)best;
                }
                pixels[i] = inside[i] ? insideShades[best] : outsideShades[best];
            }

            texture.SetPixels32(pixels);
            texture.Apply(false);
        }

        void UpdateShades(Color tint, float fill, float contourWidth, float contourOpacity,
            float glowWidth, float glowOpacity)
        {
            for (int i = 0; i <= DistanceLimit; i++)
            {
                float d = (i / (float)AxialStep + .5f) / PixelsPerUnit;
                float contour = Falloff(d, contourWidth * .5f + .5f / PixelsPerUnit);
                float halo = Falloff(d, glowWidth);
                float inner = Falloff(d, InnerFalloff);
                Color interior = Color.Lerp(tint, Color.white, .18f * inner + .57f * contour);
                Color exterior = Color.Lerp(tint, Color.white, .18f * halo + .57f * contour);
                interior.a = tint.a * Mathf.Lerp(fill + (1f - fill) * .065f * inner, contourOpacity, contour);
                exterior.a = tint.a * Mathf.Lerp(glowOpacity * halo, contourOpacity, contour);
                insideShades[i] = interior;
                outsideShades[i] = exterior;
            }
        }

        static float Falloff(float distance, float range)
        {
            float t = range > 0 ? Mathf.Clamp01(1f - distance / range) : 0;
            return t * t * (3f - 2f * t);
        }

        static RectInt Enclose(RectInt first, RectInt second)
        {
            if (first.width == 0) return second;
            if (second.width == 0) return first;
            int left = Mathf.Min(first.xMin, second.xMin);
            int bottom = Mathf.Min(first.yMin, second.yMin);
            return new RectInt(left, bottom, Mathf.Max(first.xMax, second.xMax) - left,
                Mathf.Max(first.yMax, second.yMax) - bottom);
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(renderer.gameObject);
            UnityEngine.Object.Destroy(sprite);
            UnityEngine.Object.Destroy(texture);
        }
    }
}
