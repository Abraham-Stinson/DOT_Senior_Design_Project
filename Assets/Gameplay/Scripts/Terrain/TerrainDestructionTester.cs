
using UnityEngine;
using UnityEngine.SceneManagement;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PirateGame.Gameplay.Terrain
{
    [RequireComponent(typeof(DestructibleTerrain))]
    public sealed class TerrainDestructionTester : MonoBehaviour
    {
        [Header("Test Configuration")]
        [SerializeField] private Camera battleCamera;

        [SerializeField, Range(0.1f, 2f)]
        private float explosionRadius = 0.65f;

        private DestructibleTerrain terrain;

        private void Awake()
        {
            terrain = GetComponent<DestructibleTerrain>();
        }

        private void Update()
        {
            // Only allow direct Editor testing.
            if (!Application.isEditor)
                return;

            if (SceneManager.sceneCount != 1 ||
                gameObject.scene != SceneManager.GetActiveScene() ||
                gameObject.scene.name != "Level_01")
                return;

            if (battleCamera == null ||
                terrain.Mask == null)
                return;

            Vector2 mousePosition;

#if ENABLE_INPUT_SYSTEM

            Mouse mouse = Mouse.current;

            if (mouse == null ||
                !mouse.leftButton.wasPressedThisFrame)
                return;

            mousePosition = mouse.position.ReadValue();

#elif ENABLE_LEGACY_INPUT_MANAGER

            if (!Input.GetMouseButtonDown(0))
                return;

            mousePosition = Input.mousePosition;

#else
            return;
#endif

            Ray ray = battleCamera.ScreenPointToRay(
                mousePosition);

            Plane terrainPlane = new Plane(
                terrain.transform.forward,
                terrain.transform.position);

            if (!terrainPlane.Raycast(ray, out float distance))
                return;

            Vector3 worldPosition = ray.GetPoint(distance);

            Vector3 localPosition =
                terrain.transform.InverseTransformPoint(
                    worldPosition);

            int pixelX = Mathf.FloorToInt(
                localPosition.x * TerrainMask.PixelsPerUnit);

            int pixelY = Mathf.FloorToInt(
                localPosition.y * TerrainMask.PixelsPerUnit);

            int pixelRadius = Mathf.Max(
                1,
                Mathf.RoundToInt(
                    explosionRadius *
                    TerrainMask.PixelsPerUnit));

            int removed = terrain.ApplyDestruction(
                pixelX,
                pixelY,
                pixelRadius);

            Debug.Log(
                $"[Terrain Test] Center: ({pixelX}, {pixelY}) " +
                $"Radius: {pixelRadius}px | " +
                $"Removed: {removed}px");
        }
    }
}
