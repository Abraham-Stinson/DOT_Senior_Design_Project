#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using PirateGame.Gameplay;
using PirateGame.Gameplay.AI;
using PirateGame.Gameplay.Terrain;
using PirateGame.Gameplay.Territory;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace PirateGame.UI.Tests
{
    public partial class OfflineMatchIntegrationTests
    {
        [UnityTest] public IEnumerator AiPilotExercisesCompetitiveAuthorityAndNavigation()
        {
            Click("skirmish");
            Click(Command.AI);
            Click("continue");
            yield return KeyPress(Key.Space);
            yield return KeyPress(Key.Space);
            yield return Until(() => ui.launch.IntroductionPending && ui.launch.IsSceneReady,"Skirmish Versus");
            var field = Object.FindFirstObjectByType<BattleSessionBootstrap>();
            Assert.IsTrue(field.TryBindEnemyPilot(out var pilot));
            pilot.GetComponent<EnemyAiBrain>().enabled = false;
            Assert.IsFalse(pilot.TryRun(AiPilotAction.Undock));
            Assert.IsFalse(BattleSessionBootstrap.CanControl(field.gameObject.scene,TerritoryOwner.Red));
            yield return Until(() => pilot.CanAct,"pilot after Versus");
            Assert.IsTrue(pilot.ShipDocked);
            yield return RunPilot(pilot,AiPilotAction.Undock);
            var worldPoint = (Vector2)pilot.transform.position;
            var human = GameObject.Find("BlueZeppelin")?.GetComponent<ZeppelinMotor>();
            var motors = Object.FindObjectsByType<ZeppelinMotor>(FindObjectsSortMode.None);
            human ??= motors.Single(item => item.gameObject.scene == pilot.gameObject.scene &&
                (item.transform.position - field.BluePosition).sqrMagnitude < .01f);
            Assert.AreEqual(human.MoveSpeed,pilot.GetComponent<ZeppelinMotor>().MoveSpeed);
            Assert.AreEqual(human.MovementBounds,pilot.GetComponent<ZeppelinMotor>().MovementBounds);
            var humanPoint = (Vector2)human.transform.position;
            Assert.IsTrue(pilot.TryRun(AiPilotAction.Move,worldPoint + Vector2.up * 2));
            var pilotBody = pilot.GetComponent<Rigidbody2D>();
            yield return Until(() => pilotBody.position.y > worldPoint.y + .1f,"pilot started moving");
            float sampleY = pilotBody.position.y;
            double sampleTime = Time.fixedTimeAsDouble;
            yield return new WaitForSeconds(.16f);
            float pilotSpeed = (float)((pilotBody.position.y - sampleY) / (Time.fixedTimeAsDouble - sampleTime));
            Assert.That(pilotSpeed,Is.EqualTo(human.MoveSpeed).Within(.1f),"physical pilot motor speed");
            yield return Until(() => pilot.State != AiPilotState.Running,"physical move result");
            Assert.AreEqual(AiPilotState.Succeeded,pilot.State,pilot.FailureReason);
            Assert.AreEqual(humanPoint,(Vector2)human.transform.position);
            yield return new WaitForFixedUpdate();
            var stop = (Vector2)pilot.transform.position;
            yield return new WaitForSeconds(.2f);
            Assert.That(Vector2.Distance(stop,pilot.transform.position),Is.LessThan(.03f));
            Assert.IsFalse(pilot.GetComponent<ZeppelinLocalInput>().enabled);

            // Measure the normal keyboard motor over a clear vertical segment, then compare it with the pilot.
            yield return KeyPress(Key.X);
            yield return new WaitForSeconds(.6f);
            var humanBody = human.GetComponent<Rigidbody2D>();
            float previousY = humanBody.position.y;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));
            yield return Until(() => humanBody.position.y > previousY + .1f,"keyboard motor started moving");
            previousY = humanBody.position.y;
            sampleTime = Time.fixedTimeAsDouble;
            yield return new WaitForSeconds(.16f);
            float humanSpeed = (float)((humanBody.position.y - previousY) / (Time.fixedTimeAsDouble - sampleTime));
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            Assert.That(humanSpeed,Is.EqualTo(pilotSpeed).Within(.1f),"human keyboard motor speed");

            // The middle island blocks a straight low crossing. Both endpoints are above water and outside the island.
            yield return RunPilot(pilot,AiPilotAction.Move,new Vector2(3.3f,.65f));
            var terrain = Object.FindObjectsByType<DestructibleTerrain>(FindObjectsSortMode.None).Single(t => t.TerrainId == 23);
            var colliders = terrain.GetComponentsInChildren<Collider2D>();
            var blocked = Enumerable.Range(0,17).Select(i => new Vector2(-1 + i * .125f,.65f))
                .First(point => colliders.Any(collider => collider.OverlapPoint(point)));
            Assert.IsTrue(pilot.TryRun(AiPilotAction.Move,blocked));
            yield return Until(() => pilot.State == AiPilotState.Failed,"solid terrain target rejected");
            Assert.AreEqual(1,pilot.Retries);
            Assert.IsTrue(pilot.TryRun(AiPilotAction.Move,new Vector2(-3.3f,.65f)));
            yield return Until(() => pilot.Path.Count > 1 || pilot.State != AiPilotState.Running,"detour selected");
            Assert.Greater(pilot.Path.Count,1,pilot.FailureReason);
            int beforeCut = pilot.PlanCount;
            Assert.Positive(terrain.ApplyDestruction(144,60,22));
            yield return Until(() => pilot.PlanCount > beforeCut,"terrain change replans");
            yield return Until(() => pilot.State != AiPilotState.Running,"completed detour",12);
            Assert.AreEqual(AiPilotState.Succeeded,pilot.State,pilot.FailureReason);

            yield return RunPilot(pilot,AiPilotAction.Dock);
            Assert.IsTrue(pilot.ShipDocked);
            yield return RunPilot(pilot,AiPilotAction.SelectCard);
            int gold = Economy.GetGold(TerritoryOwner.Red);
            yield return RunPilot(pilot,AiPilotAction.Purchase);
            Assert.IsTrue(pilot.Carrying);
            Assert.That(Economy.GetGold(TerritoryOwner.Red),Is.InRange(gold-20,gold-19));
            Assert.IsFalse(pilot.TryPlace(default));
            yield return Until(() => !pilot.InTransit,"purchased cargo clears berth");
            yield return RunPilot(pilot,AiPilotAction.CancelCarry);
            Assert.IsFalse(pilot.Carrying);
            Assert.GreaterOrEqual(Economy.GetGold(TerritoryOwner.Red),gold);

            Assert.IsTrue(pilot.TryRun(AiPilotAction.Move,new Vector2(99,99)));
            yield return Until(() => pilot.State == AiPilotState.Failed,"out-of-bounds target rejected");
            Assert.IsTrue(pilot.TryRun(AiPilotAction.Move,new Vector2(8,3),timeout:.01f));
            yield return Until(() => pilot.State == AiPilotState.TimedOut,"active-time timeout");
            Assert.IsTrue(pilot.TryRun(AiPilotAction.Move,new Vector2(8,3)));
            pilot.Cancel();
            Assert.AreEqual(AiPilotState.Cancelled,pilot.State);

            Assert.IsTrue(pilot.TryRun(AiPilotAction.Move,new Vector2(8,3)));
            yield return KeyPress(Key.Escape);
            yield return Until(() => Time.timeScale == 0,"Pause");
            float elapsed = pilot.Elapsed;
            stop = pilot.transform.position;
            yield return new WaitForSecondsRealtime(.25f);
            Assert.AreEqual(elapsed,pilot.Elapsed);
            Assert.AreEqual(stop,(Vector2)pilot.transform.position);
            Assert.IsFalse(pilot.CanAct);
            yield return KeyPress(Key.Escape);
            yield return Until(() => pilot.CanAct,"Resume");
            Assert.IsTrue(Ship(TerritoryOwner.Red).ApplyDamage(30));
            yield return Until(() => ui.launch.Result.HasValue,"match result");
            Assert.IsFalse(pilot.CanAct);
            Assert.AreNotEqual(AiPilotState.Running,pilot.State);
            Assert.IsTrue(ui.launch.RematchSkirmish());
            yield return Until(() => !pilot && ui.launch.IsSceneReady && Object.FindFirstObjectByType<AiPilotDriver>(),"pilot disposed on Rematch");
            Assert.AreEqual(AiPilotState.Idle,Object.FindFirstObjectByType<AiPilotDriver>().State);
        }

        [UnityTest] public IEnumerator AiPilotCampaignWaitsForFreeCombatAndKeepsHumanInput()
        {
            yield return Launch(BattleMode.Campaign);
            var field = Object.FindFirstObjectByType<BattleSessionBootstrap>();
            Assert.IsTrue(field.TryBindEnemyPilot(out var pilot));
            pilot.GetComponent<EnemyAiBrain>().enabled = false;
            Assert.IsFalse(pilot.CanAct);
            Assert.IsFalse(pilot.TryRun(AiPilotAction.Undock));
            Assert.IsTrue(Object.FindFirstObjectByType<BattleMatch>().EnterFreeCombat());
            yield return Until(() => pilot.CanAct,"Free Combat activation");
            yield return RunPilot(pilot,AiPilotAction.Undock);
            yield return RunPilot(pilot,AiPilotAction.Move,(Vector2)pilot.transform.position + Vector2.up);
            Assert.IsFalse(pilot.GetComponent<ZeppelinLocalInput>().enabled);
            yield return new WaitForFixedUpdate();
            var stop = pilot.transform.position;
            yield return Hold(.25f,Key.UpArrow,Key.W);
            Assert.That(Vector3.Distance(stop,pilot.transform.position),Is.LessThan(.03f));
            Assert.IsTrue(pilot.TryRun(AiPilotAction.Move,(Vector2)pilot.transform.position + Vector2.up));
            ui.launch.RestartCampaign();
            yield return Until(() => !pilot && ui.launch.IntroductionPending && ui.launch.IsSceneReady &&
                Object.FindFirstObjectByType<AiPilotDriver>(),"Campaign restart clears pilot",15);
            Assert.AreEqual(AiPilotState.Idle,Object.FindFirstObjectByType<AiPilotDriver>().State);
        }

        [UnityTest] public IEnumerator AiPilotCannotBindInCompetitiveLocalPvp()
        {
            yield return StartSkirmishResultMatch(true);
            var field = Object.FindFirstObjectByType<BattleSessionBootstrap>();
            Assert.IsFalse(field.TryBindEnemyPilot(out _));
            Assert.IsNull(Object.FindFirstObjectByType<AiPilotDriver>());
        }

        static IEnumerator RunPilot(AiPilotDriver pilot,AiPilotAction action,Vector2 target = default)
        {
            Assert.IsTrue(pilot.TryRun(action,target),action.ToString());
            yield return Until(() => pilot.State != AiPilotState.Running,action.ToString(),13);
            Assert.AreEqual(AiPilotState.Succeeded,pilot.State,$"{action}: {pilot.FailureReason}");
        }
    }
}
#endif
