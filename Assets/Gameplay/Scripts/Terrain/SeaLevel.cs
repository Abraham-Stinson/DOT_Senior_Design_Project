using PirateGame.Gameplay.Buildings;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PirateGame.Gameplay.Terrain
{
    [DisallowMultipleComponent]
    public sealed class SeaLevel : MonoBehaviour
    {
        [SerializeField] private CannonProjectile impactPrefab;

        public float Height => transform.position.y;

        internal static SeaLevel FindIn(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren<SeaLevel>() is { } sea && sea.isActiveAndEnabled)
                    return sea;
            return null;
        }

        internal bool IsDry(DestructibleTerrain terrain, Vector2Int contact) =>
            terrain.Grid.CellToWorld(new Vector2(contact.x, contact.y + 1)).y > Height;

        internal bool IsDry(BuildingGroundPose pose) =>
            pose.Anchor.y > Height && IsDry(pose.Surface.Terrain, pose.SupportCell);

        internal void ShowImpact(Vector3 point, float diameter)
        {
            if (impactPrefab)
                Instantiate(impactPrefab, point, Quaternion.identity, transform).PlayImpactOnly(diameter);
        }
    }
}
