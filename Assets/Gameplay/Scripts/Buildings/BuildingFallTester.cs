using UnityEngine;

namespace PirateGame.Gameplay.Terrain
{
    // Retains the original scene references and the direct-Editor scenario controls.
    public sealed class BuildingFallTester : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [SerializeField] GameObject prototype;
        [SerializeField, Min(1)] int buildingId = 1;
        [SerializeField] DestructibleTerrain sourceTerrain;
        [SerializeField] DestructibleTerrain[] otherTerrains;
        [SerializeField] float gravity = 9.81f, worldKillY = -6.5f;

#endif

        void Start()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!GameplayDebugTools.Enabled)
            {
                gameObject.SetActive(false);
                return;
            }

            var launch = FindFirstObjectByType<BattleLaunchService>();
            if (launch && launch.Context != null)
            {
                Spawn(buildingId, -.65f, launch);
                Spawn(buildingId + 1, .65f, launch);
                gameObject.SetActive(false);
                return;
            }
            Initialize(gameObject, buildingId, launch);
#else
            gameObject.SetActive(false);
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        void Spawn(int id, float horizontalOffset, BattleLaunchService launch)
        {
            var position = transform.position + Vector3.right * horizontalOffset;
            var actor = Instantiate(prototype, position, transform.rotation, transform.parent);
            actor.transform.localScale = transform.localScale;
            Initialize(actor, id, launch);
        }

        void Initialize(GameObject actor, int id, BattleLaunchService launch)
        {
            var runtime = actor.GetComponent<BuildingActor>() ?? actor.AddComponent<BuildingActor>();
            runtime.Initialize(id, sourceTerrain, otherTerrains, gravity, worldKillY, launch);
            actor.AddComponent<DevelopmentBuildingInput>();
            var support = actor.GetComponent<BuildingSupport>();
            Debug.Log($"[Building E3.1] id={id} position={actor.transform.position:F6} " +
                $"support={(support ? (support.Initialized ? support.Phase.ToString() : "Uninitialized") : "Replica")}");
        }
#endif
    }
}
