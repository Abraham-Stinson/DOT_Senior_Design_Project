using PirateGame.Gameplay.Buildings;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PirateGame.Gameplay.Terrain
{
    [DisallowMultipleComponent]
    public sealed class SeaLevel : MonoBehaviour
    {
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
            BattleEffects.Play(gameObject.scene, BattleEffects.Cue.Water,
                new Vector2(point.x, Height), Vector2.up, Mathf.Clamp(diameter, .55f, 1.55f));
        }
    }
}
