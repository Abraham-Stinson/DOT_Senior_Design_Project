using UnityEngine;
using UnityEngine.UI;

namespace PirateGame.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ObjectiveTargetArrow : MaskableGraphic
    {
        private static readonly Vector2[] Shape =
        {
            new(.31f, .96f), new(.69f, .96f), new(.69f, .51f), new(.98f, .51f),
            new(.50f, .04f), new(.02f, .51f), new(.31f, .51f)
        };

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            mesh.AddVert(rect.center, color, Vector2.zero);
            for (int i = 0; i < Shape.Length; i++)
            {
                Vector2 corner = Shape[i];
                Vector2 start = Vector2.Lerp(corner, Shape[(i + Shape.Length - 1) % Shape.Length], .14f);
                Vector2 end = Vector2.Lerp(corner, Shape[(i + 1) % Shape.Length], .14f);
                for (int step = 0; step <= 3; step++)
                {
                    float t = step / 3f;
                    Vector2 point = Vector2.Lerp(Vector2.Lerp(start, corner, t), Vector2.Lerp(corner, end, t), t);
                    mesh.AddVert(rect.min + Vector2.Scale(rect.size, point), color, Vector2.zero);
                }
            }
            for (int i = 1; i < mesh.currentVertCount; i++)
                mesh.AddTriangle(0, i, i + 1 < mesh.currentVertCount ? i + 1 : 1);
        }
    }
}
