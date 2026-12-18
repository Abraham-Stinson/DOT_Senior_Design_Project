using UnityEngine;
using PirateGame.Audio;
using PirateGame.Gameplay.Territory;

namespace PirateGame.Gameplay.Buildings
{
    [DisallowMultipleComponent]
    public sealed class ShieldLayer : MonoBehaviour
    {
        private EdgeCollider2D edge;
        private bool intact;
        public TerritoryOwner Owner { get; private set; }
        public bool IsIntact => intact && isActiveAndEnabled && edge != null && edge.enabled;

        internal void Initialize(TerritoryOwner owner, Vector2[] points)
        {
            Owner = owner;
            edge = gameObject.AddComponent<EdgeCollider2D>();
            edge.isTrigger = true;
            edge.edgeRadius = 0.012f;
            edge.points = points;
            intact = true;
        }

        public bool TryBreak()
        {
            if (!IsIntact || BattleSessionBootstrap.IsReplica(gameObject.scene)) return false;
            intact = false;
            edge.enabled = false;
            GameAudio.PlayShieldLayerBroken(transform.position);
            gameObject.SetActive(false);
            Debug.Log($"[Shield] {Owner} layer broken.");
            return true;
        }
    }
}
