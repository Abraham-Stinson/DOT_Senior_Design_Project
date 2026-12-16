using System;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Combat;
using PirateGame.Gameplay.Economy;
using PirateGame.Gameplay.Terrain;
using PirateGame.Gameplay.Territory;
using UnityEngine;

namespace PirateGame.Gameplay
{
    public enum TutorialStep
    {
        Movement, DockShip, PurchaseBalloon, PlaceBalloon, PurchaseSecondBalloon, ReachDeposit,
        PurchaseMine, PlaceMine, MineIncome, PurchaseCannon, PlaceCannon, DockCannon, Aim, Fire, Complete, FreeCombat
    }

    public sealed class CampaignTutorialRun : IDisposable
    {
        private readonly BattleMatch match;
        private readonly ZeppelinTowerController pilot;
        private readonly ZeppelinMotor motor;
        private readonly BuildingPlacementController placement;
        private readonly float movementThreshold, aimThreshold, completionDuration;
        private bool dockedShip, shot, disposed;
        private float distance, elapsed, startingAngle;
        private CannonTower aimingTower;
        private CannonTower firedTower;
        private bool aimed;
        private GoldDeposit deposit;
        private bool mineSite;
        private float nextSiteCheck;

        public TutorialStep Step { get; private set; }
        public bool Running => !disposed && match && !match.Result.HasValue &&
            BattleSessionBootstrap.CanControl(match.gameObject.scene, placement.Owner);
        public bool ShopOpen => placement.ShopOpen;
        public bool IsCarrying => placement.IsCarrying;
        public int CarriedCard => placement.TutorialCarriedCard;
        public Transform Headquarters => placement.Ship;
        public GoldDeposit Deposit => deposit;
        public CannonTower Tower { get; private set; }
        public bool SiteUsable => mineSite;

        internal CampaignTutorialRun(BattleMatch match, ZeppelinMotor motor, TerritoryOwner team,
            float movementThreshold, float aimThreshold, float completionDuration)
        {
            this.match = match;
            this.motor = motor;
            this.movementThreshold = movementThreshold;
            this.aimThreshold = aimThreshold;
            this.completionDuration = completionDuration;
            pilot = motor.GetComponent<ZeppelinTowerController>();
            placement = pilot.Placement;
            if (placement.Owner != team) throw new InvalidOperationException("Tutorial pilot and placement team differ.");
            motor.ControlledDistance += RecordMovement;
            pilot.CannonAngleChanged += RecordAim;
            pilot.CannonShot += RecordShot;
            match.Finished += FinishMatch;
        }

        public bool CanAfford(int slot) => placement.CanAffordTutorialCard(slot);

        public Transform PlacementTarget(int slot, Vector2 preferred, bool approachDeposit)
        {
            if (CarriedCard != slot) return null;
            return placement.TutorialMarker(preferred, slot == 1 || approachDeposit ? deposit : null, approachDeposit);
        }

        public void Tick(float delta)
        {
            if (!Running || Step == TutorialStep.FreeCombat) return;
            if (shot)
            {
                elapsed += delta;
                if (elapsed >= completionDuration && match.EnterFreeCombat()) Step = TutorialStep.FreeCombat;
                return;
            }
            Step = Evaluate();
        }

