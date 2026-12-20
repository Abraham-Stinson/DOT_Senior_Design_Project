using System;
using System.Collections.Generic;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Combat;
using PirateGame.Gameplay.Economy;
using PirateGame.Gameplay.Territory;
using PirateGame.Gameplay.Terrain;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PirateGame.Gameplay
{
    public enum MatchWinner { Blue, Red, Draw }

    public readonly struct SkirmishMatchMetrics
    {
        public readonly double ActiveSeconds;
        public readonly float BlueHealth, BlueMaximum, RedHealth, RedMaximum;

        public SkirmishMatchMetrics(double activeSeconds, float blueHealth, float blueMaximum, float redHealth, float redMaximum) =>
            (ActiveSeconds, BlueHealth, BlueMaximum, RedHealth, RedMaximum) =
            (activeSeconds, blueHealth, blueMaximum, redHealth, redMaximum);
    }

    public readonly struct BattleMatchResult
    {
        public MatchWinner Winner { get; }
        public BattleMode Mode { get; }
        public int CampaignLevel { get; }
        public TerritoryOwner LocalTeam { get; }
        public bool CampaignRewardEligible { get; }
        public CampaignMatchMetrics? CampaignMetrics { get; }
        public CampaignChallenge? EarnedChallenges { get; }
        public SkirmishMatchMetrics? SkirmishMetrics { get; }

        public BattleMatchResult(MatchWinner winner, BattleMode mode, TerritoryOwner localTeam,
            int campaignLevel, bool campaignRewardEligible, CampaignMatchMetrics? campaignMetrics = null,
            CampaignChallengeRules campaignRules = null, SkirmishMatchMetrics? skirmishMetrics = null)
        {
            Winner = winner;
            Mode = mode;
            LocalTeam = localTeam;
            CampaignLevel = campaignLevel;
            CampaignRewardEligible = campaignRewardEligible;
            CampaignMetrics = campaignMetrics;
            SkirmishMetrics = skirmishMetrics;
            EarnedChallenges = null;
            EarnedChallenges = campaignRules?.Evaluate(this);
        }

        public bool Won => (Winner == MatchWinner.Blue && LocalTeam == TerritoryOwner.Blue) ||
                           (Winner == MatchWinner.Red && LocalTeam == TerritoryOwner.Red);
    }

    // Resolve damage from the preceding fixed step before the next simulation step.
    // The late fallback resolves the last fixed step or health changes made outside physics.
    [DefaultExecutionOrder(-10000)]
    public sealed class BattleMatch : MonoBehaviour
    {
        static readonly HashSet<int> stoppedScenes = new();

        CombatHealth blueShip, redShip;
        BattleLaunchService launch;
        BattleMode mode;
        bool pending, debugUsed, standalone;
        internal bool IsPrototype => standalone;
        public BattleMatchResult? Result { get; private set; }
        public CombatHealth PlayerHeadquarters => launch?.Context?.LocalTeam == TerritoryOwner.Red ? redShip : blueShip;
        public CombatHealth EnemyHeadquarters => launch?.Context?.LocalTeam == TerritoryOwner.Red ? blueShip : redShip;
        public double? GameplayStartedAt { get; private set; }
        private decimal activeGameplaySeconds;
        private decimal? speedStart = 0m;
        private bool freeCombat;
        public double ActiveGameplaySeconds => (double)activeGameplaySeconds;
        internal bool Ending => pending || Result.HasValue;
        public double? SpeedChallengeSeconds => mode == BattleMode.Campaign && GameplayStartedAt.HasValue && speedStart is { } start
            ? (double)(activeGameplaySeconds - start) : null;
        public bool EnemyAiAllowed => mode == BattleMode.Campaign && freeCombat && !pending && !Result.HasValue &&
            BattleSessionBootstrap.CanSimulateGameplay(gameObject.scene);
        public CampaignMatchMetrics? CampaignMetrics => mode == BattleMode.Campaign && GameplayStartedAt is { } start && PlayerHeadquarters
            ? new CampaignMatchMetrics(start, ActiveGameplaySeconds, PlayerHeadquarters.CurrentHealth, PlayerHeadquarters.MaxHealth, SpeedChallengeSeconds)
            : null;
        public event Action<BattleMatchResult> Finished;

        internal static bool IsStopped(Scene scene) => stoppedScenes.Contains(scene.handle);

        internal void Bind(BattleMode mode, BattleLaunchService launch)
        {
            this.mode = mode;
            this.launch = launch;
            standalone = !launch && Application.isEditor && SceneManager.sceneCount == 1;
            debugUsed = GameplayDebugTools.Enabled;
        }

        void Start()
        {
            if (mode == BattleMode.OnlinePvP)
            {
                if (!launch || !launch.network.Session.IsServer) return;
            }
            else if (!launch && !standalone) return;
            foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var target in root.GetComponentsInChildren<CombatTarget>())
            {
                if (!target.IsShip || !target.TryGetComponent<CombatHealth>(out var health)) continue;
                if (health.Owner == TerritoryOwner.Blue) blueShip = health;
                else if (health.Owner == TerritoryOwner.Red) redShip = health;
            }
            if (!blueShip || !redShip) return;
            blueShip.Died += ShipDied;
            redShip.Died += ShipDied;
            pending = blueShip.IsDead || redShip.IsDead;
        }

        void ShipDied(CombatHealth _) => pending = true;
        internal void MarkGameplayStarted() => GameplayStartedAt ??= Time.timeAsDouble;

        internal void BeginCampaignPlay(bool tutorial)
        {
            MarkGameplayStarted();
            speedStart = tutorial ? null : activeGameplaySeconds;
            freeCombat = !tutorial;
        }

        public bool EnterFreeCombat()
        {
            if (freeCombat || pending || Result.HasValue || !BattleSessionBootstrap.CanSimulateGameplay(gameObject.scene)) return false;
            speedStart = activeGameplaySeconds;
            freeCombat = true;
            return true;
        }

        void FixedUpdate()
        {
            if (mode != BattleMode.OnlinePvP && !Result.HasValue && !pending &&
                BattleSessionBootstrap.CanSimulateGameplay(gameObject.scene))
            {
                MarkGameplayStarted();
                // Sum fixed simulation steps so scene loading, introductions and pauses add no time.
                activeGameplaySeconds += (decimal)Time.fixedDeltaTime;
            }
            Resolve();
        }
        void Update() => Resolve();
        void LateUpdate() => Resolve();

        void Resolve()
        {
            if (Result.HasValue) return;
            debugUsed |= GameplayDebugTools.Enabled;
            if (!pending || !blueShip || !redShip || (launch && !launch.IsAuthority)) return;
            pending = false;
            if (!blueShip.IsDead && !redShip.IsDead) return;

            MatchWinner winner = blueShip.IsDead
                ? redShip.IsDead ? MatchWinner.Draw : MatchWinner.Red
                : MatchWinner.Blue;
            int level = launch ? launch.Context.CampaignLevelId : 0;
            var result = new BattleMatchResult(winner, mode, launch ? launch.Context.LocalTeam : TerritoryOwner.Blue, level,
                launch && mode == BattleMode.Campaign && !debugUsed && !launch.Context.DevelopmentCards, CampaignMetrics,
                launch ? launch.Context.CampaignChallenges : null,
                mode is BattleMode.LocalPvP or BattleMode.BattleVsAI
                    ? new SkirmishMatchMetrics(ActiveGameplaySeconds,blueShip.CurrentHealth,blueShip.MaxHealth,
                        redShip.CurrentHealth,redShip.MaxHealth)
                    : null);
            Result = result;
            stoppedScenes.Add(gameObject.scene.handle);
            UnsubscribeShips();
            StopSimulation();
            if (launch)
            {
                if (mode == BattleMode.OnlinePvP) BattleSessionBootstrap.OnlineFor(gameObject.scene)?.SendResult(winner);
                launch.PublishResult(result);
            }
            else if (standalone) BattleLaunchService.OpenPrototypeResults();
            Finished?.Invoke(result);
        }

        internal void PresentOnlineResult(MatchWinner winner)
        {
            if (mode != BattleMode.OnlinePvP || !launch || Result.HasValue) return;
            Result = new BattleMatchResult(winner, mode, launch.Context.LocalTeam, 0, false);
            stoppedScenes.Add(gameObject.scene.handle);
            StopSimulation();
            launch.AcceptOnlineResult(winner);
            Finished?.Invoke(Result.Value);
        }

        void StopSimulation()
        {
            var roots = gameObject.scene.GetRootGameObjects();
            // Undock first: its normal cleanup restores the control scripts.
            Stop<ZeppelinTowerController>(roots);
            Stop<ZeppelinLocalInput>(roots);
            foreach (var root in roots)
            {
                foreach (var motor in root.GetComponentsInChildren<ZeppelinMotor>())
                {
                    motor.SetMovementEnabled(false);
                    if (!motor.TryGetComponent<Rigidbody2D>(out var body)) continue;
                    body.linearVelocity = Vector2.zero;
                    body.angularVelocity = 0f;
                }
                foreach (var placement in root.GetComponentsInChildren<BuildingPlacementController>())
                    placement.EndMatch();
                foreach (var placement in root.GetComponentsInChildren<BalloonPlacementController>())
                    placement.EndMatch();
                foreach (var shell in root.GetComponentsInChildren<CannonProjectile>())
                {
                    shell.gameObject.SetActive(false);
                    Destroy(shell.gameObject);
                }
            }
            Stop<CannonTower>(roots);
            Stop<ShieldTower>(roots);
            Stop<BuildingSupport>(roots);
            Stop<GoldEconomy>(roots);
        }

        static void Stop<T>(GameObject[] roots) where T : Behaviour
        {
            foreach (var root in roots)
            foreach (var actor in root.GetComponentsInChildren<T>())
                actor.enabled = false;
        }

        void UnsubscribeShips()
        {
            if (blueShip) blueShip.Died -= ShipDied;
            if (redShip) redShip.Died -= ShipDied;
        }

        void OnDestroy()
        {
            UnsubscribeShips();
            if (Result.HasValue) stoppedScenes.Remove(gameObject.scene.handle);
        }
    }
}
