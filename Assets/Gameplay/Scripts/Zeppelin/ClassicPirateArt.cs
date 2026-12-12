using System;
using UnityEngine;
using PirateGame.Gameplay.Territory;

namespace PirateGame.Gameplay
{
    public sealed class ClassicPirateArt : MonoBehaviour
    {
        [Serializable]
        struct TeamSprite
        {
            public SpriteRenderer renderer;
            public Sprite blue, red;
        }

        [SerializeField] Transform visualRoot, dockPoint, cargoAnchor, hook;
        [SerializeField] GameObject[] openLocks, closedLocks;
        [SerializeField] TeamSprite[] pieces;
        [SerializeField] bool redByDefault;
        Vector3 hookRest;

        public Vector3 DockPoint => dockPoint.position;
        public Vector3 CargoPoint => cargoAnchor.position;
        public bool FacingRight => visualRoot.localScale.x < 0f;

        public bool TryGetVisualBounds(out Bounds bounds)
        {
            bounds = default;
            bool found = false;
            foreach (var piece in pieces)
            {
                var renderer = piece.renderer;
                if (!renderer || !renderer.enabled || !renderer.gameObject.activeInHierarchy || !renderer.sprite) continue;
                if (found) bounds.Encapsulate(renderer.bounds);
                else bounds = renderer.bounds;
                found = true;
            }
            return found;
        }

        void Awake()
        {
            if (hook) hookRest = hook.localPosition;
            var health = GetComponent<Combat.CombatHealth>();
            SetTeam(health ? health.Owner : redByDefault ? TerritoryOwner.Red : TerritoryOwner.Blue);
            SetDockPose(false);
        }

        public void SetTeam(TerritoryOwner team)
        {
            bool blue = team == TerritoryOwner.Blue;
            foreach (var part in pieces) part.renderer.sprite = blue ? part.blue : part.red;
            Face(blue);
        }

        public void Face(bool right) => visualRoot.localScale = new Vector3(right ? -1f : 1f, 1f, 1f);

        public void SetDockPose(bool docked)
        {
            if (hook) hook.localPosition = hookRest + Vector3.up * (docked ? .155f : 0f);
            foreach (var part in openLocks) part.SetActive(!docked);
            foreach (var part in closedLocks) part.SetActive(docked);
        }
    }
}
