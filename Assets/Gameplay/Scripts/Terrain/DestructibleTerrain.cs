
using System;
using UnityEngine;

namespace PirateGame.Gameplay.Terrain
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class DestructibleTerrain : MonoBehaviour
    {
        [Header("Terrain Appearance")]
        [SerializeField] private TerrainSurfaceAppearance surfaceAppearance;
        [SerializeField] private TerrainArtworkDefinition artwork;
        [SerializeField] private bool roundLevel01Corners;
        [SerializeField] private Texture2D authoredCoverage;

        [Header("Fallback Appearance")]

        [SerializeField]
        private Color32 groundColor =
            new Color32(170, 128, 87, 255);

        [SerializeField]
        private Color32 grassColor =
            new Color32(120, 165, 65, 255);

        [SerializeField, Min(0)]
        private int grassThickness = 6;

        [Header("Terrain Identity")]

        [SerializeField, Min(1)]
        private int terrainId = 1;

        [Header("Debris Cleanup")]

        [SerializeField, Min(1)]
        private int minimumComponentPixels = 16;

        private SpriteRenderer spriteRenderer;
        private Texture2D terrainTexture;
        private Sprite terrainSprite;
        private Color32[] pixels;

        private TerrainColliderBuilder colliderBuilder;
        private ArtworkTerrainVisual artworkVisual;

        public TerrainMask Mask { get; private set; }

        public TerrainTopology Topology { get; private set; }

        public TerrainArtworkDefinition Artwork => artwork;
        public bool UsesArtwork => artworkVisual != null;
        public TerrainGrid Grid => Mask != null
            ? new TerrainGrid(transform.position, Mask.PixelWidth, Mask.PixelHeight, Mask.Resolution)
            : artwork && artwork.HasCollision ? artwork.GridAt(transform.position)
            : new TerrainGrid(transform.position, TerrainMask.Width, TerrainMask.Height, TerrainMask.PixelsPerUnit);
        internal TerrainSurfaceAppearance SurfaceAppearance => UsesArtwork ? null : surfaceAppearance;
        internal ArtworkTerrainVisual ArtworkVisual => artworkVisual;

        public int TerrainId => terrainId;

        public event Action TerrainWillChange;

        public event Action TerrainChanged;

        private void Awake()
        {
            if (artwork && (Quaternion.Angle(transform.rotation, Quaternion.identity) > .001f ||
                (transform.lossyScale - Vector3.one).sqrMagnitude > .000001f))
            {
                Debug.LogError("[Terrain] Artwork terrain requires a translation-only root with unit scale.", this);
                gameObject.SetActive(false);
                return;
            }

            spriteRenderer =
                GetComponent<SpriteRenderer>();

            colliderBuilder =
                GetComponent<TerrainColliderBuilder>();

            Mask = CreateMask();

            Topology = new TerrainTopology();

            RebuildTopology();

            if (artwork && artwork.HasCollision && artwork.HasArtwork)
                artworkVisual = new ArtworkTerrainVisual(artwork, Mask, spriteRenderer);
            else if (surfaceAppearance && Mask.PixelWidth == TerrainMask.Width &&
                Mask.PixelHeight == TerrainMask.Height && Mask.Resolution == TerrainMask.PixelsPerUnit)
                surfaceAppearance.Initialize(Mask, spriteRenderer);
            else
            {
                CreateTerrainVisual();
                RefreshVisual();
            }

            if (colliderBuilder != null)
            {
                colliderBuilder.Rebuild(Mask);
            }
            else
            {
                Debug.LogError(
                    "[Terrain] Collider builder missing.");
            }

            Debug.Log(
                "[Terrain] Mask initialized: " +
                Mask.PixelWidth + "x" + Mask.PixelHeight);
        }

        private TerrainMask CreateMask()
        {
            if (artwork)
            {
                if (!artwork.HasCollision)
                    Debug.LogError("[Terrain] Artwork collision mask must be readable and have a positive PPU.", this);
                else
                {
                    if (!artwork.HasArtwork)
                        Debug.LogWarning("[Terrain] Artwork textures or material are invalid. Using the physical mask with fallback art.", this);
                    return artwork.CreatePhysicalMask();
                }
            }

            if (!authoredCoverage) return TerrainMask.CreateLevel01(roundLevel01Corners);
            if (!authoredCoverage.isReadable || authoredCoverage.width != TerrainMask.Width ||
                authoredCoverage.height != TerrainMask.Height)
            {
                Debug.LogError("[Terrain] Authored coverage must be readable and match the terrain grid.", this);
                return TerrainMask.CreateLevel01(roundLevel01Corners);
            }

            var coverage = authoredCoverage.GetPixels32();
            return TerrainMask.CreateAuthored((x, y) => coverage[y * TerrainMask.Width + x].a >= 128);
        }

        private void CreateTerrainVisual()
        {
            terrainTexture = new Texture2D(
                Mask.PixelWidth,
                Mask.PixelHeight,
                TextureFormat.RGBA32,
                false);

            terrainTexture.name =
                "RuntimeTerrainTexture";

            terrainTexture.filterMode =
                FilterMode.Point;

            terrainTexture.wrapMode =
                TextureWrapMode.Clamp;

            pixels = new Color32[
                Mask.PixelWidth * Mask.PixelHeight];

            terrainSprite = Sprite.Create(
                terrainTexture,
                new Rect(
                    0,
                    0,
                    Mask.PixelWidth,
                    Mask.PixelHeight),
                Vector2.zero,
                Mask.Resolution,
                0,
                SpriteMeshType.FullRect);

            terrainSprite.name =
                "RuntimeTerrainSprite";

            spriteRenderer.sprite = terrainSprite;
        }

        private void RefreshVisual()
        {
            Color32 transparent =
                new Color32(0, 0, 0, 0);

            for (int y = 0; y < Mask.PixelHeight; y++)
            {
                for (int x = 0; x < Mask.PixelWidth; x++)
                {
                    int index =
                        y * Mask.PixelWidth + x;

                    if (!Mask.IsSolid(x, y))
                    {
                        pixels[index] = transparent;
                        continue;
                    }

                    int surface =
                        Mask.GetOriginalSurfaceHeight(x);

                    bool isGrass =
                        y >= surface - grassThickness;

                    pixels[index] = isGrass
                        ? grassColor
                        : groundColor;
                }
            }

            terrainTexture.SetPixels32(pixels);

            terrainTexture.Apply(false, false);
        }

        internal TerrainSync Sync { get; set; }
        internal int MinimumComponentPixels => minimumComponentPixels;

        public int ApplyDestruction(int centerX, int centerY, int radius)
        {
            var scene = gameObject.scene;
            if (BattleMatch.IsStopped(scene) || !BattleSessionBootstrap.AllowsSharedSimulation(scene))
                return 0;
            if (BattleSessionBootstrap.IsOnlineScene(scene))
                return Sync ? Sync.Submit(TerrainId, centerX, centerY, radius) : 0;
            return ExecuteCut(centerX, centerY, radius);
        }

        internal int ExecuteCut(
            int centerX,
            int centerY,
            int radius)
        {
            if (Mask == null || BattleMatch.IsStopped(gameObject.scene) || !BattleSessionBootstrap.AllowsSharedSimulation(gameObject.scene))
                return 0;

            // Protocol 6 peers already replay circles. Preserve that contract for online matches.
            var impact = new TerrainImpact(centerX, centerY, radius, !BattleSessionBootstrap.IsOnlineScene(gameObject.scene));
            int removedPixels = Mask.EraseImpact(
                impact,
                () => TerrainWillChange?.Invoke());

            if (removedPixels <= 0)
                return 0;

            RebuildTopology();

            removedPixels +=
                Topology.RemovedDebrisPixels;

            if (artworkVisual != null) artworkVisual.ApplyCut(impact);
            else if (terrainTexture == null && surfaceAppearance) surfaceAppearance.Refresh();
            else RefreshVisual();

            if (colliderBuilder != null)
            {
                colliderBuilder.Rebuild(Mask);
            }

            TerrainChanged?.Invoke();

            return removedPixels;
        }

        private void RebuildTopology()
        {
            Topology.Rebuild(
                Mask,
                minimumComponentPixels);

            Debug.Log(
                $"[Terrain Topology] " +
                $"Terrain ID: {TerrainId} | " +
                $"Components: {Topology.ComponentCount} | " +
                $"Revision: {Topology.Revision}");

            if (Topology.RemovedDebrisPixels > 0)
            {
                Debug.Log(
                    $"[Terrain Debris] Removed: " +
                    $"{Topology.RemovedDebrisPixels}px");
            }
        }

        private void OnDestroy()
        {
            artworkVisual?.Dispose();
            if (terrainSprite != null)
                Destroy(terrainSprite);

            if (terrainTexture != null)
                Destroy(terrainTexture);
        }

#if UNITY_EDITOR
        [SerializeField] private bool showArtworkAlignment;
        private readonly System.Collections.Generic.List<Vector3> artworkEdges = new();
        private TerrainArtworkDefinition inspectedArtwork;
        private TerrainMask inspectedMask;
        private int inspectedRevision = -1;

        private void OnValidate() => inspectedArtwork = null;

        private void OnDrawGizmosSelected()
        {
            if (!showArtworkAlignment || !artwork || !artwork.HasCollision ||
                !UnityEditor.SceneView.currentDrawingSceneView) return;

            var grid = Grid;
            int revision = Topology?.Revision ?? 0;
            if (inspectedArtwork != artwork || inspectedMask != Mask || revision != inspectedRevision)
            {
                inspectedArtwork = artwork;
                inspectedMask = Mask;
                inspectedRevision = revision;
                CacheEdges(Mask ?? artwork.CreatePhysicalMask());
            }

            Gizmos.color = new Color(1f, .67f, .20f);
            Gizmos.DrawWireCube(new Vector3(grid.Bounds.center.x, grid.Bounds.center.y, transform.position.z),
                new Vector3(grid.Size.x, grid.Size.y, 0f));
            Gizmos.color = Color.cyan;
            Vector3 origin = transform.position;
            for (int i = 0; i < artworkEdges.Count; i += 2)
                Gizmos.DrawLine(origin + artworkEdges[i], origin + artworkEdges[i + 1]);

            UnityEditor.Handles.Label(origin,
                $"Terrain {TerrainId} • UV (0,0) • {grid.Dimensions.x} × {grid.Dimensions.y} @ {grid.PixelsPerUnit} PPU");
        }

        private void CacheEdges(TerrainMask mask)
        {
            artworkEdges.Clear();
            float size = mask.CellSize;
            void Edge(Vector2 start, Vector2 end)
            {
                artworkEdges.Add(start * size);
                artworkEdges.Add(end * size);
            }

            for (int y = 0; y < mask.PixelHeight; y++)
            for (int x = 0; x < mask.PixelWidth; x++)
            {
                if (!mask.IsSolid(x, y)) continue;
                var p = new Vector2(x, y);
                if (!mask.IsSolid(x - 1, y)) Edge(p, p + Vector2.up);
                if (!mask.IsSolid(x, y - 1)) Edge(p, p + Vector2.right);
                if (!mask.IsSolid(x + 1, y)) Edge(p + Vector2.right, p + Vector2.one);
                if (!mask.IsSolid(x, y + 1)) Edge(p + Vector2.up, p + Vector2.one);
            }
        }
#endif
    }
}
