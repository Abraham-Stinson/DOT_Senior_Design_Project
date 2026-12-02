#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.InputSystem;

namespace PirateGame.Gameplay.Terrain
{
    internal sealed class DevelopmentBuildingInput : MonoBehaviour
    {
        BuildingActor actor;
        void Awake() => actor = GetComponent<BuildingActor>();

        void Update()
        {
            if (!GameplayDebugTools.Enabled) return;

            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.leftShiftKey.isPressed) return;
            bool requested = (actor.BuildingId == 1 && keyboard.f9Key.wasPressedThisFrame) ||
                (actor.BuildingId == 2 && keyboard.f8Key.wasPressedThisFrame);
            if (requested) actor.TryDestroy(DestructionReason.DevelopmentTest);
        }
    }
}
#endif
