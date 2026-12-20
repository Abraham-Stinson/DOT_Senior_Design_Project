using System.Collections.Generic;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Terrain;
using PirateGame.Gameplay.Territory;
using UnityEngine;

namespace PirateGame.Gameplay.AI
{
    public enum AiPilotAction { Move, Dock, Undock, SelectCard, Purchase, CancelCarry, PlacementRequest, BuildingInteraction }
    public enum AiPilotState { Idle, Running, Succeeded, Failed, Cancelled, TimedOut }

    public readonly struct AiPlacementRequest
    {
        internal readonly AiPilotDriver Pilot;
        internal readonly uint TerrainRevision, Cargo;
        internal readonly BuildingPlacementController.AiCapture Capture;
        public Vector2 Position => Capture.Position;
        internal AiPlacementRequest(AiPilotDriver pilot,uint terrainRevision,uint cargo,
            BuildingPlacementController.AiCapture capture) =>
            (Pilot,TerrainRevision,Cargo,Capture) = (pilot,terrainRevision,cargo,capture);
    }

    public sealed class AiPilotDriver : MonoBehaviour
    {
        private const float Arrival = .12f;
        private BattleSessionBootstrap field;
        private ZeppelinMotor motor;
        private ZeppelinTowerController controller;
        private AiPilotNavigation navigation;
        private SeaLevel sea;
        private readonly List<DestructibleTerrain> terrains = new();
        private readonly List<Vector2> path = new();
        private Transform interactionTarget;
        private AiPlacementRequest placementRequest;
        private int slot, waypoint;
        private uint worldRevision;
        private float deadline, lastProgress;
        private bool issued, needsPlan;
        private Vector2 lastPosition;
        internal BuildingPlacementController Placement => controller.Placement;
        internal bool BuildingDocked => controller.IsDocked;
        internal uint TerrainRevision => worldRevision;
        internal Rect FlightBounds => motor.MovementBounds;
        public TerritoryOwner Team { get; private set; }
        public AiPilotState State { get; private set; }
        public AiPilotAction Action { get; private set; }
        public Vector2 Target { get; private set; }
        public float Distance => Vector2.Distance(transform.position,Target);
        public float Elapsed { get; private set; }
        public int Retries { get; private set; }
        public int PlanCount { get; private set; }
        public string FailureReason { get; private set; }
        public IReadOnlyList<Vector2> Path => path;
        public bool CanAct => field && isActiveAndEnabled && field.CanDrive(this);
        public bool ShipDocked => controller && controller.IsShipDocked && !controller.IsShipTransitioning;
        public bool InTransit => controller && controller.IsShipTransitioning;
        public bool Carrying => controller && Placement.IsCarrying;
        public Vector2 ShipApproach => (Vector2)Placement.Ship.position + Vector2.up * Mathf.Min(1.55f,Placement.PurchaseDistance * .75f);

        internal void Bind(BattleSessionBootstrap field,ZeppelinMotor motor,ZeppelinTowerController controller,TerritoryOwner team)
        {
            (this.field,this.motor,this.controller,Team) = (field,motor,controller,team);
            controller.BindAi(this);
            navigation = new AiPilotNavigation(gameObject.scene);
            sea = SeaLevel.FindIn(gameObject.scene);
            foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var terrain in root.GetComponentsInChildren<DestructibleTerrain>())
            {
                terrains.Add(terrain);
                terrain.TerrainChanged += TerrainChanged;
            }
        }

        public bool TryCapturePlacement(out AiPlacementRequest request)
        {
            request = default;
            BuildingPlacementController.AiCapture capture = default;
            if (!CanAct || State == AiPilotState.Running ||
                !field.Dispatch(this,() => Placement.TryReadAiCapture(out capture))) return false;
            request = new AiPlacementRequest(this,worldRevision,Placement.CarryGeneration,capture);
            return true;
        }

        public bool TryPlace(AiPlacementRequest request)
        {
            if (request.Pilot != this || !Begin(AiPilotAction.PlacementRequest,request.Position,3)) return false;
            placementRequest = request;
            return true;
        }

