using System.Collections.Generic;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Combat;
using PirateGame.Gameplay.Economy;
using PirateGame.Gameplay.Territory;
using UnityEngine;

namespace PirateGame.Gameplay.AI
{
    public enum EnemyAiGoal { Idle, ImproveEconomy, ExpandTerritory, BuildOffense, Attack, Defend, Upgrade, Recover }

    public sealed class EnemyAiBrain : MonoBehaviour
    {
        private enum Step { Decide, Undocked, AtShop, CardSelected, Purchased, AtSite, Placed, AtTower, Aiming, Recovered }
        private readonly struct Plan
        {
            internal readonly EnemyAiGoal Goal;
            internal readonly int Slot;
            internal readonly Transform Tower;
            internal readonly BuildingPlacementController.PilotSite Site;
            internal readonly float Value;

            internal Plan(EnemyAiGoal goal, float value, int slot = -1, Transform tower = null,
                BuildingPlacementController.PilotSite site = default) =>
                (Goal, Value, Slot, Tower, Site) = (goal, value, slot, tower, site);
        }

        private readonly List<BuildingPlacementController.PilotSite> sites = new();
        private readonly List<CombatTarget> targets = new();
        private readonly Dictionary<(int slot, Vector2Int cell), float> rejectedSites = new();
        private readonly Dictionary<Transform, float> rejectedTowers = new();
        private readonly float[] cardReady = new float[BattleCards.SlotCount];
        private readonly int[] cardFailures = new int[BattleCards.SlotCount];
        private AiPilotDriver pilot;
        private BattleMatch match;
        private AiShotPlanner shots;
        private AiDifficultyProfile profile;
        private Plan plan;
        private BuildingPlacementController.PilotSite site;
        private Step step;
        private bool awaiting, campaign, campaignShieldDefense, stormbreaker, hasAim;
        private float clock, nextDecision, aimDeadline, nextAim, firstAttackAt;
        private Vector2 aim, threatOrigin;
        private uint aimRevision, decisionRevision;
        private int placementAttempts;
        private int gold, mines, balloons, cannons, shields;
        private float income, threat, forwardCannon;
        private Transform offensiveTower, defensiveTower, upgradeTower;
        private GoldDeposit expansionDeposit;
        private BuildingPlacementController Placement => pilot.Placement;
        private TerritoryOwner Team => pilot.Team;
        private Vector2 Home => Placement.Ship.position;
        private Vector2 Enemy => match.PlayerHeadquarters.transform.position;

        public EnemyAiGoal Goal { get; private set; }
        public string CurrentStep => step.ToString();
        public string LastFailure { get; private set; }
        public int Difficulty { get; private set; }
        public float DecisionInterval => profile.DecisionInterval;
        public int BuildingsPlaced { get; private set; }
        public int CannonShots { get; private set; }
        public int ShieldActivations { get; private set; }
        public int Upgrades { get; private set; }
        public int ObservedGold => gold;
        public float Utility => plan.Value;

#if UNITY_EDITOR
        internal static int? TestSeed { get; set; }
#endif

        internal void Bind(AiPilotDriver pilot, BattleMatch match, BattleLaunchContext context)
        {
            (this.pilot, this.match) = (pilot, match);
            campaign = context.Mode == BattleMode.Campaign;
            campaignShieldDefense = campaign && context.CampaignLevelId >= 2;
            stormbreaker = campaign && context.MapId == BattleLaunchContext.CampaignThirdMap;
            Difficulty = campaign && context.CampaignLevelId == 1 ? 0 : context.AiDifficulty;
            profile = AiDifficultyProfile.For(Difficulty);
            int seed = unchecked((int)(System.DateTime.UtcNow.Ticks ^ GetInstanceID()));
#if UNITY_EDITOR
            seed = TestSeed ?? seed;
#endif
            shots = new AiShotPlanner(seed);
            nextDecision = profile.Reaction;
            firstAttackAt = campaign ? 12f : profile.Reaction;
        }

        internal void ResetAfterManualControl()
        {
            awaiting = false;
            Finish();
        }

