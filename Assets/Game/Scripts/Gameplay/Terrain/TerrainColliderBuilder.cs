using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// Builds merged horizontal-strip 2D box physics shapes for a <see cref="TerrainMask"/>
    /// inside a <see cref="CustomCollider2D"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CustomCollider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class TerrainColliderBuilder : MonoBehaviour
    {
        private CustomCollider2D _terrainCollider;
        private readonly List<RectInt> _rectangles = new();
        private Dictionary<Vector2Int, int> _previousRow = new();
        private Dictionary<Vector2Int, int> _currentRow = new();
        private readonly PhysicsShapeGroup2D _shapes = new();

        [SerializeField] private int _generatedShapeCount;

        public int GeneratedShapeCount => _generatedShapeCount;

        private void Awake()
        {
            if (TryGetComponent(out Rigidbody2D rb))
            {
                rb.bodyType = RigidbodyType2D.Static;
            }
        }

        public void Rebuild(TerrainMask mask)
        {
            if (mask == null)
            {
                return;
            }

            if (_terrainCollider == null)
            {
                _terrainCollider = GetComponent<CustomCollider2D>();
            }

            _rectangles.Clear();
            _previousRow.Clear();
            _currentRow.Clear();
            _shapes.Clear();

            for (int y = 0; y < mask.Height; y++)
            {
                _currentRow.Clear();
                int x = 0;

                while (x < mask.Width)
                {
                    if (!mask.IsSolid(x, y))
                    {
                        x++;
                        continue;
                    }

                    int startX = x;
                    while (x < mask.Width && mask.IsSolid(x, y))
                    {
                        x++;
                    }

                    int width = x - startX;
                    var key = new Vector2Int(startX, width);

                    if (_previousRow.TryGetValue(key, out int existingIndex))
                    {
                        RectInt rect = _rectangles[existingIndex];
                        rect.height += 1;
                        _rectangles[existingIndex] = rect;
                        _currentRow.Add(key, existingIndex);
                    }
                    else
                    {
                        int newIndex = _rectangles.Count;
                        _rectangles.Add(new RectInt(startX, y, width, 1));
                        _currentRow.Add(key, newIndex);
                    }
                }

                Dictionary<Vector2Int, int> swap = _previousRow;
                _previousRow = _currentRow;
                _currentRow = swap;
            }

            float pixelSize = 1f / mask.PixelsPerUnit;
            for (int i = 0; i < _rectangles.Count; i++)
            {
                RectInt rect = _rectangles[i];
                var center = new Vector2(
                    (rect.x + rect.width * 0.5f) * pixelSize,
                    (rect.y + rect.height * 0.5f) * pixelSize);
                var size = new Vector2(
                    rect.width * pixelSize,
                    rect.height * pixelSize);
                _shapes.AddBox(center, size, 0f, 0f);
            }

            if (_rectangles.Count == 0)
            {
                _terrainCollider.ClearCustomShapes();
            }
            else
            {
                _terrainCollider.SetCustomShapes(_shapes);
            }

            _generatedShapeCount = _terrainCollider.customShapeCount;
        }
    }
}
