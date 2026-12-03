using System.Collections.Generic;
using UnityEngine;
using PirateGame.Gameplay.Territory;
using PirateGame.Gameplay.Economy;
using PirateGame.Gameplay.Combat;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PirateGame.Gameplay.Buildings
{
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(ZeppelinMotor), typeof(Rigidbody2D))]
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

        [SerializeField, Min(.1f)] private float sellSeconds = 1.5f;
        Transform focus;
        BuildingConstruction sellTarget;
        float sellHeld;
        bool maySell;
        internal BuildingPlacementController Placement => buildingPlacement;
        internal Transform Focus => focus;
        internal readonly struct CommandHint
        {
            public readonly string Key, Action;
            public readonly int Cost;
            public readonly bool Available;
            public CommandHint(string key, string action, int cost, bool available)
            { Key = key; Action = action; Cost = cost; Available = available; }
        }

        readonly CommandHint[] hints = new CommandHint[3];
        internal int HintCount { get; private set; }
        internal CommandHint HintAt(int index) => hints[index];
        void AddHint(string key, string action, int cost = -1, bool available = true) =>
            hints[HintCount++] = new CommandHint(key, action, cost, available);
        internal float SellProgress => sellHeld / sellSeconds;
        internal bool LargeHighlight => PilotHidden || buildingPlacement.ShopOpen;
        OnlineBattle online;
        bool replica;
        bool hidesPilot;
        internal bool StandardKeys => online || owner == TerritoryOwner.Blue;
        bool UsesContext => online || BattleSessionBootstrap.IsOfflineMatch(gameObject.scene);
        internal bool PilotHidden => isDocked || hidesPilot;

        internal void BindOnline(OnlineBattle battle, BuildingPlacementController placement, ZeppelinTowerController authored)
        {
            online = battle;
            replica = !battle.Host;
            owner = placement.Owner;
            buildingPlacement = placement;
            goldEconomy = authored.goldEconomy;
            projectilesRoot = authored.projectilesRoot;
            dockDistance = authored.dockDistance;
            sellSeconds = authored.sellSeconds;
            if (localInput) localInput.enabled = false;
        }

        internal void PresentReplica(Transform target, BattleSeatView view)
        {
            if (!replica) return;
            focus = target;
            HintCount = Mathf.Min(view.HintCount,hints.Length);
            if (HintCount > 0) SetHint(0,view.First);
            if (HintCount > 1) SetHint(1,view.Second);
            if (HintCount > 2) SetHint(2,view.Third);
            sellHeld = view.SellProgress * sellSeconds;
            PresentPilot(view.Carry,view.Slot,view.Dock,view.Shop);
        }

        void SetHint(int index, BattleHintView hint) =>
            hints[index] = new CommandHint(hint.Key,hint.Label,hint.Cost,hint.Available);

        internal void PresentPilot(bool carry, int slot, bool dock, bool shop)
        {
            if (!replica) return;
            buildingPlacement.PresentReplica(carry,slot,shop);
            if (dock == hidesPilot) return;
            hidesPilot = dock;
            if (dock) HideZeppelinVisuals(); else RestoreZeppelinVisuals();
        }

        internal void PreviewAim(Vector2 aim)
        {
            if (!replica || !hidesPilot || !focus) return;
            if (focus.TryGetComponent<CannonTower>(out var cannon)) cannon.PreviewAim(aim,Time.deltaTime);
            else if (focus.TryGetComponent<ShieldTower>(out var shield)) shield.PreviewAim(aim,Time.deltaTime);
        }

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
        private bool CanOperate() => buildingPlacement != null &&
            BattleSessionBootstrap.CanControl(gameObject.scene,owner);

        private void Update()
        {
            if (replica) return;
            if (!CanOperate())
            {
                ClearFocus();
                if (isDocked) Undock();
                if (buildingPlacement != null && buildingPlacement.ShopOpen) LeaveShip();
                ResetSale();
                focus = null;
                HintCount = 0;
                return;
            }
            if (UsesContext) { UpdateContext(online ? online.Take(owner) : ReadContext(Keyboard.current,StandardKeys)); return; }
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

        // One action per seat: cancel/sell, upgrade, then the context-specific action.
        internal static BattleControls ReadContext(Keyboard keys, bool standard)
        {
            if (keys == null) return default;
            var result = new BattleControls();
            var left = standard ? keys.aKey : keys.leftArrowKey;
            var right = standard ? keys.dKey : keys.rightArrowKey;
            var up = standard ? keys.wKey : keys.upArrowKey;
            var down = standard ? keys.sKey : keys.downArrowKey;
            var cancel = standard ? keys.xKey : keys.backspaceKey;
            result.Aim = new Vector2((right.isPressed ? 1 : 0) - (left.isPressed ? 1 : 0),
                (up.isPressed ? 1 : 0) - (down.isPressed ? 1 : 0));
            result.CancelHeld = cancel.isPressed;
            if (cancel.wasPressedThisFrame) result.Pressed |= BattleButtons.Cancel;
            if ((standard ? keys.leftShiftKey : keys.rightShiftKey).wasPressedThisFrame) result.Pressed |= BattleButtons.Upgrade;
            if ((standard ? keys.spaceKey : keys.enterKey).wasPressedThisFrame) result.Pressed |= BattleButtons.Action;
            if (left.wasPressedThisFrame) result.Pressed |= BattleButtons.Left;
            if (right.wasPressedThisFrame) result.Pressed |= BattleButtons.Right;
            return result;
        }

        private void UpdateContext(BattleControls input)
        {
            string actionKey = StandardKeys ? "SPACE" : "ENTER";
            string cancelKey = StandardKeys ? "X" : "BACKSPACE";
            HintCount = 0;
            if (!input.CancelHeld) { ResetSale(); maySell = true; }

            if (isDocked)
            {
                if (!ValidDock || DockPoint == null || input.Has(BattleButtons.Cancel))
                {
                    Undock();
                    maySell = false;
                    return;
                }
                focus = (dockedTower ? dockedTower.transform : dockedShield.transform);
                Vector2 aim = input.Aim;
                if (dockedTower) dockedTower.AdjustAim(aim, Time.deltaTime);
                else dockedShield.AdjustAim(aim, Time.deltaTime);
                bool canUse = dockedTower ? dockedTower.CanFire : dockedShield.CanFire;
                if (canUse) AddHint(actionKey, dockedTower ? "FIRE" : "USE");
                AddUpgradeHint(focus);
                AddHint(cancelKey, "LEAVE");
                if (input.Has(BattleButtons.Upgrade)) TryUpgradeFocus();
                else if (input.Has(BattleButtons.Action) && (dockedTower ? dockedTower.TryFire(projectilesRoot) : dockedShield.TryFire(projectilesRoot)))
                    Undock();
                return;
            }

            if (buildingPlacement.ShopOpen)
            {
                focus = buildingPlacement.Ship;
                if (input.Has(BattleButtons.Cancel)) { LeaveShip(); maySell = false; return; }
                int step = input.Has(BattleButtons.Right) ? 1 : input.Has(BattleButtons.Left) ? -1 : 0;
                if (step != 0)
                    buildingPlacement.SelectSlot((buildingPlacement.SelectedSlot + step + BattleCards.SlotCount) % BattleCards.SlotCount);
                else if (input.Has(BattleButtons.Action) && buildingPlacement.TryPurchaseBuilding()) LeaveShip();
                return;
            }

            if (buildingPlacement.IsCarrying)
            {
                focus = transform;
                if (buildingPlacement.Captured) AddHint(actionKey, "BUILD");
                AddHint(cancelKey, "CANCEL");
                if (input.Has(BattleButtons.Cancel)) { buildingPlacement.CancelPurchase(); maySell = false; }
                else if (input.Has(BattleButtons.Action)) buildingPlacement.TryPlaceBuilding();
                return;
            }

            FindContextTarget();
            if (!focus) { if (sellTarget) maySell = false; ResetSale(); return; }
            if (focus == buildingPlacement.Ship)
            {
                if (sellTarget) maySell = false;
                ResetSale();
                AddHint(actionKey, "DOCK");
                if (input.Has(BattleButtons.Action)) DockShip();
                return;
            }

            var building = focus.GetComponent<BuildingConstruction>();
            if (!building || !building.Completed)
            {
                if (sellTarget) maySell = false;
                ResetSale();
                return;
            }
            bool dockAvailable = nearbyCannon && nearbyCannon.CooldownRemaining <= 0 ||
                nearbyShield && nearbyShield.CooldownRemaining <= 0;
            if (dockAvailable) AddHint(actionKey, "DOCK");
            AddUpgradeHint(focus);
            AddHint(cancelKey, "HOLD TO SELL");

            if (input.CancelHeld)
            {
                if (!maySell) return;
                if (input.Has(BattleButtons.Cancel)) sellTarget = building;
                if (sellTarget != building) { ResetSale(); maySell = false; return; }
                sellHeld += Time.deltaTime;
                HintCount = 0;
                AddHint(cancelKey, "SELLING");
                if (sellHeld >= sellSeconds)
                {
                    building.TrySell(owner, goldEconomy, rb.position, dockDistance);
                    ResetSale();
                    maySell = false;
                }
                return;
            }

            if (input.Has(BattleButtons.Upgrade)) TryUpgradeFocus();
            else if (input.Has(BattleButtons.Action) && dockAvailable) TryDock();
        }

        private void FindContextTarget()
        {
            nearbyCannon = null;
            nearbyShield = null;
            focus = buildingPlacement.NearShip ? buildingPlacement.Ship : null;
            float best = focus ? Vector2.Distance(rb.position, focus.position) : float.PositiveInfinity;
            foreach (var footprint in BuildingFootprint.ActiveBuildings)
            {
                if (!footprint || footprint.Owner != owner || footprint.gameObject.scene != gameObject.scene ||
                    !footprint.TryGetComponent<BuildingConstruction>(out var building) || !building.CanInteract) continue;
                float distance = Vector2.Distance(rb.position, building.InteractionPoint);
                if (distance > dockDistance || distance >= best) continue;
                focus = footprint.transform;
                best = distance;
            }
            if (!focus || focus == buildingPlacement.Ship) return;
            focus.TryGetComponent(out nearbyCannon);
            focus.TryGetComponent(out nearbyShield);
        }

        private void TryUpgradeFocus()
        {
            if (focus && focus.TryGetComponent<BuildingUpgrade>(out var upgrade))
                upgrade.TryUpgrade(owner, goldEconomy);
        }

        private void AddUpgradeHint(Transform target)
        {
            if (!target.TryGetComponent<BuildingUpgrade>(out var upgrade) || upgrade.IsMaxLevel) return;
            int price = upgrade.NextUpgradeCost;
            string key = StandardKeys ? "LSHIFT" : "RSHIFT";
            AddHint(key, "UPGRADE", price, goldEconomy.CanAfford(owner, price));
        }

        private void DockShip()
        {
            if (localInput) localInput.enabled = false;
            motor.SetMovementEnabled(false);
            rb.linearVelocity = Vector2.zero;
            rb.position = buildingPlacement.Ship.position + Vector3.up * .62f;
            buildingPlacement.SelectSlot(0);
            buildingPlacement.OpenShop(true);
        }

        private void LeaveShip()
        {
            buildingPlacement.OpenShop(false);
            bool resume = CanOperate();
            if (localInput) localInput.enabled = resume;
            motor.SetMovementEnabled(resume);
        }

        private void ResetSale()
        {
            sellTarget = null;
            sellHeld = 0f;
        }

        private GameObject NearbyObject => nearbyCannon != null ? nearbyCannon.gameObject
            : nearbyShield != null ? nearbyShield.gameObject : null;

        private void RefreshNearby()
        {
            nearbyCannon = null; nearbyShield = null;
            if ((!online && (!localInput || !localInput.enabled)) || !buildingPlacement.enabled || buildingPlacement.IsCarrying)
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
            if ((!online && (!localInput || !localInput.enabled)) || !buildingPlacement.enabled || buildingPlacement.IsCarrying) return;
            CannonTower cannon = nearbyCannon;
            ShieldTower shield = nearbyShield;
            if (cannon != null) { if (cannon.CooldownRemaining > 0f || !cannon.TryOccupy(owner)) return; }
            else if (shield != null) { if (shield.CooldownRemaining > 0f || !shield.TryOccupy(owner)) return; }
            else return;
            buildingPlacement.SuppressActionThisFrame();
            buildingPlacement.enabled = false;
            if (localInput) localInput.enabled = false;
            motor.SetMovementEnabled(false);
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            dockedTower = cannon; dockedShield = shield; isDocked = true;
            rb.position = DockPoint.position;
            HideZeppelinVisuals();
            if (!UsesContext) ShowFocus(cannon != null ? cannon.gameObject : shield.gameObject, true);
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
            bool canResume = CanOperate();
            if (motor != null) { motor.SetMoveInput(Vector2.zero); motor.SetMovementEnabled(canResume); }
            if (localInput != null) localInput.enabled = canResume;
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
        private void OnDisable()
        {
            if (!replica && buildingPlacement && buildingPlacement.ShopOpen) LeaveShip();
            Undock();
            ClearFocus();
            RestoreZeppelinVisuals();
            ResetSale();
            focus = null;
            HintCount = 0;
        }
    }
}