        public bool TryRun(AiPilotAction action,Vector2 target = default,Transform building = null,
            int cardSlot = 0,float timeout = 12)
        {
            if (action == AiPilotAction.PlacementRequest || !System.Enum.IsDefined(typeof(AiPilotAction),action) ||
                !Begin(action,target,timeout)) return false;
            interactionTarget = building;
            slot = cardSlot;
            return true;
        }

        private bool Begin(AiPilotAction action,Vector2 target,float timeout)
        {
            if (!CanAct || State == AiPilotState.Running || !float.IsFinite(timeout) || timeout <= 0) return false;
            Action = action;
            Target = target;
            deadline = Mathf.Min(timeout,30);
            Elapsed = lastProgress = 0;
            Retries = PlanCount = waypoint = 0;
            issued = false;
            needsPlan = true;
            lastPosition = transform.position;
            State = AiPilotState.Running;
            FailureReason = null;
            path.Clear();
            return true;
        }

        public void Cancel()
        {
            if (State == AiPilotState.Running) Finish(AiPilotState.Cancelled,"Cancelled by caller");
        }

        internal bool OperateTower(Transform tower, Vector2 aim, bool fire = false, bool upgrade = false) =>
            State != AiPilotState.Running && field.Dispatch(this,
                () => controller.ApplyAiTowerCommand(tower, aim, fire, upgrade));

        internal bool CanApproachSite(BuildingPlacementController.PilotSite site,
            BuildingPlacementController.BuildingSlot card)
        {
            Vector2 size = new(Mathf.Max(1.15f, card.halfSize.x * 2), .78f + card.halfSize.y * 2);
            Vector2 offset = Vector2.down * card.halfSize.y;
            return AiPilotNavigation.IsReachablePoint(FlightBounds, site.Approach) &&
                (!sea || site.Approach.y + offset.y - size.y * .5f > sea.Height) &&
                navigation.SegmentClear(site.Approach, site.Approach + Vector2.up * .01f, size, offset);
        }

        internal void TickPilot()
        {
            if (!CanAct)
            {
                motor.SetMoveInput(Vector2.zero);
                if (!field || !field.EnemySeatCurrent) Cancel();
                needsPlan = true;
                return;
            }
            if (controller.AiDockInvalid) field.Dispatch(this,() => controller.ApplyAiCommand(AiPilotAction.Undock,null,0));
            if (Carrying && !InTransit) field.Dispatch(this,() => { Placement.UpdateAiCarry(); return true; });
            if (State != AiPilotState.Running) return;

            Elapsed += Time.deltaTime;
            if (Elapsed >= deadline) { Finish(AiPilotState.TimedOut,"Active-time deadline"); return; }
            if (controller.AiTransitionBusy) return;
            switch (Action)
            {
                case AiPilotAction.Move:
                    if (ShipDocked || controller.IsDocked) Finish(AiPilotState.Failed,"Pilot is docked");
                    else if (Navigate(Target)) Finish(AiPilotState.Succeeded);
                    break;
                case AiPilotAction.Dock:
                    if (ShipDocked)
                    {
                        if (Placement.ShopOpen || Send()) Finish(AiPilotState.Succeeded);
                        else Retry("HQ shop could not open");
                    }
                    else if (controller.IsDocked || Carrying || !Placement.Ship)
                        Finish(AiPilotState.Failed,"HQ docking unavailable");
                    else if (!issued && Navigate(ShipApproach))
                    {
                        issued = Send();
                        if (!issued) Retry("HQ interaction rejected");
                    }
                    else if (issued) Finish(AiPilotState.Failed,"HQ docking interrupted");
                    break;
                case AiPilotAction.Undock:
                    if (issued || !ShipDocked && !controller.IsDocked) Finish(AiPilotState.Succeeded);
                    else
                    {
                        issued = Send();
                        if (!issued) Retry("Undock rejected");
                    }
                    break;
                case AiPilotAction.BuildingInteraction:
                    if (!interactionTarget || interactionTarget.gameObject.scene != gameObject.scene ||
                        !interactionTarget.TryGetComponent<BuildingFootprint>(out var footprint) || footprint.Owner != Team ||
                        !interactionTarget.TryGetComponent<BuildingConstruction>(out var building) || !building.CanInteract)
                        Finish(AiPilotState.Failed,"Building is stale, inactive or belongs to another team");
                    else if (ShipDocked || controller.IsDocked || Carrying)
                        Finish(AiPilotState.Failed,"Pilot cannot approach the building");
                    else if (Navigate(building.InteractionPoint + Vector2.up * (Retries == 0 ? .55f : .2f)))
                    {
                        if (Send()) Finish(AiPilotState.Succeeded);
                        else Retry("Building interaction rejected");
                    }
                    break;
                case AiPilotAction.PlacementRequest:
                    bool placed = placementRequest.Pilot == this && placementRequest.TerrainRevision == worldRevision &&
                        Carrying && placementRequest.Cargo == Placement.CarryGeneration &&
                        field.Dispatch(this,() => Placement.TryPlaceBuilding(placementRequest.Capture));
                    Finish(placed ? AiPilotState.Succeeded : AiPilotState.Failed,"Stale or invalid placement request");
                    break;
                default:
                    Finish(Send() ? AiPilotState.Succeeded : AiPilotState.Failed,"Current gameplay context rejected the action");
                    break;
            }
        }

