using System;
using UnityEngine;
using PirateGame.Gameplay.Buildings;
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
        [SerializeField] Transform propeller;
        [SerializeField, Range(0f, 18f)] float tenderPitch = 10f;
        [SerializeField, Min(.1f)] float pitchResponse = 9f;
        [SerializeField, Min(.04f)] float wakeInterval = .055f;
        [SerializeField, Range(0f, 2f)] float wakeStrength = 1f;
        [SerializeField] GameObject[] openLocks, closedLocks;
        [SerializeField] TeamSprite[] pieces;
        [SerializeField] bool redByDefault;
        Vector3 hookRest;
        ZeppelinMotor tender;
        ZeppelinTowerController controller;
        Transform pitchPivot;
        Vector2 previousPosition;
        Vector2 observedVelocity;
        float lastSample, pitch, nextWake;
        bool docked;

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
            tender = GetComponent<ZeppelinMotor>();
            if (tender)
            {
                controller = GetComponent<ZeppelinTowerController>();
                pitchPivot = new GameObject("Tender visual pitch").transform;
                pitchPivot.SetParent(visualRoot, false);
                for (int i = visualRoot.childCount - 2; i >= 0; i--)
                {
                    var child = visualRoot.GetChild(i);
                    if (child != dockPoint && child != cargoAnchor) child.SetParent(pitchPivot, false);
                }
                previousPosition = transform.position;
                lastSample = Time.fixedTime;
            }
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
            this.docked = docked;
            if (hook) hook.localPosition = hookRest + Vector3.up * (docked ? .155f : 0f);
            foreach (var part in openLocks) part.SetActive(!docked);
            foreach (var part in closedLocks) part.SetActive(docked);
        }

        void LateUpdate()
        {
            if (!pitchPivot || Time.deltaTime <= 0f) return;
            Vector2 position = transform.position;
            float delta = Time.fixedTime - lastSample;
            if (delta > 0f)
            {
                var sample = (position - previousPosition) / delta;
                // Hard docking snaps and scene warps should not produce a wake.
                observedVelocity = sample.magnitude <= tender.MoveSpeed * 1.65f ? sample : Vector2.zero;
                previousPosition = position;
                lastSample = Time.fixedTime;
            }
            bool berthed = docked || controller && controller.FlightPresentationDocked;
            float vertical = berthed ? 0f : Mathf.Clamp(observedVelocity.y / tender.MoveSpeed, -1f, 1f);
            pitch = Mathf.Lerp(pitch, tenderPitch * vertical, 1f - Mathf.Exp(-pitchResponse * Time.deltaTime));
            // Mirroring the visual parent also mirrors this local tilt.
            pitchPivot.localRotation = Quaternion.Euler(0f, 0f, -pitch);

            float speed = Mathf.InverseLerp(.25f, tender.MoveSpeed, observedVelocity.magnitude);
            if (berthed || !propeller || speed <= 0f || Time.time < nextWake) return;
            nextWake = Time.time + wakeInterval / Mathf.Max(.22f, speed);
            var back = (Vector2)pitchPivot.TransformVector(Vector3.right);
            BattleEffects.Play(gameObject.scene, BattleEffects.Cue.Wake, (Vector2)propeller.position + back * .13f,
                back, wakeStrength * Mathf.Lerp(.34f, 1f, speed));
        }
    }
}
