
using System.Collections.Generic;
using UnityEngine;

namespace PirateGame.Gameplay.Territory
{
    [RequireComponent(typeof(TerritorySystem))]
    public sealed class TerritoryGridView : MonoBehaviour
    {
        [Header("Grid Bounds")]

        [SerializeField]
        private Vector2 minimum =
            new Vector2(-9.6f, -3.2f);

        [SerializeField]
        private Vector2 maximum =
            new Vector2(9.6f, 4.8f);

        [Header("Display")]

        [SerializeField]
        private bool showTerritory = true;

        [SerializeField]
        private bool showGrid = true;

        [SerializeField]
        private float markerSize = 0.22f;

        [SerializeField]
        private int territorySortingOrder = -12;

        [SerializeField]
        private int gridSortingOrder = 11;

        [Header("Territory Appearance")]
        [SerializeField]
        private Color blueColor =
            new Color(0.06f, 0.52f, 1f, 1f);

        [SerializeField]
        private Color redColor =
            new Color(1f, 0.23f, 0.42f, 1f);

        [SerializeField, Range(0f, 1f)] private float fillOpacity = .22f;
        [SerializeField, Range(.02f, .2f)] private float contourWidth = .065f;
        [SerializeField, Range(0f, 1f)] private float contourOpacity = .72f;
        [SerializeField, Range(0f, .33f)] private float glowWidth = .16f;
        [SerializeField, Range(0f, 1f)] private float glowOpacity = .15f;

        [SerializeField, Min(0.05f)]
        private float refreshInterval = 0.15f;

        private TerritorySystem territorySystem;

        TerritoryUnionMask blueMask, redMask;
        readonly Dictionary<TerritorySource, (Vector2 center, float radius, TerritoryOwner team)> rendered = new();
        readonly List<TerritorySource> removed = new();
        bool blueDirty = true, redDirty = true;

        private readonly List<SpriteRenderer>
            gridRenderers = new();

        private Sprite markerSprite;
        private Sprite contestedSprite;

        private Texture2D markerTexture;
        private Texture2D contestedTexture;

        private float nextRefresh;

        private void Awake()
        {
            territorySystem =
                GetComponent<TerritorySystem>();

            markerSprite = CreateSprite(
                32, 1, out markerTexture);

            contestedSprite = CreateSprite(
                32, 2, out contestedTexture);
        }

        private void OnValidate() => blueDirty = redDirty = true;

        private void Update()
        {
            if (Time.unscaledTime < nextRefresh)
                return;

            nextRefresh =
                Time.unscaledTime + refreshInterval;

            Refresh();
        }

        public void Refresh()
        {
            RefreshTerritory();
            RefreshGrid();
        }

        private void RefreshTerritory()
        {
            if (!showTerritory)
            {
                blueMask?.SetVisible(false);
                redMask?.SetVisible(false);
                return;
            }

            if (blueMask == null)
            {
                Vector2 padding = Vector2.one * 3.5f;
                Vector2 size = maximum - minimum + 2 * padding;
                blueMask = new TerritoryUnionMask(transform, "Blue territory union", minimum - padding, size);
                redMask = new TerritoryUnionMask(transform, "Red territory union", minimum - padding, size);
            }
            blueMask.SetVisible(true);
            redMask.SetVisible(true);

            foreach (var source in TerritorySource.ActiveSources)
            {
                if (!territorySystem.IsRelevantSource(source) || source.Radius <= 0f) continue;
                var state = (source.Center, source.Radius, source.Owner);
                if (rendered.TryGetValue(source, out var before))
                {
                    if (before.Equals(state)) continue;
                    MarkDirty(before.team);
                }
                MarkDirty(state.Owner);
                rendered[source] = state;
            }
            foreach (var entry in rendered)
                if (!territorySystem.IsRelevantSource(entry.Key) || entry.Key.Radius <= 0f) removed.Add(entry.Key);
            foreach (var source in removed)
            {
                MarkDirty(rendered[source].team);
                rendered.Remove(source);
            }
            removed.Clear();
            if (blueDirty) RebuildMask(blueMask, TerritoryOwner.Blue, blueColor);
            if (redDirty) RebuildMask(redMask, TerritoryOwner.Red, redColor);
            blueDirty = redDirty = false;
        }

        private void MarkDirty(TerritoryOwner team)
        {
            if (team == TerritoryOwner.Blue) blueDirty = true;
            else redDirty = true;
        }

