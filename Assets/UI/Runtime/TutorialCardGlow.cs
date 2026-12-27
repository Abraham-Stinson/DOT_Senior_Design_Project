using UnityEngine;
using UnityEngine.UI;

namespace PirateGame.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class TutorialCardGlow : MaskableGraphic
    {
        internal const float Spread = 8f;
        private const int CornerSteps = 5;
        private const int PointsPerRing = CornerSteps * 4;
        private static readonly float[] Distances = { .4f, 2f, 4.5f, Spread };
        private static readonly float[] Opacities = { 0f, .93f, .36f, 0f };

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            Vector2 cornerCenter = rect.size * .5f - Vector2.one * (Spread + 5f);
            for (int ring = 0; ring < Distances.Length; ring++)
            {
                Color tint = color;
                tint.a *= Opacities[ring];
                for (int corner = 0; corner < 4; corner++)
                {
                    Vector2 center = new(corner is 0 or 3 ? cornerCenter.x : -cornerCenter.x,
                        corner < 2 ? cornerCenter.y : -cornerCenter.y);
                    for (int step = 0; step < CornerSteps; step++)
                    {
                        float angle = (corner + step / (float)(CornerSteps - 1)) * Mathf.PI * .5f;
                        var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (5f + Distances[ring]);
                        mesh.AddVert(rect.center + center + offset, tint, Vector2.zero);
                    }
                }
            }
            for (int ring = 0; ring < Distances.Length - 1; ring++)
                for (int i = 0; i < PointsPerRing; i++)
                {
                    int inner = ring * PointsPerRing + i;
                    int next = ring * PointsPerRing + (i + 1) % PointsPerRing;
                    mesh.AddTriangle(inner, inner + PointsPerRing, next + PointsPerRing);
                    mesh.AddTriangle(inner, next + PointsPerRing, next);
                }
        }
    }
}
