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
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PirateGame.UI.Tests
{
    public partial class OfflineMatchIntegrationTests
    {
        const TerritoryOwner TutorialsBlue = TerritoryOwner.Blue;

        [UnityTest] public IEnumerator CampaignTutorialArrowKeysThroughFreeCombat() => RunCampaignTutorialArrowKeys();

        IEnumerator RunCampaignTutorialArrowKeys()
        {
            yield return KeyPress(Key.Enter);
            yield return Until(() => ui.Current == Page.Campaign, "Open Campaign with the keyboard");
            yield return KeyPress(Key.Space);
            yield return ReachTutorialObjective();
            yield return ContinuePastObjective(Key.Enter);
            yield return TutorialText("Move your Air Tender.");
            AssertDirectionKeycaps(4);
            var tender = Zeppelin(TutorialsBlue);
            var pilot = tender.GetComponent<ZeppelinTowerController>();
            var placement = Placement(TutorialsBlue);
            Vector2 berth = (Vector2)placement.Ship.position + Vector2.up * .52f;

            Assert.IsTrue(pilot.IsShipDocked);
            yield return KeyPress(Key.UpArrow);
            yield return WaitForShipDeparture(tender);
            Assert.IsFalse(pilot.IsShipDocked, "Up Arrow leaves the closed HQ shop berth");
            yield return Hold(.55f, Key.UpArrow);
            yield return TutorialText("Return to your ship and dock.");
            yield return DockAtShip();
            yield return TutorialText("Purchase a Territory Balloon.");
            AssertDirectionKeycaps(2);
            yield return CheckHqView("04_Campaign_Tutorial_Card_Highlight");
            yield return KeyPress(Key.RightArrow);
            Assert.AreEqual(1, placement.SelectedSlot);
            yield return KeyPress(Key.LeftArrow);
            Assert.AreEqual(0, placement.SelectedSlot);
            yield return PurchaseAndPlace(0);

            yield return TutorialText("Return to your ship and purchase another Territory Balloon.");
            yield return DockAtShip();
            yield return PurchaseAndPlace(0);
            yield return TutorialText("Purchase a Mining Camp.");
            yield return DockAtShip();
            yield return PurchaseAndPlace(1);
            yield return TutorialText("Mining Camps generate additional gold.");
            yield return TutorialText("Purchase a Cannon Tower.");
            yield return DockAtShip();
            yield return PurchaseAndPlace(2);
            yield return TutorialText("Dock at your Cannon Tower.");

            var cannon = CannonTower.ActiveTowers.Single();
            Vector2 dock = cannon.DockPoint.position;
            yield return SteerTo(new Vector2(dock.x, 1f));
            yield return SteerTo(dock);
            yield return Hold(.17f, Key.Space, Key.RightArrow);
            Assert.AreEqual(cannon, pilot.DockedTower, "Space docks using the live tower interaction");
            yield return TutorialText("Adjust the cannon's firing angle.");
            AssertDirectionKeycaps(4);
            Vector2 occupied = tender.position;
            yield return Hold(.12f, Key.X, Key.RightArrow);
            Assert.IsFalse(pilot.IsDocked, "X remains the tower exit action");
            Assert.That(Vector2.Distance(tender.position, occupied), Is.LessThan(.15f),
                "An arrow held at undock cannot steer the tender");
            yield return KeyPress(Key.Space);
            yield return Until(() => pilot.DockedTower == cannon, "Dock again at the same tower");
            float angle = cannon.AimAngle;
            yield return Hold(.7f, Key.LeftArrow);
            Assert.AreNotEqual(angle, cannon.AimAngle, "Left Arrow aims the occupied cannon");
            yield return TutorialText("Fire your cannon.");
            yield return KeyPress(Key.Space);
            yield return TutorialText("You're ready, Captain!");
            Assert.IsFalse(pilot.IsDocked, "Successful firing releases the tower");
            var launch = tender.position;
            yield return Hold(.16f, Key.UpArrow);
            Assert.Greater(tender.position.y, launch.y + .2f, "Arrows steer once released from the tower");
            var match = Object.FindFirstObjectByType<BattleMatch>();
            var progress = Read<CampaignPreviewProgress>(ui, "progress");
            yield return Until(() => match.EnemyAiAllowed && progress.TutorialCompleted(1), "Free Combat after the real shot");
            Assert.That(match.SpeedChallengeSeconds, Is.LessThan(1d));

            IEnumerator DockAtShip()
            {
                yield return SteerTo(new Vector2(tender.position.x, 1f));
                yield return SteerTo(new Vector2(berth.x, 1f));
                yield return SteerTo(berth);
                yield return KeyPress(Key.Space);
                yield return Until(() => placement.ShopOpen, "Dock and open the HQ shop");
            }

            IEnumerator PurchaseAndPlace(int slot)
            {
                var indicator = UnityEngine.Object.FindFirstObjectByType<TutorialTargetIndicator>();
                RectTransform card = null;
                yield return Until(() => card = HqCard(TutorialsBlue, slot), "Compact card is visible after docking");
                Assert.IsNotNull(card.GetComponent<BuildingCardView>());
                yield return Until(() => Read<RectTransform>(indicator, "cardTarget") == card,
                    "Tutorial tracks the live compact shop card");
                for (int i = 0; i < slot; i++) yield return KeyPress(Key.RightArrow);
                Assert.AreEqual(slot, placement.SelectedSlot);
                yield return KeyPress(Key.Space);
                yield return WaitForShipDeparture(tender);
                Assert.IsTrue(placement.IsCarrying);
                Transform target = null;
                yield return Until(() =>
                {
                    target = Read<Transform>(indicator, "worldTarget");
                    return target && target.parent && target.parent.name == "PlacementNode";
                }, "Tutorial highlights an actual placement node");
                Vector2 node = target.parent.position;
                yield return SteerTo(new Vector2(berth.x, 1f));
                yield return SteerTo(new Vector2(node.x, 1f));
                yield return SteerTo(node + Vector2.up * (slot == 0 ? .53f : 1.1f));
                yield return Until(() => placement.Captured, "Air Tender captures the placement node with arrow steering");
                Assert.That(Vector2.Distance(Read<Vector2>(placement, "capturedPosition"), node), Is.LessThan(.1f));
                yield return KeyPress(Key.Space);
                Assert.IsFalse(placement.IsCarrying, "Place the carried building");
            }

            IEnumerator SteerTo(Vector2 destination)
            {
                float deadline = Time.realtimeSinceStartup + 5f;
                while (Time.realtimeSinceStartup < deadline)
                {
                    Vector2 delta = destination - (Vector2)tender.position;
                    const float tolerance = .15f;
                    var keys = new System.Collections.Generic.List<Key>(2);
                    if (Mathf.Abs(delta.x) > tolerance) keys.Add(delta.x > 0f ? Key.RightArrow : Key.LeftArrow);
                    if (Mathf.Abs(delta.y) > tolerance) keys.Add(delta.y > 0f ? Key.UpArrow : Key.DownArrow);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys.ToArray()));
                    yield return null;
                    if (keys.Count == 0) yield break;
                }
                Assert.Fail($"Arrow steering could not reach {destination} from {tender.position}.");
            }
        }

        static void AssertDirectionKeycaps(int expected)
        {
            var hud = Object.FindFirstObjectByType<TutorialHUD>();
            var panel = (RectTransform)hud.transform.Find("Panel");
            var panelCorners = new Vector3[4];
            panel.GetWorldCorners(panelCorners);
            var bounds = new Rect(panelCorners[0], panelCorners[2] - panelCorners[0]);
            var group = panel.Find("Content/KeycapGroup");
            var arrows = group.GetComponentsInChildren<ObjectiveTargetArrow>();
            Assert.AreEqual(expected, arrows.Length);
            var corners = new Vector3[4];
            foreach (var arrow in arrows)
            {
                ((RectTransform)arrow.transform.parent).GetWorldCorners(corners);
                Assert.IsTrue(bounds.Contains(corners[0]) && bounds.Contains(corners[2]));
            }
        }

        [UnityTest] public IEnumerator CampaignMovementAlternativesAndLocalPvpIsolation()
        {
            Click("campaign"); Click("fight");
            yield return Until(() => ui.Current == Page.Dialogue && ui.launch.IntroductionPending, "First Voyage dialogue");
            var tender = Zeppelin(TutorialsBlue);
            Vector2 start = tender.position;
            yield return Hold(.15f, Key.W, Key.RightArrow);
            Assert.That(Vector2.Distance(start, tender.position), Is.LessThan(.001f), "Dialogue movement lock");
            yield return ReachTutorialObjective();
            start = tender.position;
            yield return Hold(.15f, Key.W, Key.RightArrow);
            Assert.That(Vector2.Distance(start, tender.position), Is.LessThan(.001f), "Objective movement lock");
            yield return ContinuePastObjective(Key.Enter);
            yield return TutorialText("Move your Air Tender.");

            var pilot = tender.GetComponent<ZeppelinTowerController>();
            var motor = tender.GetComponent<ZeppelinMotor>();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.X, Key.RightArrow));
            yield return null;
            yield return Until(() => pilot.IsShipTransitioning, "HQ departure starts");
            yield return WaitForShipDeparture(tender);
            yield return new WaitForSecondsRealtime(.18f);
            Assert.AreEqual(Vector2.zero, Read<Vector2>(motor, "moveInput"), "Held arrow cannot steer after leaving HQ");

            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return KeyPress(Key.Escape);
            start = tender.position;
            yield return KeyPress(Key.DownArrow);
            yield return KeyPress(Key.UpArrow);
            Assert.IsTrue(GameObject.Find("PauseMenu"));
            yield return Hold(.15f, Key.W, Key.RightArrow);
            Assert.That(Vector2.Distance(start, tender.position), Is.LessThan(.001f), "Pause movement lock");
            yield return Hold(.15f, Key.Escape, Key.RightArrow);
            Assert.That(Vector2.Distance(start, tender.position), Is.LessThan(.001f), "Resume waits for held steering key");
            yield return Until(() => Time.timeScale > 0, "Campaign resume");
            yield return TutorialText("Move your Air Tender.");
            yield return Hold(.55f, Key.UpArrow);
            yield return TutorialText("Return to your ship and dock.");

            Move(tender, new Vector2(-7f, 2f));
            yield return ExpectInput(Vector2.up, Key.W, Key.UpArrow);
            yield return ExpectInput(Vector2.right, Key.D, Key.RightArrow);
            yield return ExpectInput(Vector2.right, Key.RightArrow);
            yield return ExpectInput(Vector2.left, Key.LeftArrow);
            yield return ExpectInput(Vector2.down, Key.DownArrow);
            yield return ExpectInput(Vector2.zero, Key.W, Key.DownArrow, Key.A, Key.RightArrow);
            yield return ExpectInput(Vector2.one.normalized, Key.W, Key.RightArrow);
            yield return ExpectInput(Vector2.one.normalized, Key.W, Key.D);

            var placement = Placement(TutorialsBlue);
            Move(tender, placement.Ship.position + Vector3.up * .52f);
            yield return Hold(.6f, Key.Space, Key.RightArrow);
            Assert.IsTrue(placement.ShopOpen);
            Assert.AreEqual(0, placement.SelectedSlot, "The held steering key cannot select a card at docking");
            yield return KeyPress(Key.D, Key.RightArrow);
            Assert.AreEqual(1, placement.SelectedSlot, "Two right bindings move exactly one slot");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.A));
            yield return null;
            yield return null;
            Assert.AreEqual(0, placement.SelectedSlot);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.A, Key.LeftArrow));
            yield return null;
            yield return null;
            Assert.AreEqual(0, placement.SelectedSlot, "Pressing the alias of a held direction cannot step again");
            yield return KeyPress(Key.X, Key.RightArrow);
            yield return WaitForShipDeparture(tender);
            Assert.IsFalse(placement.ShopOpen);

            var match = Object.FindFirstObjectByType<BattleMatch>();
            Assert.IsTrue(match.PlayerHeadquarters.ApplyDamage(match.PlayerHeadquarters.CurrentHealth));
            yield return Until(() => ui.CampaignResult && ui.CampaignResult.InputReady, "Result after early defeat");
            start = tender.position;
            yield return Hold(.15f, Key.W, Key.RightArrow);
            Assert.That(Vector2.Distance(start, tender.position), Is.LessThan(.001f), "Result movement lock");
            yield return KeyPress(Key.S);
            yield return KeyPress(Key.S);
            yield return KeyPress(Key.Enter);
            yield return Until(() => !ui.launch.Busy && ui.Current == Page.MainMenu, "Return from defeat to Main Menu");

            yield return OpenCompetitive();
            var blue = Zeppelin(TerritoryOwner.Blue).GetComponent<ZeppelinMotor>();
            var red = Zeppelin(TerritoryOwner.Red).GetComponent<ZeppelinMotor>();
            yield return KeyPress(Key.X, Key.Backspace);
            yield return WaitForShipDeparture(blue.transform);
            yield return WaitForShipDeparture(red.transform);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.UpArrow));
            yield return null;
            yield return null;
            Assert.AreEqual(Vector2.right, Read<Vector2>(blue, "moveInput"), "Blue uses only WASD");
            Assert.AreEqual(Vector2.up, Read<Vector2>(red, "moveInput"), "Red uses only arrows");

            IEnumerator ExpectInput(Vector2 expected, params Key[] keys)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                yield return null;
                yield return null;
                Assert.That(Vector2.Distance(expected, Read<Vector2>(motor, "moveInput")), Is.LessThan(.001f),
                    string.Join(" + ", keys));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
            }
        }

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
            yield return SkipCampaignVictoryDialogue();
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
