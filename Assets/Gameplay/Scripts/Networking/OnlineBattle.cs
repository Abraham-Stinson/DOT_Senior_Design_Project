using System.Collections.Generic;
using FishNet.Broadcast;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Combat;
using PirateGame.Gameplay.Economy;
using PirateGame.Gameplay.Terrain;
using PirateGame.Gameplay.Territory;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PirateGame.Gameplay
{
    // Match-local adapter. Domain checks and mutation remain in the same controllers used offline.
    [DefaultExecutionOrder(-80)]
    public sealed class OnlineBattle : MonoBehaviour
    {
        sealed class Seat
        {
            public TerritoryOwner Team;
            public int Connection;
            public BuildingPlacementController Placement;
            public ZeppelinTowerController Template, Controller;
            public ZeppelinNetworkInput Pilot;
            public readonly BattleInputBuffer Input = new();
            public BattlePilotView LastPilot;
            public bool SentPilot;
        }

        sealed class Building
        {
            public BuildingActor Actor;
            public CombatHealth Health;
            public BuildingConstruction Construction;
            public TerritorySource Territory;
            public BuildingUpgrade Upgrade;
            public CannonTower Cannon;
            public ShieldTower Shield;
            public BattleBuildingVisual Pending;
            public uint Applied, Revision;
            public int LastLevel, LastHealth;
        }

        sealed class PendingBuilding
        {
            public BattleBuildingCreated Creation;
            public BuildingSnapshot Pose;
            public BattleBuildingVisual Visual;
        }

        public BattleLaunchService Launch { get; private set; }
        internal TerrainSync Journal { get; private set; }
        internal bool Host => manager && manager.IsServerStarted;
        internal bool PilotsReady => Launch && Launch.IsActive && Journal && Journal.Verified &&
            seats[0].Pilot && seats[1].Pilot && !BattleMatch.IsStopped(gameObject.scene) && !Launch.Result.HasValue;
        internal bool Simulating => Host && PilotsReady && Member(seats[0]) && Member(seats[1]);
        bool Member(Seat seat) => manager.ServerManager.Clients.TryGetValue(seat.Connection,out var peer) &&
            Journal.Member(peer,seat.Connection);
        internal bool HasSeat(TerritoryOwner owner) => Find(owner)?.Pilot != null;
        internal bool IsLocal(TerritoryOwner owner) => owner == context.LocalTeam;
        internal bool HasLocalPilot => Find(context.LocalTeam)?.Pilot != null;
        internal bool HasPresentation { get; private set; }
        internal bool LocalMenuOpen { get; set; }

        readonly Seat[] seats = {new Seat { Team = TerritoryOwner.Blue }, new Seat { Team = TerritoryOwner.Red }};
        readonly Dictionary<int,Building> buildings = new();
        readonly Dictionary<int,GoldDeposit> deposits = new();
        readonly Dictionary<int, PendingBuilding> pendingBuildings = new();
        readonly List<int> readyBuildings = new();
        readonly Dictionary<int,CannonProjectile> projectiles = new();
        readonly Dictionary<int,(uint sequence,uint revision)> projectileSequences = new();
        NetworkManager manager;
        BattleLaunchContext context;
        GoldEconomy economy;
        CombatHealth blueShip, redShip;
        uint localAction, localHeld, sampleSequence, receivedSeat;
        int buildingId = 10000, shotId;
        float nextHeld, nextSnapshot;
        bool closing, initialized;
        float initializationDeadline;

        internal void Bind(BattleLaunchService launch, TerrainSync journal)
        {
            Launch = launch;
            Journal = journal;
            context = launch.Context;
            manager = launch.network.Session.Manager;
            initializationDeadline = Time.unscaledTime + 50f;
            seats[0].Connection = context.BluePlayerId;
            seats[1].Connection = context.RedPlayerId;
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (!economy) economy = root.GetComponentInChildren<GoldEconomy>();
                foreach (var placement in root.GetComponentsInChildren<BuildingPlacementController>(true))
                {
                    var seat = Find(placement.Owner);
                    if (seat != null) seat.Placement = placement;
                }
                foreach (var actor in root.GetComponentsInChildren<ZeppelinTowerController>(true))
                {
                    var seat = actor.Placement ? Find(actor.Placement.Owner) : null;
                    if (seat != null) seat.Template = actor;
                }
                foreach (var target in root.GetComponentsInChildren<CombatTarget>())
                {
                    if (!target.IsShip) continue;
                    if (target.Health.Owner == TerritoryOwner.Blue) blueShip = target.Health;
                    else if (target.Health.Owner == TerritoryOwner.Red) redShip = target.Health;
                }
                foreach (var deposit in root.GetComponentsInChildren<GoldDeposit>())
                {
                    if (deposit.DepositId > 0 && deposits.TryAdd(deposit.DepositId, deposit)) continue;
                    Debug.LogError($"[Battle] Missing or duplicate Gold Deposit ID on {deposit.name}.", deposit);
                    launch.RequestLeave();
                    return;
                }
            }
            if (!economy || !blueShip || !redShip || seats[0].Template == null || seats[1].Template == null)
            {
                launch.RequestLeave();
                return;
            }
            if (Host)
            {
                economy.MinePaid += MinePaid;
                blueShip.HealthChanged += ShipChanged;
                redShip.HealthChanged += ShipChanged;
            }
            manager.ServerManager.RegisterBroadcast<BattleInputAction>(InputAction,true);
            manager.ServerManager.RegisterBroadcast<BattleInputHeld>(InputHeld,true);
            manager.ClientManager.RegisterBroadcast<BattleSeatView>(SeatReceived);
            manager.ClientManager.RegisterBroadcast<BattlePilotView>(PilotReceived);
            manager.ClientManager.RegisterBroadcast<BattleBuildingCreated>(BuildingReceived);
            manager.ClientManager.RegisterBroadcast<BattleDepositView>(DepositReceived);
            manager.ClientManager.RegisterBroadcast<BattleBuildingVisual>(VisualReceived);
            manager.ClientManager.RegisterBroadcast<BuildingSnapshot>(PendingBuildingPoseReceived);
            manager.ClientManager.RegisterBroadcast<BattleShotView>(ShotReceived);
            manager.ClientManager.RegisterBroadcast<BattleMinePayment>(MineReceived);
            manager.ClientManager.RegisterBroadcast<BattleShipView>(ShipReceived);
            manager.ClientManager.RegisterBroadcast<BattleOutcomeView>(OutcomeReceived);
        }

        Seat Find(TerritoryOwner team) => team == TerritoryOwner.Blue ? seats[0] : team == TerritoryOwner.Red ? seats[1] : null;

        internal void BindPilot(ZeppelinNetworkInput pilot)
        {
            var seat = pilot.OwnerId == seats[0].Connection ? seats[0] : pilot.OwnerId == seats[1].Connection ? seats[1] : null;
            if (seat == null || !seat.Placement || !seat.Template || seat.Pilot) return;
            seat.Pilot = pilot;
            seat.Placement.BindPilot(this,pilot.transform);
            var controller = pilot.GetComponent<ZeppelinTowerController>() ?? pilot.gameObject.AddComponent<ZeppelinTowerController>();
            controller.BindOnline(this,seat.Placement,seat.Template);
            seat.Controller = controller;
            if (!Host && seat.SentPilot)
                controller.PresentPilot(seat.LastPilot,seat.Team == context.LocalTeam);
        }

        void Update()
        {
            if (!PilotsReady)
            {
                if (!initialized && Launch && Launch.Busy && Time.unscaledTime > initializationDeadline)
                    Launch.RequestLeave("The two players did not finish initializing. Create or join another lobby.");
                return;
            }
            initialized = true;
            var local = Find(context.LocalTeam);
            if (!local.Pilot.IsOwner) return;
            var control = !LocalMenuOpen && Application.isFocused
                ? ZeppelinTowerController.ReadContext(Keyboard.current,true) : default;
            if (!Host) local.Controller.PreviewAim(control.Aim);
            var pressed = FirstButton(control.Pressed);
            if (pressed != 0)
            {
                var msg = new BattleInputAction { Match = context.MatchId, Sequence = ++localAction, Button = (byte)pressed };
                if (Host) InputAction(HostConnection(),msg,Channel.Reliable);
                else manager.ClientManager.Broadcast(msg,Channel.Reliable);
            }
            if (Time.unscaledTime < nextHeld) return;
            nextHeld = Time.unscaledTime + 1f / 24f;
            var held = new BattleInputHeld { Match = context.MatchId, Sequence = ++localHeld,
                X = (sbyte)control.Aim.x, Y = (sbyte)control.Aim.y, Cancel = control.CancelHeld };
            if (Host) InputHeld(HostConnection(),held,Channel.Unreliable);
            else manager.ClientManager.Broadcast(held,Channel.Unreliable);
        }

        static BattleButtons FirstButton(BattleButtons available)
        {
            if ((available & BattleButtons.Cancel) != 0) return BattleButtons.Cancel;
            if ((available & BattleButtons.Upgrade) != 0) return BattleButtons.Upgrade;
            if ((available & BattleButtons.Right) != 0) return BattleButtons.Right;
            if ((available & BattleButtons.Left) != 0) return BattleButtons.Left;
            return available & BattleButtons.Action;
        }

        NetworkConnection HostConnection() => manager.ServerManager.Clients.TryGetValue(seats[0].Connection,out var peer) ? peer : null;
        Seat CommandSeat(NetworkConnection connection, string match)
        {
            if (!Simulating || match != context.MatchId || connection == null) return null;
            foreach (var seat in seats)
                if (seat.Pilot && seat.Pilot.OwnerId == seat.Connection && Journal.Member(connection,seat.Connection)) return seat;
            return null;
        }

        void InputAction(NetworkConnection peer, BattleInputAction request, Channel channel)
        {
            if (channel != Channel.Reliable) return;
            CommandSeat(peer,request.Match)?.Input.OfferAction(request.Sequence,request.Button,Time.unscaledTime);
        }

        void InputHeld(NetworkConnection peer, BattleInputHeld request, Channel channel) =>
            CommandSeat(peer,request.Match)?.Input.OfferHeld(request.Sequence,request.X,request.Y,request.Cancel,Time.unscaledTime);

        internal BattleControls Take(TerritoryOwner owner) =>
            Simulating ? Find(owner).Input.Take(Time.unscaledTime) : default;

        void LateUpdate()
        {
            if (!PilotsReady || Time.unscaledTime < nextSnapshot) return;
            nextSnapshot = Time.unscaledTime + .075f;
            if (!Host)
            {
                PresentPendingBuildings();
                foreach (var deposit in deposits.Values) deposit.PresentReplica(Journal.AppliedSequence);
                foreach (var item in buildings.Values) ApplyPending(item);
                return;
            }
            sampleSequence++;
            PublishSeat(seats[1]);
            foreach (var seat in seats) PublishPilot(seat);
            foreach (var entry in buildings) PublishBuilding(entry.Key,entry.Value,false);
            if (Simulating)
                foreach (var deposit in deposits.Values)
                    if (deposit.TryReadSnapshot(Journal.AppliedSequence, out var view))
                    {
                        view.Match = context.MatchId;
                        Guest(view);
                    }
            foreach (var shell in projectiles.Values)
                if (shell && shell.CanSample) SendShot(shell,BattleShotPhase.Motion);
        }

        void Guest<T>(T message, Channel channel = Channel.Reliable) where T : struct, IBroadcast
        {
            if (manager && manager.ServerManager.Clients.TryGetValue(seats[1].Connection,out var red) &&
                Journal.Member(red,seats[1].Connection))
                manager.ServerManager.Broadcast(red,message,true,channel);
        }

        bool Receive(string match) => !closing && !Host && Launch && Launch.IsActive && match == context.MatchId;
        bool ReceiveLive(string match) => Receive(match) && !Launch.Result.HasValue;

        void PublishSeat(Seat seat)
        {
            var control = seat.Controller;
            var target = control.Focus;
            int focus = !target ? 0 : target == seat.Placement.Ship ? -1 : target == seat.Pilot.transform ? -2 :
                target.TryGetComponent<BuildingActor>(out var actor) ? actor.BuildingId : 0;
            BattleHintView Hint(int i)
            {
                if (i >= control.HintCount) return default;
                var hint = control.HintAt(i);
                return new BattleHintView { Key = hint.Key, Label = hint.Action, Cost = hint.Cost, Available = hint.Available };
            }
            Guest(new BattleSeatView {
                Match = context.MatchId, Sequence = sampleSequence, Focus = focus,
                Gold = economy.GetGold(seat.Team), Income = economy.IncomePerMinute(seat.Team),
                SellProgress = control.SellProgress, Slot = (byte)seat.Placement.SelectedSlot,
                Shop = seat.Placement.ShopOpen, Carry = seat.Placement.IsCarrying,
                Dock = control.PilotHidden, HintCount = (byte)control.HintCount,
                First = Hint(0), Second = Hint(1), Third = Hint(2)
            },Channel.Unreliable);
        }

        void SeatReceived(BattleSeatView view, Channel channel)
        {
            if (!ReceiveLive(view.Match) || !Journal.Verified || view.Sequence <= receivedSeat || !seats[1].Controller) return;
            receivedSeat = view.Sequence;
            var seat = seats[1];
            var target = view.Focus == -1 ? seat.Placement.Ship : view.Focus == -2 ? seat.Pilot.transform :
                buildings.TryGetValue(view.Focus,out var item) && item.Actor ? item.Actor.transform : null;
            economy.PresentReplica(seat.Team,view.Gold,view.Income);
            seat.Controller.PresentReplica(target,view);
            HasPresentation = true;
        }

        void PublishPilot(Seat seat)
        {
            var control = seat.Controller;
            var view = new BattlePilotView
            {
                Match = context.MatchId, Team = (byte)seat.Team,
                Carry = seat.Placement.IsCarrying && !control.IsShipTransitioning, Slot = (byte)seat.Placement.SelectedSlot,
                Dock = control.PilotHidden, ShipDock = control.IsShipDocked,
                FacingRight = control.FacingRight, Shop = seat.Placement.ShopOpen
            };
            var last = seat.LastPilot;
            if (seat.SentPilot && last.Carry == view.Carry && last.Dock == view.Dock && last.Slot == view.Slot &&
                last.ShipDock == view.ShipDock && last.FacingRight == view.FacingRight && last.Shop == view.Shop) return;
            seat.LastPilot = view;
            seat.SentPilot = true;
            Guest(view);
        }

        void PilotReceived(BattlePilotView view, Channel channel)
        {
            if (!ReceiveLive(view.Match)) return;
            var seat = Find((TerritoryOwner)view.Team);
            if (seat == null) return;
            seat.LastPilot = view;
            seat.SentPilot = true;
            if (seat.Controller) seat.Controller.PresentPilot(view,seat.Team == context.LocalTeam);
        }

        internal int NextBuildingId() => ++buildingId;
        internal void BuildingCreated(BuildingPlacementController placement,GameObject obj,int slot,int id)
        {
            if (!Host) return;
            TrackBuilding(id,obj);
            Guest(new BattleBuildingCreated { Match=context.MatchId, Id=id, Slot=slot,
                Team=(byte)placement.Owner, Position=obj.transform.position,
                Rotation = obj.transform.rotation, TerrainSequence = Journal.AppliedSequence,
                Deposit = obj.TryGetComponent<MiningCamp>(out var mine) && mine.Deposit ? mine.Deposit.DepositId : 0 });
        }

        private void DepositReceived(BattleDepositView view, Channel channel)
        {
            // Buffer the initial resource state even if the guest is still finishing additive launch.
            if (channel == Channel.Reliable && !closing && !Host && Launch && view.Match == context.MatchId &&
                !Launch.Result.HasValue && deposits.TryGetValue(view.Deposit, out var deposit))
                deposit.OfferReplica(view);
        }

        void BuildingReceived(BattleBuildingCreated view, Channel channel)
        {
            if (!ReceiveLive(view.Match) || view.Id < 10000 || buildings.ContainsKey(view.Id) ||
                pendingBuildings.ContainsKey(view.Id)) return;
            if (view.TerrainSequence > Journal.AppliedSequence)
            {
                pendingBuildings.Add(view.Id, new PendingBuilding { Creation = view });
                return;
            }
            SpawnBuilding(view);
        }

        private Building SpawnBuilding(BattleBuildingCreated view)
        {
            var owner = Find((TerritoryOwner)view.Team);
            deposits.TryGetValue(view.Deposit, out var deposit);
            var obj = owner?.Placement.SpawnReplica(view.Slot, view.Position, view.Rotation, view.Id, deposit);
            if (!obj) { Launch.RequestLeave(); return null; }
            return TrackBuilding(view.Id, obj);
        }

        private void PendingBuildingPoseReceived(BuildingSnapshot view, Channel channel)
        {
            if (ReceiveLive(view.Match) && pendingBuildings.TryGetValue(view.Building, out var pending) &&
                pending.Pose.Phase != BuildingPhase.Destroyed &&
                view.Serial > pending.Pose.Serial && view.TerrainSequence >= pending.Creation.TerrainSequence &&
                view.TerrainSequence >= pending.Pose.TerrainSequence)
                pending.Pose = view;
        }

        private void PresentPendingBuildings()
        {
            foreach (var entry in pendingBuildings)
                if (entry.Value.Creation.TerrainSequence <= Journal.AppliedSequence)
                    readyBuildings.Add(entry.Key);
            foreach (int id in readyBuildings)
            {
                var pending = pendingBuildings[id];
                pendingBuildings.Remove(id);
                var item = SpawnBuilding(pending.Creation);
                if (item == null) continue;
                if (pending.Pose.Serial > 0)
                {
                    item.Actor.Receive(pending.Pose, Channel.Reliable);
                    item.Actor.PresentReplica(Journal.AppliedSequence);
                }
                if (pending.Visual.Sequence > 0)
                {
                    item.Pending = pending.Visual;
                    item.Revision = pending.Visual.Revision;
                }
            }
            readyBuildings.Clear();
        }

        Building TrackBuilding(int id, GameObject obj)
        {
            var entry = new Building {
                Actor=obj.GetComponent<BuildingActor>(), Health=obj.GetComponent<CombatHealth>(),
                Construction=obj.GetComponent<BuildingConstruction>(), Territory=obj.GetComponent<TerritorySource>(),
                Upgrade=obj.GetComponent<BuildingUpgrade>(), Cannon=obj.GetComponent<CannonTower>(), Shield=obj.GetComponent<ShieldTower>()
            };
            buildings.Add(id,entry);
            entry.Actor.Destroyed += _ => buildings.Remove(id);
            return entry;
        }

        void PublishBuilding(int id,Building item,bool important)
        {
            if (!item.Actor || !item.Actor.isActiveAndEnabled) return;
            var view = new BattleBuildingVisual {
                Match=context.MatchId, Id=id, Sequence=++visualSequence, TerrainSequence=Journal.AppliedSequence,
                Health=item.Health.CurrentHealth, MaxHealth=item.Health.MaxHealth,
                Level=item.Upgrade ? item.Upgrade.CurrentLevel : 1, Construction=item.Construction.Progress,
                Radius=item.Territory ? item.Territory.Radius : 0,
                Aim=item.Cannon ? item.Cannon.AimAngle : item.Shield ? item.Shield.AimAngle : 0,
                Power=item.Cannon ? item.Cannon.PowerNormalized : 0,
                Cooldown=item.Cannon ? item.Cannon.CooldownRemaining : item.Shield ? item.Shield.CooldownRemaining : 0,
                CooldownDuration=item.Cannon ? item.Cannon.CooldownDuration : item.Shield ? item.Shield.CooldownDuration : 0,
                ShieldAngle=item.Shield ? item.Shield.ShieldAngle : 0,
                ShieldMask=item.Shield ? item.Shield.LayerMask : (byte)0,
                LayerGeneration=item.Shield ? item.Shield.LayerGeneration : (byte)0
            };
            Channel channel = important || view.Health != item.LastHealth || view.Level != item.LastLevel ? Channel.Reliable : Channel.Unreliable;
            if (channel == Channel.Reliable) item.Revision++;
            view.Revision = item.Revision;
            item.LastHealth = view.Health;
            item.LastLevel = view.Level;
            Guest(view,channel);
        }
        uint visualSequence;

        internal void ShieldChanged(Component shield)
        {
            var actor = shield ? shield.GetComponentInParent<BuildingActor>() : null;
            if (actor && buildings.TryGetValue(actor.BuildingId,out var item))
                PublishBuilding(actor.BuildingId,item,true);
        }

        void VisualReceived(BattleBuildingVisual view, Channel channel)
        {
            if (!ReceiveLive(view.Match)) return;
            if (pendingBuildings.TryGetValue(view.Id, out var pending))
            {
                if (view.Sequence > pending.Visual.Sequence &&
                    (channel == Channel.Reliable || view.Revision == pending.Visual.Revision))
                    pending.Visual = view;
                return;
            }
            if (!buildings.TryGetValue(view.Id,out var item) || view.Sequence <= item.Pending.Sequence) return;
            if (channel == Channel.Unreliable && view.Revision != item.Revision) return;
            item.Revision = view.Revision;
            item.Pending = view;
            ApplyPending(item);
        }

        void ApplyPending(Building item)
        {
            var view = item.Pending;
            if (view.Sequence <= item.Applied || view.TerrainSequence > Journal.AppliedSequence ||
                !item.Actor || !item.Actor.isActiveAndEnabled) return;
            item.Applied = view.Sequence;
            item.Construction.PresentReplica(view.Construction,view.Radius);
            if (item.Upgrade) item.Upgrade.PresentReplica(view.Level);
            item.Health.PresentReplica(view.Health,view.MaxHealth);
            bool occupied = seats[1].Controller && seats[1].Controller.PilotHidden && seats[1].Controller.Focus == item.Actor.transform;
            if (item.Cannon) item.Cannon.PresentReplica(view.Aim,view.Power,view.Cooldown,view.CooldownDuration,occupied);
            if (item.Shield) item.Shield.PresentReplica(view.Aim,view.ShieldAngle,view.Cooldown,view.CooldownDuration,
                view.ShieldMask,view.LayerGeneration,occupied);
        }

        internal void ShotCreated(CannonProjectile projectile)
        {
            if (!Host) return;
            int id=++shotId;
            projectile.BindOnline(this,id);
            projectiles.Add(id,projectile);
            SendShot(projectile,BattleShotPhase.Spawn);
        }

        internal void SendShot(CannonProjectile shot, BattleShotPhase state, float effect = 0)
        {
            if (!Host || closing || shot.ShotId == 0) return;
            var view = shot.ReadShot(state,effect);
            view.Match = context.MatchId;
            view.Sequence = ++visualSequence;
            if (state != BattleShotPhase.Motion) shot.ShotRevision++;
            view.Revision = shot.ShotRevision;
            Guest(view,state == BattleShotPhase.Motion ? Channel.Unreliable : Channel.Reliable);
        }

        internal void ShotRemoved(CannonProjectile shot)
        {
            if (!projectiles.Remove(shot.ShotId)) return;
            SendShot(shot,BattleShotPhase.Retire);
        }

        void ShotReceived(BattleShotView view, Channel channel)
        {
            if (!ReceiveLive(view.Match)) return;
            projectileSequences.TryGetValue(view.Id,out var last);
            if (view.Sequence <= last.sequence || view.Phase == BattleShotPhase.Motion && view.Revision != last.revision) return;
            if (view.Phase == BattleShotPhase.Spawn)
            {
                if (projectiles.ContainsKey(view.Id)) return;
                var prefab = Find((TerritoryOwner)view.Team)?.Placement.FindShotPrefab();
                if (!prefab) return;
                var shell = Instantiate(prefab,view.Position,Quaternion.identity,transform);
                projectiles.Add(view.Id,shell);
            }
            if (!projectiles.TryGetValue(view.Id,out var projectile)) return;
            projectileSequences[view.Id] = (view.Sequence,view.Revision);
            if (view.Phase == BattleShotPhase.Retire)
            {
                projectiles.Remove(view.Id);
                projectileSequences.Remove(view.Id);
            }
            if (projectile) projectile.PresentShot(view);
        }

        void MinePaid(TerritoryOwner owner,int amount,Vector3 origin)
        {
            if (owner == TerritoryOwner.Red && Simulating)
                Guest(new BattleMinePayment { Match=context.MatchId, Gold=amount, Origin=origin });
        }

        void MineReceived(BattleMinePayment view, Channel channel)
        {
            if (ReceiveLive(view.Match)) economy.PresentIncome(TerritoryOwner.Red,view.Gold,view.Origin);
        }

        void ShipChanged(int _, int __)
        {
            if (Simulating) Guest(new BattleShipView { Match=context.MatchId,
                BlueHealth=blueShip.CurrentHealth, RedHealth=redShip.CurrentHealth });
        }

        void ShipReceived(BattleShipView view, Channel channel)
        {
            if (!ReceiveLive(view.Match)) return;
            blueShip.PresentReplica(view.BlueHealth,blueShip.MaxHealth);
            redShip.PresentReplica(view.RedHealth,redShip.MaxHealth);
        }

        internal void SendResult(MatchWinner winner)
        {
            Guest(new BattleOutcomeView { Match=context.MatchId, Winner=(byte)winner,
                BlueHealth=blueShip.CurrentHealth, RedHealth=redShip.CurrentHealth });
        }

        void OutcomeReceived(BattleOutcomeView view, Channel channel)
        {
            if (!ReceiveLive(view.Match) || view.Winner > (byte)MatchWinner.Draw) return;
            blueShip.PresentReplica(view.BlueHealth,blueShip.MaxHealth);
            redShip.PresentReplica(view.RedHealth,redShip.MaxHealth);
            GetComponent<BattleMatch>().PresentOnlineResult((MatchWinner)view.Winner);
            foreach (var shell in projectiles.Values) if (shell) Destroy(shell.gameObject);
            projectiles.Clear();
            projectileSequences.Clear();
        }

        void OnDestroy()
        {
            closing = true;
            pendingBuildings.Clear();
            readyBuildings.Clear();
            if (economy) economy.MinePaid -= MinePaid;
            if (blueShip) blueShip.HealthChanged -= ShipChanged;
            if (redShip) redShip.HealthChanged -= ShipChanged;
            if (!manager) return;
            manager.ServerManager.UnregisterBroadcast<BattleInputAction>(InputAction);
            manager.ServerManager.UnregisterBroadcast<BattleInputHeld>(InputHeld);
            manager.ClientManager.UnregisterBroadcast<BattleSeatView>(SeatReceived);
            manager.ClientManager.UnregisterBroadcast<BattlePilotView>(PilotReceived);
            manager.ClientManager.UnregisterBroadcast<BattleBuildingCreated>(BuildingReceived);
            manager.ClientManager.UnregisterBroadcast<BattleDepositView>(DepositReceived);
            manager.ClientManager.UnregisterBroadcast<BattleBuildingVisual>(VisualReceived);
            manager.ClientManager.UnregisterBroadcast<BuildingSnapshot>(PendingBuildingPoseReceived);
            manager.ClientManager.UnregisterBroadcast<BattleShotView>(ShotReceived);
            manager.ClientManager.UnregisterBroadcast<BattleMinePayment>(MineReceived);
            manager.ClientManager.UnregisterBroadcast<BattleShipView>(ShipReceived);
            manager.ClientManager.UnregisterBroadcast<BattleOutcomeView>(OutcomeReceived);
        }
    }
}
