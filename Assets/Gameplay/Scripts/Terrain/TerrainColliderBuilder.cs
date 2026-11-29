
using System.Collections.Generic;
using UnityEngine;

namespace PirateGame.Gameplay.Terrain
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CustomCollider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class TerrainColliderBuilder : MonoBehaviour
    {
        private CustomCollider2D terrainCollider;

        private readonly List<RectInt> rectangles = new();

        private Dictionary<Vector2Int, int> previousRow = new();
        private Dictionary<Vector2Int, int> currentRow = new();

        private readonly PhysicsShapeGroup2D shapes = new();

        [SerializeField]
        private int generatedShapeCount;

        public int GeneratedShapeCount => generatedShapeCount;

        public void Rebuild(TerrainMask mask)
        {
            if (mask == null)
                return;

            if (terrainCollider == null)
                terrainCollider = GetComponent<CustomCollider2D>();

            rectangles.Clear();
            previousRow.Clear();
            currentRow.Clear();
            shapes.Clear();

            for (int y = 0; y < TerrainMask.Height; y++)
            {
                currentRow.Clear();

                int x = 0;

                while (x < TerrainMask.Width)
                {
                    if (!mask.IsSolid(x, y))
                    {
                        x++;
                        continue;
                    }

                    int startX = x;

                    while (x < TerrainMask.Width &&
                           mask.IsSolid(x, y))
                    {
                        x++;
                    }

                    int width = x - startX;

                    Vector2Int key =
                        new Vector2Int(startX, width);

                    if (previousRow.TryGetValue(
                        key, out int index))
                    {
                        RectInt rect = rectangles[index];
                        rect.height += 1;
                        rectangles[index] = rect;

                        currentRow.Add(key, index);
                    }
                    else
                    {
                        int newIndex = rectangles.Count;

                        rectangles.Add(
                            new RectInt(startX, y, width, 1));

                        currentRow.Add(key, newIndex);
                    }
                }

                var temporary = previousRow;
                previousRow = currentRow;
                currentRow = temporary;
            }

            float pixelSize = 1f / TerrainMask.PixelsPerUnit;

            foreach (RectInt rect in rectangles)
            {
                Vector2 center = new Vector2(
                    (rect.x + rect.width * 0.5f) * pixelSize,
                    (rect.y + rect.height * 0.5f) * pixelSize);

                Vector2 size = new Vector2(
                    rect.width * pixelSize,
                    rect.height * pixelSize);

                shapes.AddBox(center, size, 0f, 0f);
            }

            if (rectangles.Count == 0)
                terrainCollider.ClearCustomShapes();
            else
                terrainCollider.SetCustomShapes(shapes);

            generatedShapeCount =
                terrainCollider.customShapeCount;

            Debug.Log(
                $"[Terrain Collider] Rebuilt: " +
                $"{generatedShapeCount} shapes");
        }
    }
}
