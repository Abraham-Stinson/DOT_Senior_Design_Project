
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PirateGame.Gameplay.Terrain
{
    public sealed class TerrainSeparationTester
        : MonoBehaviour
    {
#if UNITY_EDITOR
        [Header("Terrain Reference")]
        [SerializeField]
        private DestructibleTerrain terrain;

        private bool separated;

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

        [ContextMenu("1. Separate Terrain")]
        private void SeparateTerrain()
        {
            if (!CanRun() || separated)
                return;

            if (terrain.Topology.ComponentCount != 1)
            {
                Debug.LogWarning(
                    "[Separation Test] Restart Play Mode.");

                return;
            }

            int removed = 0;

            for (int x = 0; x < TerrainMask.Width; x += 32)
            {
                removed += terrain.ApplyDestruction(
                    x,
                    165,
                    32);
            }

            int upperComponent =
                terrain.Topology.GetComponentId(400, 236);

            int lowerComponent =
                terrain.Topology.GetComponentId(400, 100);

            separated =
                terrain.Topology.ComponentCount == 2 &&
                upperComponent != 0 &&
                lowerComponent != 0 &&
                upperComponent != lowerComponent;

            Debug.Log(
                $"[Separation Test] Removed: {removed}px | " +
                $"Components: {terrain.Topology.ComponentCount} | " +
                $"Upper: {upperComponent} | " +
                $"Lower: {lowerComponent}");

            if (separated)
            {
                Debug.Log(
                    "[Separation Test] Terrain separated successfully.");
            }
            else
            {
                Debug.LogError(
                    "[Separation Test] Separation failed.");
            }
        }

        [ContextMenu("2. Destroy Tower Support")]
        private void DestroyTowerSupport()
        {
            if (!CanRun() || !separated)
                return;

            int removed = terrain.ApplyDestruction(
                400,
                220,
                64);

            Debug.Log(
                $"[Separation Test] Tower support destroyed. " +
                $"Removed: {removed}px | " +
                $"Components: {terrain.Topology.ComponentCount}");
        }
#endif
    }
}
