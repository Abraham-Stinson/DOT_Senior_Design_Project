using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// Runtime pixel-mask destructible terrain component driving visual texture rendering,
    /// connected-component topology, and synchronized <see cref="TerrainColliderBuilder"/> geometry.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class DestructibleTerrain : MonoBehaviour
    {
        private static readonly List<DestructibleTerrain> s_activeTerrains = new();

        public static IReadOnlyList<DestructibleTerrain> ActiveTerrains => s_activeTerrains;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticRegistry()
        {
            s_activeTerrains.Clear();
        }

        [Header("Terrain Configuration")]
        [SerializeField] private TerrainMapPreset _preset = TerrainMapPreset.CannonBrawlArena;
        [SerializeField, Min(1)] private int _terrainId = 1;
        [SerializeField, Min(1)] private int _minimumComponentPixels = 16;

        [Header("Appearance")]
        [SerializeField] private Color32 _groundColor = new(56, 66, 82, 255);
        [SerializeField] private Color32 _grassColor = new(82, 118, 86, 255);
        [SerializeField] private Color32 _bedrockColor = new(42, 46, 56, 255);
        [SerializeField] private Color32 _bedrockSurfaceColor = new(74, 86, 98, 255);
        [SerializeField, Min(0)] private int _grassThickness = 4;

        private SpriteRenderer _spriteRenderer;
        private TerrainColliderBuilder _colliderBuilder;
        private Texture2D _terrainTexture;
        private Sprite _terrainSprite;
        private Color32[] _pixels;
        private bool _initialized;

        public TerrainMapPreset Preset => _preset;
        public TerrainMask Mask { get; private set; }
        public TerrainTopology Topology { get; private set; }
        public int TerrainId => _terrainId;
        public int MinimumComponentPixels => _minimumComponentPixels;

        public Bounds WorldBounds
        {
            get
            {
                EnsureInitialized();
                Vector3 origin = transform.position;
                var size = new Vector3(Mask.WorldWidth, Mask.WorldHeight, 1f);
                return new Bounds(origin + new Vector3(size.x * 0.5f, size.y * 0.5f, 0f), size);
            }
        }

        public event Action TerrainWillChange;
        public event Action TerrainChanged;

        public void ConfigureForSetup(TerrainMapPreset preset, int terrainId, int minimumComponentPixels = 16)
        {
            _preset = preset;
            _terrainId = Math.Max(1, terrainId);
            _minimumComponentPixels = Math.Max(1, minimumComponentPixels);
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            if (!s_activeTerrains.Contains(this))
            {
                s_activeTerrains.Add(this);
            }
        }

        private void OnDisable()
        {
            s_activeTerrains.Remove(this);
        }

        private void OnDestroy()
        {
            s_activeTerrains.Remove(this);
            ReleaseVisualAssets();
        }

        public void EnsureInitialized()
        {
            if (_initialized && Mask != null && Topology != null)
            {
                return;
            }

            _spriteRenderer = GetComponent<SpriteRenderer>();
            _colliderBuilder = GetComponent<TerrainColliderBuilder>();

            Mask = TerrainMask.CreatePreset(_preset);
            Topology = new TerrainTopology(Mask.Width, Mask.Height);
            Topology.Rebuild(Mask, _minimumComponentPixels);

            CreateTerrainVisual();
            RefreshVisual();
            _colliderBuilder?.Rebuild(Mask);

            _initialized = true;
        }

        public int ApplyCutInternal(int centerX, int centerY, int radius)
        {
            EnsureInitialized();

            int removedPixels = Mask.EraseCircle(
                centerX,
                centerY,
                radius,
                () => TerrainWillChange?.Invoke());

            if (removedPixels <= 0)
            {
                return 0;
            }

            Topology.Rebuild(Mask, _minimumComponentPixels);
            removedPixels += Topology.RemovedDebrisPixels;

            RefreshVisual();
            _colliderBuilder?.Rebuild(Mask);
            TerrainChanged?.Invoke();

            return removedPixels;
        }

        public bool TryWorldToPixel(Vector2 worldPos, out int pixelX, out int pixelY)
        {
            EnsureInitialized();
            Vector2 origin = transform.position;
            pixelX = Mathf.FloorToInt((worldPos.x - origin.x) * Mask.PixelsPerUnit);
            pixelY = Mathf.FloorToInt((worldPos.y - origin.y) * Mask.PixelsPerUnit);
            return Mask.IsInside(pixelX, pixelY);
        }

        public bool TrySampleSurfaceY(float worldX, out float surfaceY)
        {
            EnsureInitialized();
            Vector2 origin = transform.position;
            int pixelX = Mathf.FloorToInt((worldX - origin.x) * Mask.PixelsPerUnit);
            if (pixelX < 0 || pixelX >= Mask.Width || !Mask.TryGetHighestSolidY(pixelX, out int topSolidY))
            {
                surfaceY = 0f;
                return false;
            }

            surfaceY = origin.y + (topSolidY + 1) / (float)Mask.PixelsPerUnit;
            return true;
        }

        public bool IsWorldPointSolid(Vector2 worldPoint)
        {
            EnsureInitialized();
            Vector2 origin = transform.position;
            int pixelX = Mathf.FloorToInt((worldPoint.x - origin.x) * Mask.PixelsPerUnit);
            int pixelY = Mathf.FloorToInt((worldPoint.y - origin.y) * Mask.PixelsPerUnit);
            return Mask.IsSolid(pixelX, pixelY);
        }

        private void CreateTerrainVisual()
        {
            ReleaseVisualAssets();

            _terrainTexture = new Texture2D(Mask.Width, Mask.Height, TextureFormat.RGBA32, false)
            {
                name = $"RuntimeTerrainTexture_{_terrainId}",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            _pixels = new Color32[Mask.Width * Mask.Height];

            _terrainSprite = Sprite.Create(
                _terrainTexture,
                new Rect(0, 0, Mask.Width, Mask.Height),
                Vector2.zero,
                Mask.PixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            _terrainSprite.name = $"RuntimeTerrainSprite_{_terrainId}";

            if (_spriteRenderer != null)
            {
                _spriteRenderer.sprite = _terrainSprite;
            }
        }

        private void RefreshVisual()
        {
            if (_terrainTexture == null || _pixels == null || Mask == null)
            {
                return;
            }

            var transparent = new Color32(0, 0, 0, 0);
            int width = Mask.Width;
            int height = Mask.Height;

            for (int y = 0; y < height; y++)
            {
                int rowOffset = y * width;
                for (int x = 0; x < width; x++)
                {
                    int index = rowOffset + x;
                    if (!Mask.IsSolid(x, y))
                    {
                        _pixels[index] = transparent;
                        continue;
                    }

                    int surface = Mask.GetOriginalSurfaceHeight(x);
                    bool isSurfaceBand = y >= surface - _grassThickness;
                    if (Mask.IsProtected(x, y))
                    {
                        _pixels[index] = isSurfaceBand ? _bedrockSurfaceColor : _bedrockColor;
                    }
                    else
                    {
                        _pixels[index] = isSurfaceBand ? _grassColor : _groundColor;
                    }
                }
            }

            _terrainTexture.SetPixels32(_pixels);
            _terrainTexture.Apply(false, false);
        }

        private void ReleaseVisualAssets()
        {
            if (_terrainSprite != null)
            {
                if (Application.isPlaying) Destroy(_terrainSprite);
                else DestroyImmediate(_terrainSprite);
                _terrainSprite = null;
            }

            if (_terrainTexture != null)
            {
                if (Application.isPlaying) Destroy(_terrainTexture);
                else DestroyImmediate(_terrainTexture);
                _terrainTexture = null;
            }
        }
    }
}
