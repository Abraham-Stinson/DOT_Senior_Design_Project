using System.Collections.Generic;
using UnityEngine;
using PirateGame.Gameplay.AI;
using PirateGame.Gameplay.Territory;
using PirateGame.Gameplay.Economy;
using PirateGame.Gameplay.Combat;
using Direction = ZeppelinLocalInput.Direction;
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
        private AiPilotDriver enemyPilot;
        internal void BindAi(AiPilotDriver pilot) => enemyPilot = pilot;
        [SerializeField] private GoldEconomy goldEconomy;
        [SerializeField] private Transform projectilesRoot;
        [Header("Docking")]
        [SerializeField, Min(.1f)] private float dockDistance = 1.2f;
        [Header("Ship Dock Motion")]
        [SerializeField, Min(.02f)] private float shipDockSeconds = .40f;
        [SerializeField, Min(.02f)] private float shipDepartureSeconds = .30f;
        [SerializeField, Min(0f)] private float shipDepartureDistance = .55f;
        [SerializeField] private AnimationCurve shipDockCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [SerializeField] private AnimationCurve shipDepartureCurve =
            new(new Keyframe(0f, 0f, 2f, 2f), new Keyframe(1f, 1f, 0f, 0f));

        [Header("Runtime State")]
        [SerializeField] private bool isDocked;
        [SerializeField] private CannonTower dockedTower;
        [SerializeField] private ShieldTower dockedShield;
        private ZeppelinMotor motor;
        private ZeppelinLocalInput localInput;
        private Rigidbody2D rb;
        private ClassicPirateArt tenderArt, shipArt;
        private enum ShipTransit { None, Docking, Departing }
        private ShipTransit shipTransit;
        private Vector2 transitStart, departureTarget;
        private float transitElapsed;
        private int transitCompletedFrame = -1;
        private bool shipDocked;
        private Direction carriedWasd, carriedArrows, previousDirections;
        private bool pendingReplicaCargo;
        private int pendingReplicaSlot;
        public bool IsShipDocked => shipDocked;
        internal event System.Action<CannonTower, float, float> CannonAngleChanged;
        internal event System.Action<CannonTower> CannonShot;
        public bool IsShipTransitioning => shipTransit != ShipTransit.None;
        internal bool FacingRight => tenderArt && tenderArt.FacingRight;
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
        internal string ActionKeyLabel => localInput && localInput.AssignedGamepad ? "A" : StandardKeys ? "SPACE" : "ENTER";
        internal string CancelKeyLabel => localInput && localInput.AssignedGamepad ? "B" : StandardKeys ? "X" : "BACKSPACE";
        bool UsesContext => online || BattleSessionBootstrap.IsOfflineMatch(gameObject.scene);
        bool CampaignDirections => localInput && localInput.CampaignDirectionalInput;
        internal bool PilotHidden => isDocked || hidesPilot;
        internal bool FlightPresentationDocked => shipDocked || PilotHidden || shipTransit == ShipTransit.Docking;
        internal bool HasCargoPrompt => focus == transform;
        internal bool HasBuildPrompt => HasCargoPrompt && HintCount > 0 && hints[0].Action == "BUILD";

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
            shipDockSeconds = authored.shipDockSeconds;
            shipDepartureSeconds = authored.shipDepartureSeconds;
            shipDepartureDistance = authored.shipDepartureDistance;
            shipDockCurve = authored.shipDockCurve;
            shipDepartureCurve = authored.shipDepartureCurve;
            BindShipArt();
            if (battle.Host) StartShipDock();
            if (localInput) localInput.enabled = false;
        }

        internal void PresentReplica(Transform target, BattleSeatView view)
        {
            if (!replica) return;
            focus = target == transform && !view.Carry ? null : target;
            HintCount = Mathf.Min(view.HintCount,hints.Length);
            if (HintCount > 0) SetHint(0,view.First);
            if (HintCount > 1) SetHint(1,view.Second);
            if (HintCount > 2) SetHint(2,view.Third);
            sellHeld = view.SellProgress * sellSeconds;

        }

        void SetHint(int index, BattleHintView hint) =>
            hints[index] = new CommandHint(hint.Key,hint.Label,hint.Cost,hint.Available);

        internal void PresentPilot(BattlePilotView view, bool local)
        {
            if (!replica) return;
            if (view.Dock != hidesPilot)
            {
                hidesPilot = view.Dock;
                if (hidesPilot) HideZeppelinVisuals(); else RestoreZeppelinVisuals();
            }
            if (tenderArt) tenderArt.Face(view.FacingRight);
            SetShipDockPose(view.ShipDock);
            // The reliable pilot snapshot can arrive ahead of the interpolated NetworkTransform.
            pendingReplicaCargo = view.Carry && !buildingPlacement.IsCarrying && NearShipBerth();
            pendingReplicaSlot = view.Slot;
            buildingPlacement.PresentReplica(view.Carry && !pendingReplicaCargo,view.Slot,local && view.Shop);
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
            tenderArt = GetComponent<ClassicPirateArt>();
        }

        private void Start()
        {
            if (online || !buildingPlacement) return;
            BindShipArt();
            if (BattleSessionBootstrap.IsOfflineMatch(gameObject.scene)) StartShipDock();
        }

        private void BindShipArt()
        {
            shipArt = buildingPlacement.Ship.GetComponent<ClassicPirateArt>();
            if (tenderArt) tenderArt.SetTeam(owner);
            if (shipArt) shipArt.SetTeam(owner);
        }

        private bool CanOperate() => buildingPlacement != null &&
            BattleSessionBootstrap.CanControl(gameObject.scene,owner);

        private void Update()
        {
            if (enemyPilot)
            {
                enemyPilot.TickPilot();
                return;
            }
            if (replica)
            {
                if (pendingReplicaCargo && !NearShipBerth())
                {
                    pendingReplicaCargo = false;
                    buildingPlacement.PresentReplica(true,pendingReplicaSlot,false);
                }
                return;
            }
            if (BattleSessionBootstrap.OfflineControlsSuspended(gameObject.scene))
            {
                if (CampaignDirections) SuppressHeldDirections();
                ResetSale();
                maySell = false;
                return;
            }
            if (!CanOperate())
            {
                if (CampaignDirections) SuppressHeldDirections();
                ClearFocus();
                if (isDocked) Undock();
                if (buildingPlacement && (shipDocked || IsShipTransitioning) &&
                    BattleMatch.IsStopped(gameObject.scene)) AbortShipTransit();
                else if (shipDocked && buildingPlacement.ShopOpen) AbortShipTransit();
                ResetSale();
                focus = null;
                HintCount = 0;
                return;
            }
            if (UsesContext)
            {
                UpdateContext(online ? online.Take(owner) : CampaignDirections
                    ? ReadCampaignContext(Keyboard.current) : localInput && localInput.UsesLocalDevice
                    ? ReadAssignedContext() : ReadContext(Keyboard.current, StandardKeys));
                return;
            }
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
            return ReadContext(keys, standard,
                ZeppelinLocalInput.ToVector(ZeppelinLocalInput.ReadDirections(keys, !standard)),
                ZeppelinLocalInput.ReadDirections(keys, !standard, pressedThisFrame: true));
        }

        private BattleControls ReadAssignedContext()
        {
            if (localInput.AssignedDevice is Keyboard keys)
                return ReadContext(keys, !localInput.AssignedArrows);
            if (localInput.AssignedDevice is not Gamepad pad) return default;
            var result = new BattleControls { Aim = LocalPvpDevices.Movement(pad), CancelHeld = pad.buttonEast.isPressed };
            if (pad.buttonEast.wasPressedThisFrame) result.Pressed |= BattleButtons.Cancel;
            if (pad.buttonNorth.wasPressedThisFrame) result.Pressed |= BattleButtons.Upgrade;
            if (pad.buttonSouth.wasPressedThisFrame) result.Pressed |= BattleButtons.Action;
            if (LocalPvpDevices.Left(pad)) result.Pressed |= BattleButtons.Left;
            if (LocalPvpDevices.Right(pad)) result.Pressed |= BattleButtons.Right;
            return result;
        }

        private BattleControls ReadCampaignContext(Keyboard keys)
        {
            if (keys == null) return default;
            var wasd = ZeppelinLocalInput.ReadDirections(keys, false);
            var arrows = ZeppelinLocalInput.ReadDirections(keys, true);
            var pressed = (ZeppelinLocalInput.ReadDirections(keys, false, pressedThisFrame: true) |
                ZeppelinLocalInput.ReadDirections(keys, true, pressedThisFrame: true)) & ~previousDirections;
            previousDirections = wasd | arrows;
            return ReadContext(keys, StandardKeys, CampaignAim(wasd, arrows), pressed);
        }

        private static BattleControls ReadContext(Keyboard keys, bool standard, Vector2 aim, Direction pressed)
        {
            var result = new BattleControls();
            var cancel = standard ? keys.xKey : keys.backspaceKey;
            result.Aim = aim;
            result.CancelHeld = cancel.isPressed;
            if (cancel.wasPressedThisFrame) result.Pressed |= BattleButtons.Cancel;
            if ((standard ? keys.leftShiftKey : keys.rightShiftKey).wasPressedThisFrame) result.Pressed |= BattleButtons.Upgrade;
            if ((standard ? keys.spaceKey : keys.enterKey).wasPressedThisFrame) result.Pressed |= BattleButtons.Action;
            if ((pressed & Direction.Left) != 0) result.Pressed |= BattleButtons.Left;
            if ((pressed & Direction.Right) != 0) result.Pressed |= BattleButtons.Right;
            return result;
        }

        private void SuppressHeldDirections()
        {
            carriedWasd = ZeppelinLocalInput.ReadDirections(false);
            carriedArrows = ZeppelinLocalInput.ReadDirections(true);
            previousDirections = carriedWasd | carriedArrows;
        }

        private Vector2 CampaignAim(Direction wasd, Direction arrows)
        {
            carriedWasd &= wasd;
            carriedArrows &= arrows;
            return ZeppelinLocalInput.ToVector((wasd & ~carriedWasd) | (arrows & ~carriedArrows));
        }

        internal bool ApplyAiCommand(AiPilotAction action,Transform target,int slot)
        {
            if (!enemyPilot || !CanOperate() || IsShipTransitioning || transitCompletedFrame == Time.frameCount) return false;
            var input = new BattleControls { Pressed = BattleButtons.Action };
            switch (action)
            {
                case AiPilotAction.Dock:
                    if (isDocked || buildingPlacement.IsCarrying) return false;
                    if (shipDocked)
                    {
                        if (!buildingPlacement.ShopOpen) UpdateContext(input);
                        return buildingPlacement.ShopOpen;
                    }
                    FindContextTarget();
                    if (focus != buildingPlacement.Ship) return false;
                    UpdateContext(input);
                    return IsShipTransitioning;
                case AiPilotAction.Undock:
                    if (!shipDocked && !isDocked) return false;
                    input.Pressed = BattleButtons.Cancel;
                    UpdateContext(input);
                    return IsShipTransitioning || !isDocked;
                case AiPilotAction.SelectCard:
                    if (!shipDocked || !buildingPlacement.ShopOpen || slot < 0 || slot >= BattleCards.SlotCount ||
                        buildingPlacement.GetSlot(slot)?.prefab == null) return false;
                    buildingPlacement.SelectSlot(slot);
                    return buildingPlacement.SelectedSlot == slot;
                case AiPilotAction.Purchase:
                    if (!shipDocked || !buildingPlacement.ShopOpen || buildingPlacement.IsCarrying) return false;
                    UpdateContext(input);
                    return buildingPlacement.IsCarrying;
                case AiPilotAction.CancelCarry:
                    if (!buildingPlacement.IsCarrying) return false;
                    input.Pressed = BattleButtons.Cancel;
                    UpdateContext(input);
                    return !buildingPlacement.IsCarrying;
                case AiPilotAction.BuildingInteraction:
                    if (isDocked || shipDocked || buildingPlacement.IsCarrying || !target || target == buildingPlacement.Ship) return false;
                    FindContextTarget();
                    if (focus != target) return false;
                    UpdateContext(input);
                    return isDocked;
                default: return false;
            }
        }

        internal bool AiDockInvalid => isDocked && (!ValidDock || DockPoint == null);
        internal bool AiTransitionBusy => IsShipTransitioning || transitCompletedFrame == Time.frameCount;

        internal bool ApplyAiTowerCommand(Transform target, Vector2 aim, bool fire, bool upgrade)
        {
            if (!enemyPilot || !CanOperate() || !isDocked || !ValidDock || !target ||
                target != (dockedTower ? dockedTower.transform : dockedShield.transform)) return false;
            var level = target.GetComponent<BuildingUpgrade>();
            int previousLevel = level ? level.CurrentLevel : 0;
            var input = new BattleControls { Aim = Vector2.ClampMagnitude(aim, 1f) };
            if (upgrade) input.Pressed = BattleButtons.Upgrade;
            else if (fire) input.Pressed = BattleButtons.Action;
            UpdateContext(input);
            return upgrade ? level && level.CurrentLevel > previousLevel : !fire || !isDocked;
        }

        private void UpdateContext(BattleControls input)
        {
            string actionKey = ActionKeyLabel;
            string cancelKey = CancelKeyLabel;
            HintCount = 0;
            if (!input.CancelHeld) { ResetSale(); maySell = true; }
            if (IsShipTransitioning || transitCompletedFrame == Time.frameCount) return;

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
                if (dockedTower)
                {
                    float previous = dockedTower.AimAngle;
                    dockedTower.AdjustAim(aim, Time.deltaTime);
                    if (aim.sqrMagnitude > 0f && previous != dockedTower.AimAngle)
                        CannonAngleChanged?.Invoke(dockedTower, previous, dockedTower.AimAngle);
                }
                else dockedShield.AdjustAim(aim, Time.deltaTime);
                bool canUse = dockedTower ? dockedTower.CanFire : dockedShield.CanFire;
                if (canUse) AddHint(actionKey, dockedTower ? "FIRE" : "USE");
                AddUpgradeHint(focus);
                AddHint(cancelKey, "LEAVE");
                if (input.Has(BattleButtons.Upgrade)) TryUpgradeFocus();
                else if (input.Has(BattleButtons.Action) && (dockedTower ? dockedTower.TryFire(projectilesRoot) : dockedShield.TryFire(projectilesRoot)))
                {
                    if (dockedTower) CannonShot?.Invoke(dockedTower);
                    Undock();
                }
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

            if (shipDocked)
            {
                focus = buildingPlacement.Ship;
                AddHint(actionKey, "OPEN SHOP");
                AddHint(cancelKey, "LEAVE");
                if (input.Has(BattleButtons.Action)) OpenShipShop();
                else if (input.Has(BattleButtons.Cancel) || input.Aim.sqrMagnitude > 0f) LeaveShip();
                return;
            }

            if (buildingPlacement.IsCarrying)
            {
                focus = transform;
                if (buildingPlacement.Captured) AddHint(actionKey, "BUILD");
                AddHint(cancelKey, "CANCEL");
                if (input.Has(BattleButtons.Cancel)) { buildingPlacement.CancelPurchase(); maySell = false; }
                else if (input.Has(BattleButtons.Action)) buildingPlacement.TryPlaceBuilding();
                if (!buildingPlacement.IsCarrying) ClearPrompt();
                return;
            }

            FindContextTarget();
            if (!focus) { if (sellTarget) maySell = false; ResetSale(); return; }
            if (focus == buildingPlacement.Ship)
            {
                if (sellTarget) maySell = false;
                ResetSale();
                AddHint(actionKey, "DOCK");
                if (input.Has(BattleButtons.Action)) BeginShipDock();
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
            string key = localInput && localInput.AssignedGamepad ? "Y" : StandardKeys ? "LSHIFT" : "RSHIFT";
            AddHint(key, "UPGRADE", price, goldEconomy.CanAfford(owner, price));
        }

        private void SetShipDockPose(bool docked)
        {
            shipDocked = docked;
            if (tenderArt) tenderArt.SetDockPose(docked);
            if (shipArt) shipArt.SetDockPose(docked);
        }

        private void LockFlight()
        {
            if (localInput) localInput.enabled = false;
            motor.SetMovementEnabled(false);
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        private void StartShipDock()
        {
            LockFlight();
            if (tenderArt) tenderArt.Face(owner == TerritoryOwner.Blue);
            SetShipPosition(ShipDockPosition());
            SetShipDockPose(true);
        }

        private void BeginShipDock()
        {
            LockFlight();
            if (tenderArt) tenderArt.Face(owner == TerritoryOwner.Blue);
            BeginShipTransit(ShipTransit.Docking);
        }

        private Vector3 ShipDockPosition() => shipArt && tenderArt
            ? shipArt.DockPoint - (tenderArt.DockPoint - transform.position)
            : buildingPlacement.Ship.position + Vector3.up * .62f;

        private bool NearShipBerth()
        {
            float clearance = Mathf.Min(.35f, shipDepartureDistance * .75f);
            return ((Vector2)(transform.position - ShipDockPosition())).sqrMagnitude < clearance * clearance;
        }

        private void OpenShipShop()
        {
            focus = buildingPlacement.Ship;
            buildingPlacement.SelectSlot(0);
            buildingPlacement.OpenShop(true);
        }

        private void LeaveShip()
        {
            LockFlight();
            departureTarget = rb.position + Vector2.up * shipDepartureDistance;
            BeginShipTransit(ShipTransit.Departing);
            SetShipDockPose(false);
            buildingPlacement.OpenShop(false);
        }

        private void BeginShipTransit(ShipTransit transit)
        {
            shipTransit = transit;
            transitStart = rb.position;
            transitElapsed = 0f;
            ClearPrompt();
            buildingPlacement.SetShipTransit(true);
        }

        private void ClearPrompt()
        {
            focus = null;
            HintCount = 0;
        }

        private void AdvanceShipTransit()
        {
            bool docking = shipTransit == ShipTransit.Docking;
            Vector2 destination = docking ? (Vector2)ShipDockPosition() : departureTarget;
            float duration = docking ? shipDockSeconds : shipDepartureSeconds;
            AnimationCurve curve = docking ? shipDockCurve : shipDepartureCurve;
            transitElapsed += Time.fixedDeltaTime;
            float progress = transitElapsed / Mathf.Max(Time.fixedDeltaTime, duration);
            if (progress < 1f - .0001f)
            {
                rb.MovePosition(Vector2.Lerp(transitStart, destination, curve == null ? progress : curve.Evaluate(progress)));
                return;
            }

            SetShipPosition(destination);
            shipTransit = ShipTransit.None;
            transitCompletedFrame = Time.frameCount;
            buildingPlacement.SetShipTransit(false);
            if (docking)
            {
                SetShipDockPose(true);
                OpenShipShop();
                return;
            }

            motor.SetMoveInput(Vector2.zero);
            motor.SetMovementEnabled(true);
            if (localInput && !online && !enemyPilot) localInput.enabled = true;
        }

        private void SetShipPosition(Vector3 position)
        {
            rb.position = position;
            transform.position = new Vector3(position.x,position.y,transform.position.z);
        }

        private void AbortShipTransit()
        {
            shipTransit = ShipTransit.None;
            transitElapsed = 0f;
            SetShipDockPose(false);
            if (buildingPlacement.ShopOpen) buildingPlacement.OpenShop(false);
            buildingPlacement.SetShipTransit(false);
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
            if (enemyPilot ? !enemyPilot.CanAct : !CanOperate()) return;
            if (IsShipTransitioning) AdvanceShipTransit();
            else if (shipDocked)
            {
                Vector2 position = ShipDockPosition();
                if ((position - rb.position).sqrMagnitude > .000001f) rb.MovePosition(position);
            }
            else if (isDocked && ValidDock && DockPoint != null)
                rb.MovePosition((Vector2)DockPoint.position);
        }

        private void TryDock()
        {
            if ((!online && !enemyPilot && (!localInput || !localInput.enabled)) || !buildingPlacement.enabled || buildingPlacement.IsCarrying) return;
            CannonTower cannon = nearbyCannon;
            ShieldTower shield = nearbyShield;
            if (cannon != null) { if (cannon.CooldownRemaining > 0f || !cannon.TryOccupy(owner)) return; }
            else if (shield != null) { if (shield.CooldownRemaining > 0f || !shield.TryOccupy(owner)) return; }
            else return;
            if (CampaignDirections) SuppressHeldDirections();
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
            ClearPrompt();
            bool canResume = CanOperate();
            if (motor != null) { motor.SetMoveInput(Vector2.zero); motor.SetMovementEnabled(canResume); }
            if (localInput != null) localInput.enabled = canResume && !enemyPilot;
            if (buildingPlacement != null) { buildingPlacement.SuppressActionThisFrame(); buildingPlacement.enabled = true; }
            Debug.Log($"[Tower] {owner} undocked.");
        }
        private Vector2 ReadAimInput()
        {
            return CampaignDirections
                ? CampaignAim(ZeppelinLocalInput.ReadDirections(false), ZeppelinLocalInput.ReadDirections(true))
                : ZeppelinLocalInput.ToVector(ZeppelinLocalInput.ReadDirections(owner != TerritoryOwner.Blue));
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
            if (enemyPilot) enemyPilot.Cancel();
            pendingReplicaCargo = false;
            if (buildingPlacement && (shipDocked || IsShipTransitioning)) AbortShipTransit();
            Undock();
            ClearFocus();
            RestoreZeppelinVisuals();
            ResetSale();
            focus = null;
            HintCount = 0;
        }
    }
}