        private void RebuildMask(TerritoryUnionMask mask, TerritoryOwner team, Color color)
        {
            mask.Clear();
            foreach (var disk in rendered.Values)
                if (disk.team == team) mask.Include(disk.center, disk.radius);
            mask.Render(color, territorySortingOrder, fillOpacity, contourWidth, contourOpacity, glowWidth, glowOpacity);
        }

        private void RefreshGrid()
        {
            int index = 0;

            if (!showGrid)
            {
                HideUnused(gridRenderers, 0);
                return;
            }

            float spacing = territorySystem.GridSpacing;

            Vector2 origin = territorySystem.GridOrigin;

            int minX = Mathf.CeilToInt(
                (minimum.x - origin.x) / spacing);

            int maxX = Mathf.FloorToInt(
                (maximum.x - origin.x) / spacing);

            int minY = Mathf.CeilToInt(
                (minimum.y - origin.y) / spacing);

            int maxY = Mathf.FloorToInt(
                (maximum.y - origin.y) / spacing);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 point = origin +
                        new Vector2(
                            x * spacing,
                            y * spacing);

                    TerritoryCoverage coverage =
                        territorySystem.GetCoverage(point);

                    if (coverage ==
                        TerritoryCoverage.None)
                    {
                        continue;
                    }

                    SpriteRenderer renderer =
                        GetRenderer(
                            gridRenderers,
                            index++,
                            "GridMarker",
                            gridSortingOrder);

                    renderer.sprite =
                        coverage ==
                        TerritoryCoverage.Contested
                            ? contestedSprite
                            : markerSprite;

                    renderer.color =
                        coverage ==
                        TerritoryCoverage.Contested
                            ? Color.white
                            : new Color(
                                0.9f, 1f, 1f, 0.85f);

                    renderer.transform.position =
                        new Vector3(point.x, point.y, 0f);

                    renderer.transform.localScale =
                        Vector3.one * markerSize;
                }
            }

            HideUnused(gridRenderers, index);
        }

        private SpriteRenderer GetRenderer(
            List<SpriteRenderer> pool,
            int index,
            string objectName,
            int sortingOrder)
        {
            if (index >= pool.Count)
            {
                GameObject obj =
                    new GameObject(
                        objectName + "_" + index);

                obj.transform.SetParent(
                    transform, false);

                pool.Add(
                    obj.AddComponent<SpriteRenderer>());
            }

            SpriteRenderer renderer = pool[index];

            renderer.sortingOrder = sortingOrder;

            renderer.gameObject.SetActive(true);

            return renderer;
        }

        private void HideUnused(
            List<SpriteRenderer> pool,
            int startIndex)
        {
            for (int i = startIndex;
                 i < pool.Count;
                 i++)
            {
                pool[i].gameObject.SetActive(false);
            }
        }

        private Sprite CreateSprite(
            int size,
            int shape,
            out Texture2D texture)
        {
            texture = new Texture2D(
                size,
                size,
                TextureFormat.RGBA32,
                false);

            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx =
                        (x + 0.5f) / size * 2f - 1f;

                    float ny =
                        (y + 0.5f) / size * 2f - 1f;

                    float distance =
                        Mathf.Sqrt(nx * nx + ny * ny);

                    byte alpha = 0;

                    // Placement marker
                    if (shape == 1)
                    {
                        if (distance <= 0.85f)
                        {
                            alpha = distance >= 0.65f
                                ? (byte)230
                                : (byte)55;
                        }
                    }

                    // Contested X marker
                    else if (shape == 2)
                    {
                        bool diagonal =
                            Mathf.Abs(nx - ny) < 0.25f ||
                            Mathf.Abs(nx + ny) < 0.25f;

                        if (diagonal &&
                            Mathf.Abs(nx) < 0.85f &&
                            Mathf.Abs(ny) < 0.85f)
                        {
                            alpha = 255;
                        }
                    }

                    pixels[y * size + x] =
                        new Color32(
                            255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();

            return Sprite.Create(
                texture,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                size);
        }

        private void OnDisable()
        {
            blueMask?.SetVisible(false);
            redMask?.SetVisible(false);
            HideUnused(gridRenderers, 0);
        }

        private void OnDestroy()
        {
            blueMask?.Dispose();
            redMask?.Dispose();
            Destroy(markerSprite);
            Destroy(contestedSprite);

            Destroy(markerTexture);
            Destroy(contestedTexture);
        }
    }
}