        private bool Send() => field.Dispatch(this,() => controller.ApplyAiCommand(Action,interactionTarget,slot));

        private bool Navigate(Vector2 destination)
        {
            Vector2 current = transform.position;
            if ((Target - destination).sqrMagnitude > .04f) needsPlan = true;
            Target = destination;
            bool arrived = (current - Target).sqrMagnitude <= Arrival * Arrival;
            if (needsPlan)
            {
                // Pilot bounds are conservative planning clearance; the motor remains the movement authority.
                var bounds = Placement.PilotBounds();
                if (Carrying) bounds.Encapsulate(Placement.CargoBounds());
                Vector2 clearance = bounds.size;
                Vector2 offset = (Vector2)bounds.center - current;
                Rect legal = motor.MovementBounds;
                if (sea) legal.yMin = Mathf.Max(legal.yMin,sea.Height + clearance.y / 2 - offset.y);
                // A newly purchased cargo may hang low at departure. Allow climbing out, without planning a lower goal.
                if (!AiPilotNavigation.IsReachablePoint(legal,Target))
                {
                    Finish(AiPilotState.Failed,"Target outside legal flight or sea bounds");
                    return false;
                }
                if (arrived)
                {
                    motor.SetMoveInput(Vector2.zero);
                    return true;
                }
                legal.yMin = Mathf.Min(legal.yMin,current.y);
                legal.yMin = Mathf.Max(legal.yMin,motor.MovementBounds.yMin);
                PlanCount++;
                if (!navigation.Plan(legal,current,Target,clearance,offset,path))
                {
                    Retry("No route around terrain");
                    return false;
                }
                waypoint = 0;
                needsPlan = false;
                lastPosition = current;
                lastProgress = Elapsed;
            }
            if (arrived)
            {
                motor.SetMoveInput(Vector2.zero);
                return true;
            }
            if ((current - lastPosition).sqrMagnitude >= .035f * .035f)
            {
                lastPosition = current;
                lastProgress = Elapsed;
            }
            else if (Elapsed - lastProgress > .6f)
            {
                Retry("Pilot stopped making progress");
                return false;
            }
            while (waypoint < path.Count - 1 && (current - path[waypoint]).sqrMagnitude < Arrival * Arrival) waypoint++;
            Vector2 remaining = path[waypoint] - current;
            motor.SetMoveInput(Vector2.ClampMagnitude(remaining / Mathf.Max(.01f,motor.MoveSpeed * Time.fixedDeltaTime),1));
            return false;
        }

        private void Retry(string reason)
        {
            motor.SetMoveInput(Vector2.zero);
            if (Retries >= 1) Finish(AiPilotState.Failed,reason);
            else { Retries++; needsPlan = true; }
        }

        private void Finish(AiPilotState state,string reason = null)
        {
            State = state;
            FailureReason = state == AiPilotState.Succeeded ? null : reason;
            if (motor) motor.SetMoveInput(Vector2.zero);
        }

        private void TerrainChanged()
        {
            worldRevision++;
            needsPlan = true;
        }

        private void OnDisable() => Cancel();
        private void OnDestroy()
        {
            foreach (var terrain in terrains)
                if (terrain) terrain.TerrainChanged -= TerrainChanged;
        }
    }
}
