using UnityEngine;

namespace PirateGame.Gameplay.Terrain
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    [AddComponentMenu("Pirate Game/Debug/Terrain Surface Probe")]
#endif
    public sealed class TerrainSurfaceProbe : MonoBehaviour
    {
#if UNITY_EDITOR
        [SerializeField] private bool showInSceneView;
        [SerializeField] private DestructibleTerrain terrain;
        [SerializeField, Min(0f)] private float footWidth = 1f;
        [SerializeField, Min(0f)] private float maxDrop = 2f;
        [SerializeField] private SurfaceSampling sampling = SurfaceSampling.Default;

        private void OnDrawGizmos()
        {
            if (!showInSceneView || !Application.isPlaying || !UnityEditor.SceneView.currentDrawingSceneView)
                return;

            System.Span<SurfaceSample> samples = stackalloc SurfaceSample[SurfaceSampling.MaxSamples];
            var query = new SurfaceQuery(transform.position, footWidth, maxDrop, sampling);
            SurfaceResult result = DynamicSurfaceSolver.FindBelow(terrain, query, samples, out int count);
            for (int i = 0; i < count; i++)
            {
                SurfaceSample sample = samples[i];
                Gizmos.color = SampleColor(sample.Status);
                Gizmos.DrawWireSphere(sample.Start, 0.025f);
                Gizmos.DrawLine(sample.Start, sample.End);
                Gizmos.DrawSphere(sample.End, 0.025f);
            }

            if (!result.Found)
            {
                UnityEditor.Handles.Label(transform.position, result.Status.ToString());
                return;
            }

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(result.Contact, result.Contact + 0.35f * result.Normal);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(result.Contact - 0.3f * result.Tangent, result.Contact + 0.3f * result.Tangent);
            Gizmos.color = Color.green;
            float y = result.Contact.y - 0.06f;
            Vector2 left = new Vector2(result.SupportInterval.x, y);
            Vector2 right = new Vector2(result.SupportInterval.y, y);
            Gizmos.DrawLine(left, right);
            Gizmos.DrawLine(left - 0.04f * Vector2.up, left + 0.04f * Vector2.up);
            Gizmos.DrawLine(right - 0.04f * Vector2.up, right + 0.04f * Vector2.up);

            string angle = result.HasReliableSlope ? $"{result.SlopeDegrees:F1}°" : "insufficient samples";
            UnityEditor.Handles.Label(result.Contact + 0.38f * Vector2.up,
                $"Terrain {result.TerrainId}, component {result.ComponentId}, rev {result.Revision}\n" +
                $"Slope {angle}, support {result.SupportWidth:F2} ({result.SupportedFraction:P0})");
        }

        private static Color SampleColor(SurfaceSampleStatus status) => status switch
        {
            SurfaceSampleStatus.Supporting => Color.green,
            SurfaceSampleStatus.FitOnly => Color.cyan,
            SurfaceSampleStatus.OtherComponent => Color.magenta,
            SurfaceSampleStatus.OutsideFit => new Color(1f, 0.55f, 0f),
            _ => Color.red
        };
#endif
    }
}