        private void Update()
        {
            if (!pilot || !pilot.CanAct || !match.PlayerHeadquarters) return;
            clock += Time.deltaTime;
            if (pilot.State == AiPilotState.Running || pilot.InTransit) return;
            if (awaiting)
            {
                awaiting = false;
                if (pilot.State != AiPilotState.Succeeded)
                {
                    if (step is Step.AtSite or Step.Placed && TryAnotherSite()) return;
                    Fail(pilot.FailureReason ?? "Pilot action failed");
                    return;
                }
            }
            switch (step)
            {
                case Step.Decide:
                    if (clock >= nextDecision) Decide();
                    break;
                case Step.Undocked:
                    StartPlan();
                    break;
                case Step.AtShop:
                    Command(AiPilotAction.SelectCard, Step.CardSelected, slot: plan.Slot);
                    break;
                case Step.CardSelected:
                    Command(AiPilotAction.Purchase, Step.Purchased);
                    break;
                case Step.Purchased:
                    placementAttempts = 0;
                    if (!TryAnotherSite(false)) Fail("No current cargo site");
                    break;
                case Step.AtSite:
                    if (pilot.TryCapturePlacement(out var capture) &&
                        (site.Deposit ? capture.Capture.Deposit == site.Deposit :
                            Vector2.Distance(capture.Position, site.Position) < .65f) &&
                        pilot.TryPlace(capture))
                    {
                        step = Step.Placed;
                        awaiting = true;
                    }
                    else if (!TryAnotherSite()) Fail("Live placement changed");
                    break;
                case Step.Placed:
                    BuildingsPlaced++;
                    System.Array.Clear(cardFailures, 0, cardFailures.Length);
                    Finish();
                    break;
                case Step.AtTower:
                    BeginTowerOperation();
                    break;
                case Step.Aiming:
                    Aim();
                    break;
                case Step.Recovered:
                    Finish();
                    break;
            }
        }

        private void Decide()
        {
            if (decisionRevision != pilot.TerrainRevision)
            {
                decisionRevision = pilot.TerrainRevision;
                System.Array.Clear(cardFailures, 0, cardFailures.Length);
            }
            Observe();
            if (pilot.Carrying)
            {
                Goal = EnemyAiGoal.Recover;
                Command(AiPilotAction.CancelCarry, Step.Recovered);
                return;
            }
            Plan best = default;
            int cannonCost = CostOf<CannonTower>();
            if (offensiveTower && clock >= firstAttackAt)
            {
                var cannon = offensiveTower.GetComponent<CannonTower>();
                float distance = Vector2.Distance(cannon.transform.position, Enemy);
                float score = AimRange(cannon, Enemy) ? 125 : distance < 8f ? 66 : 12;
                Consider(ref best, new Plan(EnemyAiGoal.Attack, score, tower: offensiveTower));
            }
            if (defensiveTower && (threat > .1f || campaignShieldDefense))
                Consider(ref best, new Plan(EnemyAiGoal.Defend, (95 + threat * 33) * profile.Defense, tower: defensiveTower));
            if (upgradeTower)
            {
                var upgrade = upgradeTower.GetComponent<BuildingUpgrade>();
                bool forward = upgradeTower.TryGetComponent<CannonTower>(out var cannon) &&
                    !AimRange(cannon, Enemy) && Vector2.Distance(upgradeTower.position, Enemy) < 10;
                if (gold >= upgrade.NextUpgradeCost + (cannons == 0 ? cannonCost : 0))
                    Consider(ref best, new Plan(EnemyAiGoal.Upgrade, (forward ? 105 : 79) * profile.Upgrade, tower: upgradeTower));
            }

            for (int index = 0; index < BattleCards.SlotCount; index++)
            {
                var card = Placement.GetSlot(index);
                if (card?.prefab == null || gold < card.cost || clock < cardReady[index] || cardFailures[index] >= 3) continue;
                float value;
                EnemyAiGoal goal;
                if (card.prefab.TryGetComponent<MiningCamp>(out _))
                {
                    if (mines >= (Difficulty == 2 ? 3 : 2) || mines > 0 && gold < card.cost + cannonCost) continue;
                    goal = EnemyAiGoal.ImproveEconomy;
                    value = (mines == 0 ? 104f : 52f) * profile.Economy / (1 + Mathf.Max(0, income - 60) / 500);
                }
                else if (card.prefab.TryGetComponent<CannonTower>(out _))
                {
                    if (cannons >= 3) continue;
                    goal = EnemyAiGoal.BuildOffense;
                    value = cannons == 0 ? 86 : 94;
                    // Secure a first firing position after the home mine before expanding farther.
                    if (stormbreaker && mines > 0 && cannons == 0) value = 108;
                }
                else if (card.prefab.TryGetComponent<ShieldTower>(out _))
                {
                    if (shields > 0 || cannons == 0 && (campaignShieldDefense || gold < card.cost + cannonCost)) continue;
                    goal = EnemyAiGoal.Defend;
                    value = (44 + threat * 110) * profile.Defense;
                    if (campaignShieldDefense) value = Mathf.Max(135, value);
                }
                else if (card.placementMode == BuildingPlacementController.PlacementMode.Floating && card.territoryRadius > 0)
                {
                    if (balloons >= 9 || cannons > 0 && gold < card.cost + Mathf.Min(20, cannonCost)) continue;
                    goal = EnemyAiGoal.ExpandTerritory;
                    value = (expansionDeposit && mines == 0 ? 102 : 82) * profile.Expansion;
                }
                else continue;

                if (value <= best.Value || !TrySite(index, goal, out var candidate)) continue;
                Consider(ref best, new Plan(goal, value, index, site: candidate));
            }

            if (best.Goal == EnemyAiGoal.Idle)
            {
                Finish();
                return;
            }
            plan = best;
            Goal = best.Goal;
            site = plan.Site;
            if (pilot.BuildingDocked || pilot.ShipDocked && plan.Slot < 0)
                Command(AiPilotAction.Undock, Step.Undocked);
            else StartPlan();
        }

