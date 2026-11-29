
#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;

namespace PirateGame.Gameplay.Terrain
{
    public static class TerrainSurfaceLayerTests
    {
        [MenuItem("Tools/Gameplay/Terrain/Run Surface Layer Tests")]
        public static void RunTests()
        {
            int passed = 0;
            int total = 0;

            const int x = 400;

            // Test 1: Initial continuous terrain.
            TerrainMask normal =
                TerrainMask.CreateLevel01();

            bool captured =
                TerrainSurfaceLayer.TryCapture(
                    normal, x, 236, 3,
                    out var normalSurface);

            Check(
                captured &&
                normalSurface.TopY == 236 &&
                normalSurface.BottomY == 0,
                "Initial surface detection",
                ref passed, ref total);

            // Test 2: Normal crater.
            normal.EraseCircle(x, 236, 42);

            Check(
                TerrainSurfaceLayer.IsSameLayer(
                    normal, normalSurface, x, 193),
                "Normal crater landing",
                ref passed, ref total);

            // Test 3: Empty pixels cannot support buildings.
            Check(
                !TerrainSurfaceLayer.IsSameLayer(
                    normal, normalSurface, x, 236),
                "Destroyed pixel rejected",
                ref passed, ref total);

            // Test 4: Existing underground cavity.
            TerrainMask layered =
                TerrainMask.CreateLevel01();

            layered.EraseCircle(x, 120, 25);

            captured =
                TerrainSurfaceLayer.TryCapture(
                    layered, x, 236, 3,
                    out var upperSurface);

            Check(
                captured &&
                upperSurface.TopY == 236 &&
                upperSurface.BottomY == 146,
                "Upper layer above cavity",
                ref passed, ref total);

            // Test 5: Destroy the upper layer.
            layered.EraseCircle(x, 210, 75);

            Check(
                layered.IsSolid(x, 94) &&
                !TerrainSurfaceLayer.IsSameLayer(
                    layered, upperSurface, x, 94),
                "Lower layer landing rejected",
                ref passed, ref total);

            // Test 6: Both layers remain part of one terrain.
            TerrainTopology topology = new TerrainTopology();

            topology.Rebuild(layered);

            Check(
                topology.ComponentCount == 1,
                "Connected terrain with different layers",
                ref passed, ref total);

            // Test 7: No support in empty sky.
            Check(
                !TerrainSurfaceLayer.TryCapture(
                    layered, x, 300, 3, out _),
                "Empty sky rejected",
                ref passed, ref total);

            // Test 8: Notification before mutation.
            TerrainMask eventMask =
                TerrainMask.CreateLevel01();

            int notifications = 0;
            bool wasSolid = false;

            eventMask.EraseCircle(
                x, 236, 42,
                () =>
                {
                    notifications++;
                    wasSolid = eventMask.IsSolid(x, 236);
                });

            Check(
                notifications == 1 &&
                wasSolid &&
                !eventMask.IsSolid(x, 236),
                "Notification before terrain mutation",
                ref passed, ref total);

            // Test 9: No notification on empty area.
            int removed = eventMask.EraseCircle(
                x, 236, 42,
                () => notifications++);

            Check(
                removed == 0 &&
                notifications == 1,
                "Empty blast does not notify",
                ref passed, ref total);

            if (passed == total)
            {
                Debug.Log(
                    $"[Surface Layer Tests] " +
                    $"{passed}/{total} PASSED");
            }
            else
            {
                Debug.LogError(
                    $"[Surface Layer Tests] " +
                    $"{passed}/{total} PASSED");
            }
        }

        private static void Check(
            bool result,
            string testName,
            ref int passed,
            ref int total)
        {
            total++;

            if (result)
            {
                passed++;
                Debug.Log($"[PASS] {testName}");
            }
            else
            {
                Debug.LogError($"[FAIL] {testName}");
            }
        }
    }
}

#endif
