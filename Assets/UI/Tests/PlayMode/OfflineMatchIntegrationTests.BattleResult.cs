#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using PirateGame.Gameplay;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Terrain;
using PirateGame.Gameplay.Territory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace PirateGame.UI.Tests
{
    public partial class OfflineMatchIntegrationTests
    {
        [UnityTest] public IEnumerator StormbreakerFinaleAcceptsFirstFreshConfirm(
            [Values(Key.Enter, Key.Space)] Key confirm)
        {
            yield return WinCampaignChapterForFinalQa(3);
            var intro = Object.FindFirstObjectByType<CampaignIntroduction>();
            for (int i = 0; i < ui.catalog.stages[2].victoryDialogue.Length; i++)
            {
                intro.RevealLine();
                if (i + 1 < ui.catalog.stages[2].victoryDialogue.Length)
                    yield return KeyPress(confirm);
            }

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(confirm));
            if (confirm == Key.Enter)
            {
                yield return Until(() => intro.CurrentPhase == CampaignIntroduction.Phase.FinaleHold,
                    "Last dialogue confirm starts the finale hold");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            }
            yield return Until(() => intro.CurrentPhase == CampaignIntroduction.Phase.Finale,
                "Finale becomes visible without using the last dialogue confirm");
            Assert.IsFalse(ui.CampaignResult);
            if (confirm == Key.Space)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                yield return null;
            }
            yield return KeyPress(confirm);
            yield return Until(() => ui.CampaignResult && ui.Current == Page.Victory,
                "First fresh confirm opens Victory");
            Assert.IsFalse(GameObject.Find("Campaign Card Reward"));
        }

        [UnityTest] public IEnumerator BrokenPassageStillShowsItsFirstWinRewardAfterDialogue()
        {
            yield return WinCampaignChapterForFinalQa(2);
            Assert.AreEqual(3, ui.UnlockedLevel);
            Assert.IsFalse(GameObject.Find("Campaign Card Reward"));
            yield return KeyPress(Key.RightShift);
            yield return Until(() => GameObject.Find("Campaign Card Reward"), "Shield Tower reward after dialogue");
            yield return KeyPress(Key.Enter);
            yield return Until(() => ui.CampaignResult && ui.Current == Page.Victory, "Victory follows the card reward");
        }

        private IEnumerator WinCampaignChapterForFinalQa(int chapter)
        {
            var progress = Read<CampaignPreviewProgress>(ui, "progress");
            for (int level = 1; level < chapter; level++) Assert.IsTrue(progress.RecordPreviewWin(level));
            Click("campaign");
            var map = ui.View.GetComponent<CampaignMapScreen>();
            Read<CampaignRouteMotion>(map, "motion").MoveToEntryDistance(
                map.Geometry.Levels[chapter - 1].arc_distance_px, 360f);
            map.StepNavigation(Vector2.zero, .1f);
            yield return Until(() => map.CanFight, "Chapter Fight is available");
            yield return KeyPress(Key.Enter);
            yield return ReachTutorialObjective();
            yield return ContinuePastObjective(Key.Enter);
            Assert.AreEqual(chapter, ui.launch.Context.CampaignLevelId);
            var match = Object.FindFirstObjectByType<BattleMatch>();
            Assert.IsTrue(match.EnemyHeadquarters.ApplyDamage(match.EnemyHeadquarters.CurrentHealth));
            yield return Until(() => ui.Current == Page.Dialogue && ui.launch.Result.HasValue, "Post-battle dialogue");
            Assert.IsTrue(progress.IsCompleted(chapter));
        }

        [UnityTest] public IEnumerator CampaignBattleResultUsesSnapshotAndReplaysCleanly()
        {
            Read<CampaignPreviewProgress>(ui, "progress").CompleteTutorial(1);
            yield return Launch(BattleMode.Campaign);
            var scene = SceneManager.GetActiveScene();
            var launch = ui.launch;
            var match = Object.FindFirstObjectByType<BattleMatch>();
            var progress = Read<CampaignPreviewProgress>(ui, "progress");
            var intact = TerrainState();
            yield return CampaignBalloon(TerritoryOwner.Blue, new Vector2(-7, -2));
            Economy.AddGold(TerritoryOwner.Blue, 40);
            yield return CampaignBalloon(TerritoryOwner.Blue, new Vector2(-5, -1));
            yield return BuyAndPlace(TerritoryOwner.Blue, Key.Digit3, 45, nodes => NearX(nodes, -6));
            var tower = CannonTower.ActiveTowers.Single();
            yield return Until(() => tower.GetComponent<BuildingConstruction>().Completed, "Build a cannon before the result");
            var terrain = tower.GetComponent<BuildingSupport>().SourceTerrain;
            yield return ShootGroundAt(tower, terrain, Resource(1).Position + Vector2.right * .06f, 3, .09f);
            Assert.Greater(terrain.Topology.Revision, 1);
            Assert.IsNotEmpty(BuildingFootprint.ActiveBuildings);
            var camera = Camera.main;
            var oldEffects = camera.transform.Find("Battle VFX");
            Assert.IsNotNull(oldEffects);
            var cameraPosition = camera.transform.position;
            var viewport = camera.rect;
            float cameraSize = camera.orthographicSize;
            Assert.IsTrue(match.PlayerHeadquarters.ApplyDamage(19));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space, Key.Enter));
            Assert.IsTrue(match.EnemyHeadquarters.ApplyDamage(match.EnemyHeadquarters.CurrentHealth));
            yield return SkipCampaignVictoryDialogue();
            yield return Until(() => ui.CampaignResult, "Victory automatically opens the accepted Campaign result overlay");

            var victory = ui.CampaignResult;
            var result = launch.Result.Value;
            Assert.AreEqual(Page.Victory, ui.Current);
            Assert.IsFalse(ui.View.gameObject.activeInHierarchy, "Legacy result screen is hidden");
            Assert.AreEqual(CampaignChallenge.Victory | CampaignChallenge.Speed, result.EarnedChallenges);
            Assert.That(result.CampaignMetrics.Value.ActiveSeconds, Is.GreaterThan(0d));
            Assert.AreEqual(11, result.CampaignMetrics.Value.ShipHealth);
            Assert.AreEqual(30, result.CampaignMetrics.Value.ShipMaxHealth);
            Assert.AreEqual(TerritoryOwner.Blue, result.LocalTeam);
            Assert.AreEqual(1, result.CampaignLevel);
            Assert.IsTrue(progress.IsCompleted(1), "Progress is awarded before animations complete");
            Assert.AreEqual(result.EarnedChallenges, progress.ChallengesFor(1));
            Assert.IsFalse(victory.InputReady);
            Assert.IsFalse(victory.ReplayButton.IsInteractable());
            Assert.AreEqual(0f, victory.transform.Find("BackgroundDimmer").GetComponent<Image>().color.a);

            int gold = Economy.GetGold(TerritoryOwner.Blue);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.IsFalse(GameObject.Find("Wallet") || GameObject.Find("LiveChallengeTracker") ||
                GameObject.Find("Ship shop") || GameObject.Find("Interaction") || GameObject.Find("CombatHealthBar"));
            Assert.AreEqual(gold, Economy.GetGold(TerritoryOwner.Blue));
            Assert.AreEqual(result.CampaignMetrics.Value.ActiveSeconds, match.ActiveGameplaySeconds);
            Assert.IsFalse(match.PlayerHeadquarters.ApplyDamage(1));
            Assert.AreEqual(cameraPosition, camera.transform.position);
            Assert.AreEqual(viewport, camera.rect);
            Assert.AreEqual(cameraSize, camera.orthographicSize);

            var stars = victory.transform.Find("ResultContent/StarGroup");
            Time.timeScale = 0f;
            yield return Until(() => stars.GetComponent<CanvasGroup>().alpha is > 0f and < 1f, "Empty stars fade in before awards");
            AssertResultStars(victory, false, false, false);
            yield return Until(() => stars.GetChild(0).GetComponent<Image>().sprite.name == "Campaign_Badge_Earned", "Victory star animates first");
            AssertResultStars(victory, true, false, false);
            yield return Until(() => victory.InputReady, "The button fade unlocks keyboard navigation");
            Time.timeScale = 1f;
            Assert.AreEqual(victory.ReplayButton.gameObject, EventSystem.current.currentSelectedGameObject);
            AssertResultStars(victory, true, true, false);
            Assert.AreEqual("37% HP  |  Missed", ResultStat(victory, "Survival"));
            Assert.AreEqual(ResultTime(result) + "  |  Earned", ResultStat(victory, "Speed"));
            yield return new WaitForSecondsRealtime(.2f);
            Assert.IsTrue(scene.isLoaded && launch.Result.HasValue, "Held confirm does not replay the match");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;

            yield return KeyPress(Key.Escape);
            Assert.IsTrue(launch.Result.HasValue && ui.CampaignResult == victory);
            Assert.IsFalse(GameObject.Find("PauseMenu"));
            yield return KeyPress(Key.S);
            Assert.AreEqual(victory.ReturnToCampaignButton.gameObject, EventSystem.current.currentSelectedGameObject);
            yield return KeyPress(Key.DownArrow);
            Assert.AreEqual(victory.MainMenuButton.gameObject, EventSystem.current.currentSelectedGameObject);
            yield return KeyPress(Key.W);
            yield return KeyPress(Key.UpArrow);
            Assert.AreEqual(victory.ReplayButton.gameObject, EventSystem.current.currentSelectedGameObject);

            yield return KeyPress(Key.Space, Key.Enter);
            yield return Until(() => !scene.isLoaded && launch.IntroductionPending &&
                Object.FindFirstObjectByType<CampaignIntroduction>(), "Replay starts the original introduction once");
            Assert.IsFalse(oldEffects, "Replay unloads the previous particle pool");
            Assert.Zero(Camera.main.transform.Find("Battle VFX").childCount, "Replay starts without old particles");
            Assert.IsFalse(ui.CampaignResult);
            Assert.IsFalse(launch.Result.HasValue);
            Assert.AreEqual(BattleCards.Starters, launch.Context.BlueLoadout);
            Assert.AreEqual(1f, Time.timeScale);
            match = Object.FindFirstObjectByType<BattleMatch>();
            Assert.AreEqual(0d, match.ActiveGameplaySeconds);
            Assert.AreEqual(100, Economy.GetGold(TerritoryOwner.Blue));
            Assert.AreEqual(30, match.PlayerHeadquarters.CurrentHealth);
            Assert.AreEqual(30, match.EnemyHeadquarters.CurrentHealth);
            Assert.IsEmpty(BuildingFootprint.ActiveBuildings);
            CollectionAssert.AreEqual(intact, TerrainState());
            Assert.AreEqual(result.EarnedChallenges, progress.ChallengesFor(1));
            yield return Until(() => ui.Current == Page.Dialogue, "Replay reaches dialogue");
            yield return KeyPress(Key.LeftShift);
            yield return ContinuePastObjective(Key.Enter);

            // Advance the existing fixed-step counter without waiting five minutes.
            typeof(BattleMatch).GetField("activeGameplaySeconds", Private).SetValue(match, 301m);
            Assert.IsTrue(match.PlayerHeadquarters.ApplyDamage(19));
            Assert.IsTrue(match.EnemyHeadquarters.ApplyDamage(match.EnemyHeadquarters.CurrentHealth));
            yield return SkipCampaignVictoryDialogue();
            yield return Until(() => ui.CampaignResult && ui.CampaignResult.InputReady, "Second real victory presents the new attempt");
            AssertResultStars(ui.CampaignResult, true, false, false);
            Assert.AreEqual(CampaignChallenge.Victory, launch.Result.Value.EarnedChallenges);
            Assert.AreEqual(result.EarnedChallenges, progress.ChallengesFor(1));
            yield return KeyPress(Key.DownArrow);
            yield return KeyPress(Key.Enter);
            yield return Until(() => !launch.Busy && ui.Current == Page.Campaign, "Return to Campaign goes directly to the map");
            var counter = ui.View.transform.Find("ScreenOverlay/CampaignProgress/Counter").GetComponent<TMP_Text>();
            Assert.AreEqual("1 / 10", counter.text);
            Assert.AreEqual(1, ui.SelectedLevel);
        }

        [UnityTest] public IEnumerator CampaignBattleResultDefeatReturnsToMainMenu()
        {
            Read<CampaignPreviewProgress>(ui, "progress").CompleteTutorial(1);
            yield return Launch(BattleMode.Campaign);
            yield return CampaignBalloon(TerritoryOwner.Blue, new Vector2(-7, -2));
            var match = Object.FindFirstObjectByType<BattleMatch>();
            Assert.IsTrue(match.PlayerHeadquarters.ApplyDamage(match.PlayerHeadquarters.CurrentHealth));
            yield return Until(() => ui.CampaignResult && ui.CampaignResult.InputReady, "Defeat appears after a real HQ loss");
            var result = ui.launch.Result.Value;
            var defeat = ui.CampaignResult;
            Assert.AreEqual(Page.Defeat, ui.Current);
            Assert.IsFalse(ui.View.gameObject.activeInHierarchy);
            Assert.AreEqual(CampaignChallenge.None, result.EarnedChallenges);
            Assert.AreEqual(0, result.CampaignMetrics.Value.ShipHealth);
            AssertResultStars(defeat, false, false, false);
            Assert.AreEqual("Failed", ResultStat(defeat, "Victory"));
            Assert.AreEqual("0% HP  |  Missed", ResultStat(defeat, "Survival"));
            Assert.AreEqual(ResultTime(result) + "  |  Missed", ResultStat(defeat, "Speed"));
            Assert.AreEqual(CampaignChallenge.None, Read<CampaignPreviewProgress>(ui, "progress").ChallengesFor(1));
            Assert.IsFalse(Read<CampaignPreviewProgress>(ui, "progress").IsCompleted(1));

            yield return KeyPress(Key.S);
            yield return KeyPress(Key.DownArrow);
            yield return KeyPress(Key.Space);
            yield return Until(() => !ui.launch.Busy && ui.Current == Page.MainMenu, "Main Menu returns without resuming battle");
            Assert.IsFalse(ui.CampaignResult);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest] public IEnumerator CompetitiveBattleResultDrawUsesSharedOverlay()
        {
            yield return OpenCompetitive();
            Assert.IsTrue(Ship(TerritoryOwner.Red).ApplyDamage(30));
            Assert.IsTrue(Ship(TerritoryOwner.Blue).ApplyDamage(30));
            yield return Until(() => ui.launch.Result.HasValue, "Competitive draw is resolved by the authoritative match");
            Assert.AreEqual(MatchWinner.Draw, ui.launch.Result.Value.Winner);
            Assert.IsFalse(ui.CampaignResult);
            Assert.IsFalse(ui.View.gameObject.activeInHierarchy);
            Assert.AreEqual("DRAW", ui.SkirmishResult.transform.Find("ResultContent/ResultTitle").GetComponent<TMP_Text>().text);
            yield return Until(() => ui.SkirmishResult.InputReady,"Shared draw menu animates");
            yield return null;
            yield return null;
            yield return KeyPress(Key.S);
            yield return KeyPress(Key.Space);
            yield return Until(() => !ui.launch.Busy && ui.Current == Page.Skirmish, "Competitive result returns to Skirmish");
        }

        private static string ResultStat(BattleResultOverlay overlay, string challenge) =>
            overlay.transform.Find($"ResultContent/ChallengeResultsPanel/{challenge}Row/Value").GetComponent<TMP_Text>().text;

        private static string ResultTime(BattleMatchResult result)
        {
            int seconds = (int)result.CampaignMetrics.Value.ActiveSeconds;
            return $"{seconds / 60:00}:{seconds % 60:00}";
        }

        private static void AssertResultStars(BattleResultOverlay overlay, params bool[] expected)
        {
            var stars = overlay.transform.Find("ResultContent/StarGroup").GetComponentsInChildren<Image>();
            CollectionAssert.AreEqual(expected, stars.Select(star => star.sprite.name == "Campaign_Badge_Earned"));
        }
    }
}
#endif
