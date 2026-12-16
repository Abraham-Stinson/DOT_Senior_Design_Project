#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using PirateGame.Gameplay;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Territory;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PirateGame.UI.Tests
{
    public partial class OfflineMatchIntegrationTests
    {
        const TerritoryOwner TutorialsBlue = TerritoryOwner.Blue;

        [UnityTest] public IEnumerator CampaignTutorialRuntimeRouteAndReplay()
        {
            Click("campaign"); Click("fight");
            yield return ReachTutorialObjective();
            Assert.IsFalse(Object.FindFirstObjectByType<TutorialReplayChoice>());
            yield return ContinuePastObjective(Key.Enter);
            var match=Object.FindFirstObjectByType<BattleMatch>();
            var progress=Read<CampaignPreviewProgress>(ui,"progress");
            var scene=SceneManager.GetActiveScene();
            Assert.IsNull(match.SpeedChallengeSeconds);
            Assert.IsFalse(match.EnemyAiAllowed);
            yield return TutorialText("Move your Air Tender.");
            yield return new WaitForSecondsRealtime(.12f);
            var tracker=GameObject.Find("LiveChallengeTracker").transform.Find("ChallengeRows/SpeedRow/LiveValue").GetComponent<TMP_Text>();
            StringAssert.Contains("Paused",tracker.text);
            yield return KeyPress(Key.Escape);
            yield return Until(()=>GameObject.Find("PauseMenu") && Time.timeScale==0f,"Pause enabled during tutorial");
            float time=Time.realtimeSinceStartup;
            double elapsed=match.ActiveGameplaySeconds;
            yield return new WaitForSecondsRealtime(.25f);
            Assert.Greater(Time.realtimeSinceStartup,time);
            Assert.AreEqual(elapsed,match.ActiveGameplaySeconds);
            yield return KeyPress(Key.Escape);
            yield return TutorialText("Move your Air Tender.");
            yield return KeyPress(Key.X);
            yield return WaitForShipDeparture(Zeppelin(TutorialsBlue));
            yield return Hold(.65f,Key.W);
            yield return TutorialText("Return to your ship and dock.");
            var placement=Placement(TutorialsBlue);
            Move(Zeppelin(TutorialsBlue),Read<Transform>(placement,"ship").position+Vector3.up*.52f);
            yield return KeyPress(Key.Space);
            yield return TutorialText("Purchase a Territory Balloon.");
            // Buy the wrong card and then use the actual carry cancel/refund.
            yield return KeyPress(Key.D);
            yield return KeyPress(Key.Space);
            yield return WaitForShipDeparture(Zeppelin(TutorialsBlue));
            Assert.IsTrue(placement.IsCarrying);
            yield return TutorialText("Purchase a Territory Balloon.");
            yield return KeyPress(Key.X);
            Assert.IsFalse(placement.IsCarrying);
            yield return BuyAndPlace(TutorialsBlue,Key.Digit1,20,
                nodes=>nodes.Single(p=>Vector2.Distance(p,new Vector2(-7,-2))<.01f),FirstBalloon);
            yield return TutorialText("Return to your ship and purchase another Territory Balloon.");
            yield return BuyAndPlace(TutorialsBlue,Key.Digit1,20,
                nodes=>nodes.Single(p=>Vector2.Distance(p,new Vector2(-5,-1))<.01f),SecondBalloon);
            yield return TutorialText("Purchase a Mining Camp.");
            yield return BuyAndPlace(TutorialsBlue,Key.Digit2,15,nodes=>NearX(nodes,Resource(1).Position.x),Mine);
            yield return TutorialText("Mining Camps generate additional gold.");
            yield return new WaitForSecondsRealtime(1.1f);
            yield return TutorialText("Mining Camps generate additional gold.");
            yield return TutorialText("Purchase a Cannon Tower.");
            var firstMine=PirateGame.Gameplay.Economy.MiningCamp.Active.Single();
            Move(Zeppelin(TutorialsBlue),firstMine.transform.position);
            yield return Hold(1.7f,Key.X);
            yield return Until(()=>!firstMine,"Real Mining Camp sale");
            yield return TutorialText("Purchase a Mining Camp.");
            yield return BuyAndPlace(TutorialsBlue,Key.Digit2,15,nodes=>NearX(nodes,Resource(1).Position.x));
            yield return TutorialText("Purchase a Cannon Tower.");
            yield return BuyAndPlace(TutorialsBlue,Key.Digit3,45,nodes=>NearX(nodes,-6));
            yield return TutorialText("Dock at your Cannon Tower.");
            var cannon=CannonTower.ActiveTowers.Single();
            Move(Zeppelin(TutorialsBlue),cannon.DockPoint.position);
            yield return KeyPress(Key.Space);
            yield return TutorialText("Adjust the cannon's firing angle.");
            yield return Hold(.7f,Key.A);
            yield return TutorialText("Fire your cannon.");
            yield return KeyPress(Key.Space);
            yield return TutorialText("You're ready, Captain!");
            Assert.IsFalse(match.EnemyAiAllowed);
            Assert.IsNull(match.SpeedChallengeSeconds);
            yield return Until(()=>match.EnemyAiAllowed && progress.TutorialCompleted(1),"Free combat after the real successful shot");
            Assert.AreEqual(scene,SceneManager.GetActiveScene());
            Assert.That(match.SpeedChallengeSeconds,Is.LessThan(1d));
            Assert.That(match.ActiveGameplaySeconds,Is.GreaterThan(8d));
            Assert.IsFalse(progress.IsCompleted(1));
            Assert.AreEqual(CampaignChallenge.None,progress.ChallengesFor(1));
            yield return Until(()=>Object.FindFirstObjectByType<TutorialHUD>() is {} hud && !hud.transform.Find("Panel").gameObject.activeSelf,"Tutorial panel closes");

            Assert.IsTrue(match.EnemyHeadquarters.ApplyDamage(match.EnemyHeadquarters.CurrentHealth));
            yield return Until(()=>ui.CampaignResult && ui.CampaignResult.InputReady,"Result after tutorial");
            var metrics=match.Result.Value.CampaignMetrics.Value;
            Assert.That(metrics.ActiveSeconds,Is.GreaterThan(metrics.SpeedSeconds.Value));
            int speedSeconds=(int)metrics.SpeedSeconds.Value;
            StringAssert.StartsWith($"{speedSeconds/60:00}:{speedSeconds%60:00}",ui.CampaignResult.transform.Find("ResultContent/ChallengeResultsPanel/SpeedRow/Value").GetComponent<TMP_Text>().text);
            yield return KeyPress(Key.Space);
            yield return ReachTutorialObjective();
            yield return Until(()=>Object.FindFirstObjectByType<TutorialReplayChoice>(),"Replay displays tutorial options");
            yield return ContinuePastObjective(Key.Enter);
            var replay=Object.FindFirstObjectByType<BattleMatch>();
            Assert.IsTrue(replay!=match && replay.EnemyAiAllowed);
            Assert.That(replay.SpeedChallengeSeconds,Is.LessThan(1d));
            Assert.IsFalse(Object.FindFirstObjectByType<TutorialHUD>());
            Assert.IsTrue(progress.TutorialCompleted(1) && progress.IsCompleted(1));
            yield return ConfirmPauseDestination(1);
            yield return ReachTutorialObjective();
            yield return Until(()=>Object.FindFirstObjectByType<TutorialReplayChoice>(),"Restart retains Replay/Skip choice");
            yield return KeyPress(Key.LeftArrow);
            yield return ContinuePastObjective(Key.Space);
            yield return TutorialText("Move your Air Tender.");
            var restarted=Object.FindFirstObjectByType<BattleMatch>();
            Assert.IsNull(restarted.SpeedChallengeSeconds);
            Assert.IsFalse(restarted.EnemyAiAllowed);
            yield return KeyPress(Key.X);
            yield return WaitForShipDeparture(Zeppelin(TutorialsBlue));
            yield return Hold(.65f,Key.W);
            yield return TutorialText("Return to your ship and dock.");
            yield return CampaignBalloon(TutorialsBlue,new Vector2(-7,-2));
            yield return TutorialText("Return to your ship and purchase another Territory Balloon.");
            var wrong=new Vector2(-6,-1);
            yield return CampaignBalloon(TutorialsBlue,wrong);
            yield return TutorialText("Return to your ship and purchase another Territory Balloon.");
            var redundant=BuildingFootprint.ActiveBuildings.Single(b=>Vector2.Distance(b.Center,wrong)<.01f);
            var balloonHealth=redundant.GetComponent<PirateGame.Gameplay.Combat.CombatHealth>();
            Assert.IsTrue(balloonHealth.ApplyDamage(balloonHealth.CurrentHealth));
            yield return Until(()=>!redundant,"Real destruction removes redundant balloon");
            yield return CampaignBalloon(TutorialsBlue,new Vector2(-5,-1));
            yield return TutorialText("Purchase a Mining Camp.");
            yield return ConfirmPauseDestination(3);
            yield return Until(()=>!ui.launch.Busy && ui.Current==Page.Campaign,"Return to map from incomplete tutorial replay");
            Assert.IsTrue(progress.TutorialCompleted(1) && progress.IsCompleted(1));
            Assert.IsFalse(Object.FindFirstObjectByType<TutorialHUD>());

            IEnumerator FirstBalloon(BuildingPlacementController _,Vector2 point)
            {
                Move(Zeppelin(TutorialsBlue),point+Vector2.up*1.1f);
                yield return TutorialText("Place your Territory Balloon to expand your territory.");
            }
            IEnumerator SecondBalloon(BuildingPlacementController _,Vector2 point)
            {
                yield return TutorialText("Expand your territory towards the gold deposit.");
            }
            IEnumerator Mine(BuildingPlacementController _,Vector2 point)
            {
                Move(Zeppelin(TutorialsBlue),point+Vector2.up*1.1f);
                yield return TutorialText("Build the Mining Camp on the gold deposit.");
            }
        }

        [UnityTest] public IEnumerator CampaignTutorialRuntimeEarlyResultAndCompetitive()
        {
            Click("campaign"); Click("fight");
            yield return ReachTutorialObjective();
            yield return ContinuePastObjective(Key.Enter);
            yield return TutorialText("Move your Air Tender.");
            var match=Object.FindFirstObjectByType<BattleMatch>();
            Assert.IsTrue(match.PlayerHeadquarters.ApplyDamage(match.PlayerHeadquarters.CurrentHealth));
            yield return Until(()=>ui.CampaignResult && ui.CampaignResult.InputReady,"Early defeat shows result");
            Assert.IsNull(match.Result.Value.CampaignMetrics.Value.SpeedSeconds);
            Assert.AreEqual(CampaignChallenge.None,match.Result.Value.EarnedChallenges);
            Assert.IsFalse(Object.FindFirstObjectByType<TutorialHUD>());
            Assert.IsFalse(Read<CampaignPreviewProgress>(ui,"progress").TutorialCompleted(1));
            yield return KeyPress(Key.S); yield return KeyPress(Key.S); yield return KeyPress(Key.Enter);
            yield return Until(()=>!ui.launch.Busy && ui.Current==Page.MainMenu,"Return from defeat to Main Menu");
            yield return OpenCompetitive();
            Assert.IsFalse(Object.FindFirstObjectByType<TutorialHUD>());
        }

        private IEnumerator ConfirmPauseDestination(int steps)
        {
            yield return KeyPress(Key.Escape);
            yield return Until(()=>GameObject.Find("PauseMenu") && Time.timeScale==0f,"Pause options are ready");
            for(int i=0;i<steps;i++) yield return KeyPress(Key.S);
            yield return KeyPress(Key.Enter);
            yield return Until(()=>GameObject.Find("ConfirmationDialog"),"Pause confirmation visible");
            yield return KeyPress(Key.A);
            yield return KeyPress(Key.Enter);
        }
        private IEnumerator ReachTutorialObjective()
        {
            // During result animation Current may still be Dialogue from the preceding match, so require a pending introduction.
            yield return Until(()=>ui.Current==Page.Dialogue && ui.launch.IntroductionPending,"First Voyage dialogue");
            yield return KeyPress(Key.LeftShift);
            yield return Until(()=>Object.FindFirstObjectByType<LevelObjectiveOverlay>() is {} o && o.CanContinue,"Level Objective ready");
            yield return null;
        }

        private static IEnumerator TutorialText(string text)
        {
            yield return Until(()=>Object.FindFirstObjectByType<TutorialHUD>() is {} hud &&
                hud.transform.Find("Panel/Content/InstructionText").GetComponent<TMP_Text>().text==text,text);
            yield return new WaitForSecondsRealtime(.14f);
        }

    }
}
#endif