        private void StartPlan()
        {
            if (plan.Slot >= 0)
                Command(AiPilotAction.Dock, Step.AtShop);
            else if (plan.Tower)
                Command(AiPilotAction.BuildingInteraction, Step.AtTower, building: plan.Tower);
            else Fail("Target unavailable");
        }

        private void Observe()
        {
            gold = Placement.Economy.GetGold(Team);
            income = Placement.Economy.IncomePerMinute(Team);
            mines = balloons = cannons = shields = 0;
            forwardCannon = float.PositiveInfinity;
            offensiveTower = defensiveTower = upgradeTower = null;
            threat = 0;
            threatOrigin = Enemy;
            var headquarters = Placement.Ship.GetComponent<CombatHealth>();
            if (headquarters && headquarters.MaxHealth > 0)
                threat = Mathf.Clamp01(1.15f * (1f - (float)headquarters.CurrentHealth / headquarters.MaxHealth));
            foreach (var shot in FindObjectsByType<CannonProjectile>(FindObjectsSortMode.None))
            {
                if (shot.gameObject.scene != gameObject.scene || shot.Owner == Team || !shot.CanSample) continue;
                Vector2 toHome = Home - (Vector2)shot.transform.position;
                if (toHome.sqrMagnitude > 30 || Vector2.Dot(toHome.normalized, shot.FlightVelocity.normalized) < .65f) continue;
                threat = 1f;
                threatOrigin = shot.transform.position;
                break;
            }
            float bestAttack = float.NegativeInfinity;
            foreach (var building in BuildingFootprint.ActiveBuildings)
            {
                if (!building || building.gameObject.scene != gameObject.scene) continue;
                if (building.Owner != Team)
                {
                    if (building.TryGetComponent<CannonTower>(out _) && Vector2.Distance(building.Center, Home) < 6.5f && threat < .6f)
                    {
                        threat = .6f;
                        threatOrigin = building.Center;
                    }
                    continue;
                }
                if (building.TryGetComponent<MiningCamp>(out _)) mines++;
                if (building.IsFloating) balloons++;
                bool usable = building.TryGetComponent<BuildingConstruction>(out var construction) && construction.CanInteract &&
                    (!rejectedTowers.TryGetValue(building.transform, out float until) || clock >= until);
                var cannon = building.GetComponent<CannonTower>();
                var shield = building.GetComponent<ShieldTower>();
                if (cannon)
                {
                    cannons++;
                    float distance = Vector2.Distance(building.Center, Enemy);
                    forwardCannon = Mathf.Min(distance, forwardCannon);
                    float score = (AimRange(cannon, Enemy) ? 14 : 0) - distance;
                    if (usable && !cannon.IsOccupied && cannon.CooldownRemaining <= 0f && score > bestAttack)
                    {
                        bestAttack = score;
                        offensiveTower = cannon.transform;
                    }
                }
                else if (shield)
                {
                    shields++;
                    if (usable && !shield.IsOccupied && shield.CooldownRemaining <= 0f && shield.RemainingLayers == 0)
                        defensiveTower = shield.transform;
                }
                else continue;

                if (usable && building.TryGetComponent<BuildingUpgrade>(out var upgrade) && !upgrade.IsMaxLevel &&
                    (!cannon || cannon.CooldownRemaining <= 0) && (!shield || shield.CooldownRemaining <= 0))
                {
                    if (!upgradeTower || Vector2.Distance(upgradeTower.position, Enemy) > Vector2.Distance(building.Center, Enemy))
                        upgradeTower = upgrade.transform;
                }
            }
            expansionDeposit = null;
            float nearest = float.PositiveInfinity;
            foreach (var deposit in GoldDeposit.ActiveDeposits)
            {
                if (!deposit || deposit.gameObject.scene != gameObject.scene || !deposit.IsAvailable ||
                    Placement.OwnsPlacementPoint(deposit.Position)) continue;
                float distance = Vector2.Distance(Home, deposit.Position);
                if (distance < nearest && distance < Vector2.Distance(Enemy, deposit.Position) + 1)
                {
                    nearest = distance;
                    expansionDeposit = deposit;
                }
            }
        }