        private TutorialStep Evaluate()
        {
            if (distance < movementThreshold) return TutorialStep.Movement;
            dockedShip |= pilot.IsShipDocked && !pilot.IsShipTransitioning && placement.ShopOpen;
            if (!dockedShip) return TutorialStep.DockShip;

            var mine = FindMine();
            if (!mine)
            {
                RefreshDeposit();
                if (!mineSite)
                {
                    bool balloonPending = false, firstExpansion = false;
                    foreach (var building in BuildingFootprint.ActiveBuildings)
                    {
                        if (!Owns(building, building.Owner) || !building.IsFloating) continue;
                        if (!BuildingConstruction.IsComplete(building)) { balloonPending = true; continue; }
                        if (building.TryGetComponent<TerritorySource>(out var source) && placement.ExpandsTutorialTerritory(source))
                            firstExpansion = true;
                    }

                    if (!firstExpansion)
                        return CarriedCard == 0 || balloonPending ? TutorialStep.PlaceBalloon : TutorialStep.PurchaseBalloon;
                    return CarriedCard == 0 || balloonPending ? TutorialStep.ReachDeposit : TutorialStep.PurchaseSecondBalloon;
                }
                return CarriedCard == 1 ? TutorialStep.PlaceMine : TutorialStep.PurchaseMine;
            }
            if (!mine.TutorialOperational) return TutorialStep.PlaceMine;
            if (!mine.HasPaidGold) return TutorialStep.MineIncome;

            Tower = FindTower();
            if (!Tower) return CarriedCard == 2 ? TutorialStep.PlaceCannon : TutorialStep.PurchaseCannon;
            if (firedTower && IsUsable(firedTower))
            {
                shot = true;
                return TutorialStep.Complete;
            }
            if (!IsUsable(Tower)) return TutorialStep.PlaceCannon;
            if (!pilot.IsDocked || pilot.DockedTower != Tower)
            {
                aimingTower = null;
                aimed = false;
                return TutorialStep.DockCannon;
            }
            return aimed && aimingTower == Tower ? TutorialStep.Fire : TutorialStep.Aim;
        }

        private MiningCamp FindMine()
        {
            foreach (var mine in MiningCamp.Active)
                if (Owns(mine, mine.Owner) && mine.Deposit && mine.Deposit.IsClaimedBy(mine)) return mine;
            return null;
        }

        private void RefreshDeposit()
        {
            if (Time.time < nextSiteCheck && deposit) return;
            nextSiteCheck = Time.time + .15f;
            deposit = null;
            foreach (var candidate in GoldDeposit.ActiveDeposits)
            {
                if (!candidate || candidate.gameObject.scene != match.gameObject.scene) continue;
                if (candidate.DepositId == 1) { deposit = candidate; break; }
                if (!deposit) deposit = candidate;
            }
            mineSite = placement.CanPlaceTutorialMine(deposit, 1);
        }

        private CannonTower FindTower()
        {
            var docked = pilot.DockedTower;
            if (docked && IsUsable(docked)) return docked;
            CannonTower fallback = null, best = null;
            float distance = float.PositiveInfinity;
            foreach (var tower in CannonTower.ActiveTowers)
            {
                if (!Owns(tower, tower.Owner)) continue;
                if (!fallback) fallback = tower;
                if (!IsUsable(tower) || tower.IsOccupied) continue;
                float score = (tower.transform.position - pilot.transform.position).sqrMagnitude;
                if (score >= distance) continue;
                distance = score;
                best = tower;
            }
            return best ? best : fallback;
        }

        private bool Owns(Component unit, TerritoryOwner owner) => unit && unit.gameObject.scene == match.gameObject.scene &&
            owner == placement.Owner && (!unit.TryGetComponent<CombatHealth>(out var health) || !health.IsDead);

        private bool IsUsable(CannonTower tower) => Owns(tower, tower.Owner) && tower.isActiveAndEnabled && tower.DockPoint &&
            BuildingConstruction.IsComplete(tower) &&
            (!tower.TryGetComponent<BuildingSupport>(out var support) || support.Phase == BuildingPhase.Grounded);

        private void RecordMovement(float amount)
        {
            if (Running && Step == TutorialStep.Movement && !pilot.IsShipTransitioning && !pilot.IsShipDocked && !pilot.IsDocked)
                distance += amount;
        }

        private void RecordAim(CannonTower tower, float previous, float angle)
        {
            if (!Running || !IsUsable(tower)) return;
            if (aimingTower != tower)
            {
                aimingTower = tower;
                startingAngle = previous;
                aimed = false;
            }
            aimed |= Mathf.Abs(Mathf.DeltaAngle(startingAngle, angle)) >= aimThreshold;
        }

        private void RecordShot(CannonTower tower)
        {
            if (Running && aimingTower == tower && aimed && IsUsable(tower)) firedTower = tower;
        }

        private void FinishMatch(BattleMatchResult _) => Dispose();

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (motor) motor.ControlledDistance -= RecordMovement;
            if (pilot)
            {
                pilot.CannonAngleChanged -= RecordAim;
                pilot.CannonShot -= RecordShot;
            }
            if (match) match.Finished -= FinishMatch;
        }
    }
}
