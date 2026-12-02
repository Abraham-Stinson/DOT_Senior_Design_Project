using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using PirateGame.Gameplay.Territory;
using PirateGame.Gameplay.Economy;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PirateGame.Gameplay.Buildings
{
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(ZeppelinMotor), typeof(ZeppelinLocalInput), typeof(Rigidbody2D))]
    public sealed class ZeppelinTowerController : MonoBehaviour
    {
        [Header("Player")]
        [SerializeField] private TerritoryOwner owner = TerritoryOwner.Blue;
        [Header("References")]
        [SerializeField] private BuildingPlacementController buildingPlacement;
        [SerializeField] private GoldEconomy goldEconomy;
        [SerializeField] private Transform projectilesRoot;
        [Header("Docking")]
        [SerializeField, Min(.1f)] private float dockDistance = 1.2f;
        [Header("Runtime State")]
        [SerializeField] private bool isDocked;
        [SerializeField] private CannonTower dockedTower;
        [SerializeField] private ShieldTower dockedShield;
        private ZeppelinMotor motor;
        private ZeppelinLocalInput localInput;
        private Rigidbody2D rb;
        private CannonTower nearbyCannon;
        private ShieldTower nearbyShield;
        private TowerInteractionView shownView;
        private readonly List<SpriteRenderer> hiddenVisuals = new();
        private readonly List<bool> previousVisualStates = new();

        public bool IsDocked => isDocked;
        public CannonTower DockedTower => dockedTower;
        public ShieldTower DockedShield => dockedShield;
        private Transform DockPoint => dockedTower != null ? dockedTower.DockPoint : dockedShield != null ? dockedShield.DockPoint : null;
        private bool ValidDock => dockedTower != null ? dockedTower.isActiveAndEnabled && dockedTower.IsOccupied : dockedShield != null && dockedShield.isActiveAndEnabled && dockedShield.IsOccupied;

        private void Awake()
        {
            motor = GetComponent<ZeppelinMotor>();
            localInput = GetComponent<ZeppelinLocalInput>();
            rb = GetComponent<Rigidbody2D>();
        }
        private bool CanOperate() => Application.isEditor && SceneManager.sceneCount == 1 &&
            gameObject.scene == SceneManager.GetActiveScene() && gameObject.scene.name == "Level_01" &&
            buildingPlacement != null && (owner == TerritoryOwner.Blue || owner == TerritoryOwner.Red);

        private void Update()
        {
            if (!CanOperate()) { ClearFocus(); if (isDocked) Undock(); return; }
            if (Time.timeScale <= 0f) return;
            if (isDocked && (!ValidDock || DockPoint == null)) { Undock(); ClearFocus(); return; }
            if (isDocked)
            {
                if (DockPressed()) { Undock(); RefreshNearby(); return; }
                Vector2 input = ReadAimInput();
                if (dockedTower != null) dockedTower.AdjustAim(input, Time.deltaTime);
                else if (dockedShield != null) dockedShield.AdjustAim(input, Time.deltaTime);
                if (UpgradePressed())
                {
                    if (dockedTower != null) dockedTower.TryUpgrade(owner, goldEconomy);
                    else if (dockedShield != null) dockedShield.TryUpgrade(owner, goldEconomy);
                }
                else if (FirePressed())
                {
                    bool used = dockedTower != null ? dockedTower.TryFire(projectilesRoot)
                        : dockedShield != null && dockedShield.TryFire(projectilesRoot);
                    if (used)
                    {
                        // Prevent the same Space/Enter press from purchasing a building.
                        buildingPlacement.SuppressActionThisFrame();
                        Undock();
                        RefreshNearby();
                        return;
                    }
                }
                ShowFocus(dockedTower != null ? dockedTower.gameObject : dockedShield.gameObject, true);
                return;
            }

            RefreshNearby();
            if (DockPressed()) TryDock();
            else if (UpgradePressed())
            {
                GameObject target = NearbyObject;
                if (target != null && target.TryGetComponent<BuildingUpgrade>(out var upgrade))
                    upgrade.TryUpgrade(owner, goldEconomy);
                ShowFocus(target, false);
            }
        }

        private GameObject NearbyObject => nearbyCannon != null ? nearbyCannon.gameObject
            : nearbyShield != null ? nearbyShield.gameObject : null;

        private void RefreshNearby()
        {
            nearbyCannon = null; nearbyShield = null;
            if (!localInput.enabled || !buildingPlacement.enabled || buildingPlacement.IsCarrying)
            { ClearFocus(); return; }
            float best = dockDistance;
            foreach (var t in CannonTower.ActiveTowers)
            {
                if (t == null || !t.isActiveAndEnabled || t.IsOccupied || t.Owner != owner || t.DockPoint == null || t.gameObject.scene != gameObject.scene) continue;
                float d = Vector2.Distance(rb.position, t.DockPoint.position);
                if (d > best) continue;
                nearbyCannon = t; nearbyShield = null; best = d;
            }
            foreach (var t in ShieldTower.ActiveTowers)
            {
                if (t == null || !t.isActiveAndEnabled || t.IsOccupied || t.Owner != owner || t.DockPoint == null || t.gameObject.scene != gameObject.scene) continue;
                float d = Vector2.Distance(rb.position, t.DockPoint.position);
                if (d > best) continue;
                nearbyCannon = null; nearbyShield = t; best = d;
            }
            ShowFocus(NearbyObject, false);
        }

        private void ShowFocus(GameObject target, bool docked)
        {
            var view = target != null ? target.GetComponent<TowerInteractionView>() : null;
            if (view != shownView) ClearFocus();
            shownView = view;
            if (view != null) view.SetFocus(docked, owner, goldEconomy);
        }

        private void ClearFocus()
        {
            if (shownView != null) shownView.ClearFocus();
            shownView = null;
        }

        private void FixedUpdate()
        {
            if (CanOperate() && isDocked && ValidDock && DockPoint != null)
                rb.MovePosition((Vector2)DockPoint.position);
        }

        private void TryDock()
        {
            if (!localInput.enabled || !buildingPlacement.enabled || buildingPlacement.IsCarrying) return;
            CannonTower cannon = nearbyCannon;
            ShieldTower shield = nearbyShield;
            if (cannon != null) { if (cannon.CooldownRemaining > 0f || !cannon.TryOccupy(owner)) return; }
            else if (shield != null) { if (shield.CooldownRemaining > 0f || !shield.TryOccupy(owner)) return; }
            else return;
            buildingPlacement.SuppressActionThisFrame();
            buildingPlacement.enabled = false;
            localInput.enabled = false;
            motor.SetMovementEnabled(false);
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            dockedTower = cannon; dockedShield = shield; isDocked = true;
            rb.position = DockPoint.position;
            HideZeppelinVisuals();
            ShowFocus(cannon != null ? cannon.gameObject : shield.gameObject, true);
            Debug.Log($"[Tower] {owner} docked to {(shield != null ? "Shield" : "Cannon")}.");
        }

        private void HideZeppelinVisuals()
        {
            hiddenVisuals.Clear(); previousVisualStates.Clear();
            foreach (var visual in GetComponentsInChildren<SpriteRenderer>(true))
            {
                hiddenVisuals.Add(visual); previousVisualStates.Add(visual.enabled);
                visual.enabled = false;
            }
        }

        private void RestoreZeppelinVisuals()
        {
            for (int i = 0; i < hiddenVisuals.Count; i++)
                if (hiddenVisuals[i] != null) hiddenVisuals[i].enabled = previousVisualStates[i];
            hiddenVisuals.Clear(); previousVisualStates.Clear();
        }

        private void Undock()
        {
            if (!isDocked) return;
            if (dockedTower != null) dockedTower.Release();
            if (dockedShield != null) dockedShield.Release();
            dockedTower = null; dockedShield = null; isDocked = false;
            RestoreZeppelinVisuals();
            ClearFocus();
            if (motor != null) { motor.SetMoveInput(Vector2.zero); motor.SetMovementEnabled(true); }
            if (localInput != null) localInput.enabled = true;
            if (buildingPlacement != null) { buildingPlacement.SuppressActionThisFrame(); buildingPlacement.enabled = true; }
            Debug.Log($"[Tower] {owner} undocked.");
        }
        private Vector2 ReadAimInput()
        {
            Vector2 input = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;
            if (k == null) return input;
            if (owner == TerritoryOwner.Blue)
            {
                if (k.aKey.isPressed) input.x--; if (k.dKey.isPressed) input.x++;
                if (k.wKey.isPressed) input.y++; if (k.sKey.isPressed) input.y--;
            }
            else
            {
                if (k.leftArrowKey.isPressed) input.x--; if (k.rightArrowKey.isPressed) input.x++;
                if (k.upArrowKey.isPressed) input.y++; if (k.downArrowKey.isPressed) input.y--;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (owner == TerritoryOwner.Blue)
            {
                if (Input.GetKey(KeyCode.A)) input.x--; if (Input.GetKey(KeyCode.D)) input.x++;
                if (Input.GetKey(KeyCode.W)) input.y++; if (Input.GetKey(KeyCode.S)) input.y--;
            }
            else
            {
                if (Input.GetKey(KeyCode.LeftArrow)) input.x--; if (Input.GetKey(KeyCode.RightArrow)) input.x++;
                if (Input.GetKey(KeyCode.UpArrow)) input.y++; if (Input.GetKey(KeyCode.DownArrow)) input.y--;
            }
#endif
            return input;
        }
        private bool DockPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            return k != null && (owner == TerritoryOwner.Blue ? k.eKey.wasPressedThisFrame : k.rightCtrlKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(owner == TerritoryOwner.Blue ? KeyCode.E : KeyCode.RightControl);
#else
            return false;
#endif
        }
        private bool FirePressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            return k != null && (owner == TerritoryOwner.Blue ? k.spaceKey.wasPressedThisFrame : k.enterKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(owner == TerritoryOwner.Blue ? KeyCode.Space : KeyCode.Return);
#else
            return false;
#endif
        }
        private bool UpgradePressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            return k != null && (owner == TerritoryOwner.Blue ? k.leftShiftKey.wasPressedThisFrame : k.rightShiftKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(owner == TerritoryOwner.Blue ? KeyCode.LeftShift : KeyCode.RightShift);
#else
            return false;
#endif
        }
        private void OnDisable() { Undock(); ClearFocus(); RestoreZeppelinVisuals(); }
    }
}
