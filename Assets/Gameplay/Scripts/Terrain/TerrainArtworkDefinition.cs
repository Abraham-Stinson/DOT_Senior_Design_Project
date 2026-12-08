using UnityEngine;

namespace PirateGame.Gameplay.Terrain
{
    [CreateAssetMenu(menuName = "Pirate Game/Terrain Artwork")]
    public sealed class TerrainArtworkDefinition : ScriptableObject
    {
        [SerializeField] private Texture2D body, backVegetation, frontVegetation;
        [SerializeField] private Texture2D collisionMask;
        [SerializeField, Min(1)] private int collisionPixelsPerUnit = TerrainMask.PixelsPerUnit;
        [SerializeField] private Material sharedArtworkMaterial;
        [SerializeField] private int backSortingOffset = -1;
        [SerializeField] private int frontSortingOffset = 24;

        public Texture2D Body => body;
        public Texture2D BackVegetation => backVegetation;
        public Texture2D FrontVegetation => frontVegetation;
        public Texture2D CollisionMask => collisionMask;
        public Vector2Int ArtworkResolution => body ? new Vector2Int(body.width, body.height) : default;
        public Vector2Int CollisionResolution => collisionMask ? new Vector2Int(collisionMask.width, collisionMask.height) : default;
        internal Material ArtworkMaterial => sharedArtworkMaterial;
        internal int BackSortingOffset => backSortingOffset;
        internal int FrontSortingOffset => frontSortingOffset;

        public TerrainGrid GridAt(Vector2 origin) => new TerrainGrid(origin, CollisionResolution.x,
            CollisionResolution.y, Mathf.Max(1, collisionPixelsPerUnit));

        internal bool HasCollision => collisionMask && collisionMask.isReadable && collisionPixelsPerUnit > 0;
        internal bool HasArtwork => body && MatchesCanvas(backVegetation) && MatchesCanvas(frontVegetation) &&
            sharedArtworkMaterial && sharedArtworkMaterial.HasProperty(ArtworkTerrainVisual.VisibilityMask);

        private bool MatchesCanvas(Texture2D layer) =>
            !layer || layer.width == body.width && layer.height == body.height;

        internal TerrainMask CreatePhysicalMask()
        {
            var pixels = collisionMask.GetPixels32();
            int width = collisionMask.width;
            return TerrainMask.CreateAuthored((x, y) => pixels[y * width + x].a >= 128,
                width, collisionMask.height, collisionPixelsPerUnit);
        }
    }
}