        private bool TrySite(int index, EnemyAiGoal goal, out BuildingPlacementController.PilotSite result)
        {
            result = default;
            var card = Placement.GetSlot(index);
            Placement.ReadPilotSites(index, sites);
            Vector2 objective = goal switch
            {
                EnemyAiGoal.ExpandTerritory when expansionDeposit && mines == 0 => expansionDeposit.Position,
                EnemyAiGoal.BuildOffense when stormbreaker && cannons == 0 => Home,
                _ => Enemy
            };
            float ownedDistance = Vector2.Distance(Home, objective);
            if (goal == EnemyAiGoal.ExpandTerritory)
                foreach (var source in TerritorySource.ActiveSources)
                    if (source && source.Owner == Team && source.gameObject.scene == gameObject.scene && source.Radius > 0)
                        ownedDistance = Mathf.Min(ownedDistance, Vector2.Distance(source.Center, objective));

            float best = float.NegativeInfinity;
            foreach (var candidate in sites)
            {
                if (rejectedSites.TryGetValue(SiteKey(index, candidate), out float ready) && clock < ready) continue;
                float score = goal switch
                {
                    EnemyAiGoal.ImproveEconomy => -Vector2.Distance(Home, candidate.Position),
                    EnemyAiGoal.Defend => -Vector2.Distance(Home, candidate.Position) - Mathf.Abs(candidate.Position.y - Home.y),
                    _ => -Vector2.Distance(objective, candidate.Position)
                };
                if (goal == EnemyAiGoal.ExpandTerritory && (-score > ownedDistance - .55f ||
                    -score < card.territoryRadius * .45f)) continue;
                if (goal == EnemyAiGoal.BuildOffense && cannons > 0 && -score > forwardCannon - .85f) continue;
                score -= .1f * Vector2.Distance(transform.position, candidate.Approach);
                if (score <= best || !pilot.CanApproachSite(candidate, card)) continue;
                best = score;
                result = candidate;
            }
            return !float.IsNegativeInfinity(best);
        }

        private bool TryAnotherSite(bool rejectCurrent = true)
        {
            if (rejectCurrent) rejectedSites[SiteKey(plan.Slot, site)] = clock + 10;
            if (++placementAttempts > 3 || !pilot.Carrying || !TrySite(plan.Slot, plan.Goal, out site)) return false;
            return Command(AiPilotAction.Move, Step.AtSite, site.Approach);
        }

        private void BeginTowerOperation()
        {
            if (!plan.Tower || !pilot.BuildingDocked) { Fail("Tower lost"); return; }
            if (plan.Goal == EnemyAiGoal.Upgrade)
            {
                if (!pilot.OperateTower(plan.Tower, Vector2.zero, upgrade: true)) { Fail("Upgrade rejected"); return; }
                Upgrades++;
                Command(AiPilotAction.Undock, Step.Recovered);
                return;
            }
            aimDeadline = clock + 5f;
            nextAim = clock + profile.Reaction;
            hasAim = false;
            step = Step.Aiming;
        }

