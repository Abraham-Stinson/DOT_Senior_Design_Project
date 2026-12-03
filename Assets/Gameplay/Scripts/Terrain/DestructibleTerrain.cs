
using System;
using UnityEngine;

namespace PirateGame.Gameplay.Terrain
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class DestructibleTerrain : MonoBehaviour
    {
        [Header("Placeholder Appearance")]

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

        public TerrainMask Mask { get; private set; }

        public TerrainTopology Topology { get; private set; }

        public int TerrainId => terrainId;

        public event Action TerrainWillChange;

        public event Action TerrainChanged;

        private void Awake()
        {
            spriteRenderer =
                GetComponent<SpriteRenderer>();

            colliderBuilder =
                GetComponent<TerrainColliderBuilder>();

            Mask = TerrainMask.CreateLevel01();

            Topology = new TerrainTopology();

            RebuildTopology();

            CreateTerrainVisual();

            RefreshVisual();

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
                "[Terrain] Level_01 mask initialized: " +
                TerrainMask.Width + "x" +
                TerrainMask.Height);
        }

        private void CreateTerrainVisual()
        {
            terrainTexture = new Texture2D(
                TerrainMask.Width,
                TerrainMask.Height,
                TextureFormat.RGBA32,
                false);

            terrainTexture.name =
                "RuntimeTerrainTexture";

            terrainTexture.filterMode =
                FilterMode.Point;

            terrainTexture.wrapMode =
                TextureWrapMode.Clamp;

            pixels = new Color32[
                TerrainMask.Width *
                TerrainMask.Height];

            terrainSprite = Sprite.Create(
                terrainTexture,
                new Rect(
                    0,
                    0,
                    TerrainMask.Width,
                    TerrainMask.Height),
                Vector2.zero,
                TerrainMask.PixelsPerUnit,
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

            for (int y = 0; y < TerrainMask.Height; y++)
            {
                for (int x = 0; x < TerrainMask.Width; x++)
                {
                    int index =
                        y * TerrainMask.Width + x;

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

            int removedPixels = Mask.EraseCircle(
                centerX,
                centerY,
                radius,
                () => TerrainWillChange?.Invoke());

            if (removedPixels <= 0)
                return 0;

            RebuildTopology();

            removedPixels +=
                Topology.RemovedDebrisPixels;

            RefreshVisual();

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
            if (terrainSprite != null)
                Destroy(terrainSprite);

            if (terrainTexture != null)
                Destroy(terrainTexture);
        }
    }
}
