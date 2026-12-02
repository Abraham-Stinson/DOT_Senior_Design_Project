
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PirateGame.Gameplay.Terrain
{
    [DefaultExecutionOrder(-100)]
    public sealed class TerrainLayerScenarioTester
        : MonoBehaviour
    {
#if UNITY_EDITOR
        [Header("Terrain Reference")]
        [SerializeField]
        private DestructibleTerrain terrain;

        [Header("Scenario Configuration")]
        [SerializeField]
        private bool prepareOnStart = false;

        [SerializeField]
        private bool openCavity = false;

        [Header("Cavity")]
        [SerializeField]
        private int cavityX = 400;

        [SerializeField]
        private int cavityY = 100;

        [SerializeField, Min(1)]
        private int cavityRadius = 50;

        [Header("Roof Destruction")]
        [SerializeField]
        private int blastX = 400;

        [SerializeField]
        private int blastY = 210;

        [SerializeField, Min(1)]
        private int blastRadius = 85;

        private bool prepared;
        private bool roofDestroyed;

        private bool CanRun()
        {
            return GameplayDebugTools.Enabled &&
                   Application.isPlaying &&
                   isActiveAndEnabled &&
                   SceneManager.sceneCount == 1 &&
                   gameObject.scene ==
                       SceneManager.GetActiveScene() &&
                   gameObject.scene.name == "Level_01" &&
                   terrain != null &&
                   terrain.Mask != null &&
                   terrain.Topology != null;
        }

        private void Start()
        {
            if (!CanRun())
                return;

            if (prepareOnStart)
                CreateCavity();
        }

        [ContextMenu("1. Create Cavity")]
        private void CreateCavity()
        {
            if (!CanRun() || prepared)
                return;

            int removed = 0;

            if (openCavity)
            {
                int step = Mathf.Max(
                    1, cavityRadius / 2);

                for (int x = cavityX;
                     x < TerrainMask.Width + cavityRadius;
                     x += step)
                {
                    removed += terrain.ApplyDestruction(
                        x,
                        cavityY,
                        cavityRadius);
                }
            }
            else
            {
                removed = terrain.ApplyDestruction(
                    cavityX,
                    cavityY,
                    cavityRadius);
            }

            prepared = removed > 0;

            Debug.Log(
                $"[Layer Test] " +
                $"Cavity: {(openCavity ? "Open" : "Closed")} | " +
                $"Created: {(prepareOnStart ? "Initial" : "Dynamic")} | " +
                $"Removed: {removed}px | " +
                $"Components: " +
                $"{terrain.Topology.ComponentCount}");

            if (terrain.Topology.ComponentCount != 1)
            {
                Debug.LogWarning(
                    "[Layer Test] Expected one connected component.");
            }
        }

        [ContextMenu("2. Destroy Tower Support")]
        private void DestroyRoof()
        {
            if (!CanRun() ||
                !prepared ||
                roofDestroyed)
            {
                return;
            }

            int removed = terrain.ApplyDestruction(
                blastX,
                blastY,
                blastRadius);

            roofDestroyed = removed > 0;

            Debug.Log(
                $"[Layer Test] Roof destroyed. " +
                $"Removed: {removed}px | " +
                $"Components: " +
                $"{terrain.Topology.ComponentCount}");
        }
#endif
    }
}