        private void Aim()
        {
            if (!plan.Tower || !pilot.BuildingDocked || clock >= aimDeadline) { Fail("Aim expired"); return; }
            if (clock < nextAim) return;
            if (plan.Tower.TryGetComponent<CannonTower>(out var cannon))
            {
                if (!hasAim || aimRevision != pilot.TerrainRevision)
                {
                    GatherTargets(cannon);
                    hasAim = shots.TrySolve(cannon, targets, profile, out aim);
                    aimRevision = pilot.TerrainRevision;
                    if (!hasAim)
                    {
                        nextAim = clock + profile.Replan;
                        return;
                    }
                }
                Vector2 error = aim - cannon.CurrentAimVector;
                if (error.sqrMagnitude > .022f * .022f)
                {
                    pilot.OperateTower(plan.Tower, Vector2.ClampMagnitude(error * 9, 1));
                    return;
                }
                if (!cannon.CanFire || !shots.SafeToFire(cannon)) { Fail("Shot rejected by live aim"); return; }
                if (!pilot.OperateTower(plan.Tower, Vector2.zero, fire: true)) { Fail("Fire rejected"); return; }
                CannonShots++;
            }
            else if (plan.Tower.TryGetComponent<ShieldTower>(out var shield))
            {
                Vector2 direction = (threatOrigin - (Vector2)shield.transform.position).normalized;
                if (direction == Vector2.zero) direction = (Enemy - Home).normalized;
                if (Mathf.Abs(Mathf.DeltaAngle(shield.AimAngle, AiShotPlanner.Angle(direction))) > 4f)
                {
                    pilot.OperateTower(plan.Tower, direction);
                    return;
                }
                if (!pilot.OperateTower(plan.Tower, Vector2.zero, fire: true)) { Fail("Shield rejected"); return; }
                ShieldActivations++;
            }
            Finish();
        }

        private void GatherTargets(CannonTower cannon)
        {
            targets.Clear();
            foreach (var target in FindObjectsByType<CombatTarget>(FindObjectsSortMode.None))
                if (target.gameObject.scene == gameObject.scene && target.Health && target.Health.Owner != Team &&
                    target.Health.Owner != TerritoryOwner.None && !target.Health.IsDead && target.Hitbox)
                    targets.Add(target);
            targets.Sort((left, right) => TargetPriority(right, cannon).CompareTo(TargetPriority(left, cannon)));
        }

        private float TargetPriority(CombatTarget target, CannonTower cannon)
        {
            Vector2 position = target.Hitbox.bounds.center;
            float value = target.IsShip ? 25 : target.GetComponent<CannonTower>() ? 19 : 13;
            return value + (AimRange(cannon, position) ? 40 : 0) - Vector2.Distance(cannon.transform.position, position);
        }

        private int CostOf<T>() where T : Component
        {
            for (int index = 0; index < BattleCards.SlotCount; index++)
            {
                var card = Placement.GetSlot(index);
                if (card?.prefab && card.prefab.TryGetComponent<T>(out _)) return card.cost;
            }
            return 0;
        }

        private static bool AimRange(CannonTower cannon, Vector2 target) =>
            AiShotPlanner.CouldReach(cannon.Muzzle.position, target, cannon.MaxProjectileSpeed, Mathf.Abs(Physics2D.gravity.y));

        private static void Consider(ref Plan best, Plan candidate)
        {
            if (candidate.Value > best.Value) best = candidate;
        }

        private static (int, Vector2Int) SiteKey(int slot, BuildingPlacementController.PilotSite candidate) =>
            (slot, Vector2Int.RoundToInt(candidate.Position * 2f));

        private bool Command(AiPilotAction action, Step next, Vector2 target = default, Transform building = null, int slot = 0)
        {
            // Longer routes around the Stormbreaker shelves still use the pilot's stall and retry limits.
            float timeout = stormbreaker && action is (AiPilotAction.Move or AiPilotAction.Dock or AiPilotAction.BuildingInteraction)
                ? 20f : 12f;
            if (!pilot.TryRun(action, target, building, slot, timeout))
            {
                LastFailure = "Pilot rejected " + action;
                Finish();
                return false;
            }
            awaiting = true;
            step = next;
            return true;
        }

        private void Fail(string reason)
        {
            LastFailure = reason;
            if (plan.Slot >= 0)
                cardReady[plan.Slot] = clock + 7f * ++cardFailures[plan.Slot];
            if (plan.Tower) rejectedTowers[plan.Tower] = clock + 7f;
            Goal = EnemyAiGoal.Recover;
            if (pilot.Carrying) Command(AiPilotAction.CancelCarry, Step.Recovered);
            else if (pilot.BuildingDocked) Command(AiPilotAction.Undock, Step.Recovered);
            else Finish();
        }

        private void Finish()
        {
            step = Step.Decide;
            Goal = EnemyAiGoal.Idle;
            nextDecision = clock + profile.DecisionInterval;
        }
    }
}
