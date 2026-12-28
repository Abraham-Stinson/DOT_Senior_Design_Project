#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using PirateGame.Gameplay;
using PirateGame.Gameplay.AI;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Economy;
using PirateGame.Gameplay.Territory;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace PirateGame.UI.Tests
{
    public partial class OfflineMatchIntegrationTests
    {
        [UnityTest]
        public IEnumerator PreviousCampaignChaptersKeepTheirAiProfileAndHand([Values(1, 2)] int level)
        {
            var context = new BattleLaunchContext(BattleMode.Campaign, level, level - 1,
                BattleCards.Starters, BattleCards.Starters, mapId: BattleLaunchContext.CampaignScene(level));
            ui.launch.LaunchOffline(context);
            EnemyAiBrain brain = null;
            yield return Until(() => ui.launch.IsActive && (brain = Object.FindFirstObjectByType<EnemyAiBrain>()),
                "Campaign AI is active");

            Assert.AreEqual(level - 1, brain.Difficulty);
            Assert.That(brain.DecisionInterval, Is.EqualTo(level == 1 ? 1.45f : .9f));
            Assert.AreEqual(level == 1 ? -1 : BattleCards.Shield, BattleCards.Card(context.RedLoadout, 3));
            var placement = Placement(TerritoryOwner.Red);
            Assert.AreEqual(level == 2, placement.GetSlot(3)?.prefab != null);
        }

        [UnityTest, Timeout(140000)] public IEnumerator EnemyAiSkirmishUsesRealEconomyAndCannons()
        {
            yield return StartEnemySkirmish(1);
            var brain = Object.FindFirstObjectByType<EnemyAiBrain>();
            var match = Object.FindFirstObjectByType<BattleMatch>();
            var pilot = brain.GetComponent<AiPilotDriver>();
            Assert.AreEqual(1, brain.Difficulty);
            int initial = Economy.GetGold(TerritoryOwner.Red);
            bool genuineSpend = false;
            bool minePaid = false;
            void OnMine(TerritoryOwner owner, int _, Vector3 __) => minePaid |= owner == TerritoryOwner.Red;
            Economy.MinePaid += OnMine;
            float nextLog = 10;
            Time.timeScale = 4f;
            try
            {
                while (!ui.launch.Result.HasValue && match.ActiveGameplaySeconds < 250)
                {
                    genuineSpend |= Economy.GetGold(TerritoryOwner.Red) < initial;
                    if (match.ActiveGameplaySeconds > nextLog)
                    {
                        Debug.Log($"[AI QA] {nextLog} {brain.Goal}/{brain.CurrentStep} {brain.ObservedGold}g built={brain.BuildingsPlaced}" +
                            $" fired={brain.CannonShots} upgrade={brain.Upgrades} {pilot.Action}/{pilot.State} {pilot.Target} {brain.LastFailure}");
                        nextLog += 10;
                    }
                    yield return null;
                }
            }
            finally
            {
                Time.timeScale = 1;
                if (Economy) Economy.MinePaid -= OnMine;
            }
            Assert.IsTrue(genuineSpend, "Authority spent real gold");
            Assert.That(brain.BuildingsPlaced, Is.GreaterThanOrEqualTo(3), brain.LastFailure);
            Assert.Positive(brain.CannonShots, brain.LastFailure);
            Assert.IsTrue(minePaid, "A placed mine paid the real enemy economy");
            Assert.Less(match.PlayerHeadquarters.CurrentHealth, match.PlayerHeadquarters.MaxHealth, "A real shot reached the enemy HQ");
            Assert.IsTrue(ui.launch.Result.HasValue, "AI shells produced a real Skirmish result");
            yield return Until(() => ui.SkirmishResult && ui.SkirmishResult.InputReady &&
                Read<bool>(ui.SkirmishResult, "keysReleased"), "Skirmish result revealed and confirmation released");
            yield return KeyPress(Key.Space, Key.Enter);
            yield return Until(() => !brain && ui.launch.IntroductionPending && ui.launch.IsSceneReady &&
                Object.FindFirstObjectByType<EnemyAiBrain>(), "Rematch has a fresh enemy");
            var restarted = Object.FindFirstObjectByType<EnemyAiBrain>();
            Assert.AreEqual(1, restarted.Difficulty);
            Assert.Zero(restarted.CannonShots);
            Assert.IsFalse(restarted.GetComponent<AiPilotDriver>().CanAct);
        }

        [UnityTest, Timeout(220000)] public IEnumerator EnemyAiCampaignPlaysAfterRealTutorial()
        {
            EnemyAiBrain.TestSeed = 137;
            try { yield return RunCampaignTutorialArrowKeys(); }
            finally { EnemyAiBrain.TestSeed = null; }
            var brain = Object.FindFirstObjectByType<EnemyAiBrain>();
            var match = Object.FindFirstObjectByType<BattleMatch>();
            Assert.AreEqual(0, brain.Difficulty);
            Assert.Zero(brain.BuildingsPlaced);
            Assert.Zero(brain.CannonShots);
            bool minePaid = false;
            void OnMine(TerritoryOwner owner, int _, Vector3 __) => minePaid |= owner == TerritoryOwner.Red;
            Economy.MinePaid += OnMine;
            Time.timeScale = 4;
            try
            {
                yield return Until(() => ui.launch.Result.HasValue || match.ActiveGameplaySeconds > 320,
                    "Campaign AI reaches a real match result", 130);
            }
            finally
            {
                Time.timeScale = 1;
                if (Economy) Economy.MinePaid -= OnMine;
            }
            Debug.Log($"[AI QA Campaign] placed {brain.BuildingsPlaced}, cannon shots {brain.CannonShots}, " +
                $"upgrades {brain.Upgrades}, mine paid {minePaid}, HP {match.PlayerHeadquarters.CurrentHealth}, {brain.LastFailure}");
            Assert.Positive(brain.BuildingsPlaced, brain.LastFailure);
            Assert.Positive(brain.CannonShots, brain.LastFailure);
            Assert.IsTrue(minePaid, "Enemy's placed mine paid gold");
            Assert.IsTrue(ui.launch.Result.HasValue, "HQ destruction produced the real Campaign result");
            if (ui.launch.Result.Value.Won) yield return SkipCampaignVictoryDialogue();
            yield return Until(() => ui.CampaignResult && ui.CampaignResult.InputReady, "Campaign result revealed");
        }

        [UnityTest] public IEnumerator EnemyAiCampaignSkipAndPauseRespectTheMatchGate()
        {
            Read<CampaignPreviewProgress>(ui, "progress").CompleteTutorial(1);
            Click("campaign");
            Click("fight");
            yield return ReachTutorialObjective();
            yield return Until(() => Object.FindFirstObjectByType<TutorialReplayChoice>(), "Tutorial replay choice");
            var brain = Object.FindFirstObjectByType<EnemyAiBrain>();
            var pilot = brain.GetComponent<AiPilotDriver>();
            Assert.IsFalse(pilot.CanAct);
            Assert.AreEqual(EnemyAiGoal.Idle, brain.Goal);
            yield return ContinuePastObjective(Key.Enter);
            yield return Until(() => pilot.CanAct && brain.Goal != EnemyAiGoal.Idle, "Skip directly enables the enemy");
            yield return KeyPress(Key.Escape);
            yield return Until(() => Time.timeScale == 0, "Pause");
            var goal = brain.Goal;
            var actionStep = brain.CurrentStep;
            int gold = Economy.GetGold(TerritoryOwner.Red);
            float elapsed = pilot.Elapsed;
            yield return new WaitForSecondsRealtime(.35f);
            Assert.AreEqual(goal, brain.Goal);
            Assert.AreEqual(actionStep, brain.CurrentStep);
            Assert.AreEqual(gold, Economy.GetGold(TerritoryOwner.Red));
            Assert.AreEqual(elapsed, pilot.Elapsed);
            Assert.IsFalse(pilot.CanAct);
            yield return KeyPress(Key.Escape);
            yield return Until(() => pilot.CanAct, "Resume");
        }

        [UnityTest, Timeout(200000)] public IEnumerator EnemyAiEasyAndHardUseTheirSelectedProfiles()
        {
            foreach (int difficulty in new[] { 0, 2 })
            {
                yield return StartEnemySkirmish(difficulty);
                var brain = Object.FindFirstObjectByType<EnemyAiBrain>();
                var match = Object.FindFirstObjectByType<BattleMatch>();
                Assert.AreEqual(difficulty, brain.Difficulty);
                Assert.That(brain.DecisionInterval, Is.EqualTo(difficulty == 0 ? 1.45f : .55f));
                Time.timeScale = 4;
                try
                {
                    yield return Until(() => brain.BuildingsPlaced >= 2 && brain.CannonShots > 0 ||
                        match.ActiveGameplaySeconds > 200, "Profile purchases, builds and fires", 85);
                }
                finally { Time.timeScale = 1; }
                Assert.That(brain.BuildingsPlaced, Is.GreaterThanOrEqualTo(2), brain.LastFailure);
                Assert.Positive(brain.CannonShots, brain.LastFailure);
                ui.launch.Leave();
                yield return Until(() => !ui.launch.Busy && ui.Current == Page.MainMenu, "Exit Competitive match");
            }
        }

        [UnityTest, Timeout(150000)] public IEnumerator EnemyAiDeploysAndUpgradesUsingAValidShieldLoadout()
        {
            bool oldUnlock = BattleCards.EditorUnlockEnabled;
            BattleCards.EditorUnlockEnabled = true;
            EnemyAiBrain.TestSeed = 139;
            try
            {
                ushort hand = (ushort)(BattleCards.Starters | BattleCards.EncodeSlot(BattleCards.Shield, 3, true));
                ui.launch.LaunchOffline(new BattleLaunchContext(BattleMode.BattleVsAI, 0, 2, BattleCards.Starters, hand,
                    mapId: BattleLaunchContext.DefaultMap), playSkirmishIntroduction: false);
                yield return Until(() => ui.launch.IsActive && Object.FindFirstObjectByType<EnemyAiBrain>(), "Controlled valid shield match");
            }
            finally
            {
                EnemyAiBrain.TestSeed = null;
                BattleCards.EditorUnlockEnabled = oldUnlock;
            }
            var brain = Object.FindFirstObjectByType<EnemyAiBrain>();
            var match = Object.FindFirstObjectByType<BattleMatch>();
            // Set the threat stimulus through combat health; the AI must still buy, build and operate its own shield.
            Assert.IsTrue(Ship(TerritoryOwner.Red).ApplyDamage(18));
            Time.timeScale = 4;
            try
            {
                yield return Until(() => brain.ShieldActivations > 0 && brain.Upgrades > 0 ||
                    match.ActiveGameplaySeconds > 260 || ui.launch.Result.HasValue, "AI activates a shield and pays for an upgrade", 115);
            }
            finally { Time.timeScale = 1; }
            Debug.Log($"[AI QA Defense] placed {brain.BuildingsPlaced}, shields {brain.ShieldActivations}, " +
                $"upgrades {brain.Upgrades}, {brain.LastFailure}");
            Assert.Positive(brain.ShieldActivations, brain.LastFailure);
            Assert.Positive(brain.Upgrades, brain.LastFailure);
        }

        private IEnumerator StartEnemySkirmish(int difficulty)
        {
            Click("skirmish");
            Click(Command.AI);
            Click("continue");
            for (int i = 0; i < difficulty; i++) yield return KeyPress(Key.LeftShift);
            EnemyAiBrain.TestSeed = 137 + difficulty;
            try
            {
                yield return KeyPress(Key.Space);
                yield return KeyPress(Key.Space);
                yield return Until(() => ui.launch.IntroductionPending && ui.launch.IsSceneReady, "Competitive Versus");
            }
            finally { EnemyAiBrain.TestSeed = null; }
            var brain = Object.FindFirstObjectByType<EnemyAiBrain>();
            Assert.IsNotNull(brain);
            Assert.IsFalse(brain.GetComponent<AiPilotDriver>().CanAct);
            Assert.Zero(brain.BuildingsPlaced);
            yield return Until(() => brain.GetComponent<AiPilotDriver>().CanAct, "Active Competitive match");
        }
    }
}
#endif
