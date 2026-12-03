#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using PirateGame.Gameplay;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Combat;
using PirateGame.Gameplay.Economy;
using PirateGame.Gameplay.Terrain;
using PirateGame.Gameplay.Territory;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PirateGame.UI.Tests
{
    public class OfflineMatchIntegrationTests
    {
        ScreenRouter ui;
        Keyboard keyboard;
        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode routing;
        bool previousDebug;
        float previousTimeScale;
        static readonly BattleMode[] soloModes = { BattleMode.Campaign, BattleMode.BattleVsAI };

        [UnitySetUp] public IEnumerator Open()
        {
            previousDebug = GameplayDebugTools.Enabled;
            GameplayDebugTools.Enabled = false;
            previousTimeScale = Time.timeScale;
            background = InputSystem.settings.backgroundBehavior;
            routing = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/MainMenu.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            ui = Object.FindFirstObjectByType<ScreenRouter>();
            ui.network.Steam.Shutdown();
        }

        [UnityTearDown] public IEnumerator Close()
        {
            Time.timeScale = previousTimeScale;
            GameplayDebugTools.Enabled = previousDebug;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = routing;
            if (ui) ui.network.ShutdownSession();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/SampleScene.unity",new LoadSceneParameters(LoadSceneMode.Single));
        }

        void Click(string name)
        {
            var item = ui.View.Item(name);
            Assert.IsNotNull(item,name);
            var button = item.GetComponent<Button>();
            Assert.IsTrue(item.activeInHierarchy && button.IsInteractable(),name);
            button.onClick.Invoke();
        }

        void Click(Command command)
        {
            var button=ui.View.GetComponentsInChildren<MenuCommand>().Single(c=>c.command==command).GetComponent<Button>();
            Assert.IsTrue(button.IsInteractable(),command.ToString());
            button.onClick.Invoke();
        }

        static readonly BindingFlags Private = BindingFlags.Instance|BindingFlags.NonPublic;
        static T Read<T>(object source,string field) => (T)source.GetType().GetField(field,Private).GetValue(source);
        static BuildingPlacementController Placement(TerritoryOwner owner) =>
            GameObject.Find(owner+"BuildingPlacement").GetComponent<BuildingPlacementController>();
        static GoldEconomy Economy => Object.FindFirstObjectByType<GoldEconomy>();

        static CombatHealth Ship(TerritoryOwner owner) =>
            Object.FindObjectsByType<CombatTarget>(FindObjectsSortMode.None).Where(t=>t.IsShip)
                .Select(t=>t.Health).Single(h=>h.Owner==owner);

        static void Move(Transform target,Vector2 position)
        {
            if (target.TryGetComponent<Rigidbody2D>(out var rb))
            {
                rb.position = position;
                rb.linearVelocity = Vector2.zero;
            }
            target.position = new Vector3(position.x,position.y,target.position.z);
            Physics2D.SyncTransforms();
        }

        static Transform Zeppelin(TerritoryOwner team) => Read<Transform>(Placement(team),"zeppelin");

        static uint[] TerrainState() => Object.FindObjectsByType<DestructibleTerrain>(FindObjectsSortMode.None)
            .OrderBy(t=>t.TerrainId).Select(t=>t.Mask.Checksum()).ToArray();

        static void PlaceTargetInLine(CombatTarget target,CannonTower cannon)
        {
            Vector3 centerOffset=target.Hitbox.bounds.center-target.transform.position;
            Move(target.transform,cannon.Muzzle.position+cannon.Muzzle.right*.45f-centerOffset);
        }

        IEnumerator KeyPress(params Key[] keys) => Hold(.04f,keys);

        IEnumerator Hold(float seconds,params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
            yield return null;
            yield return new WaitForSecondsRealtime(seconds);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
            yield return null;
        }

        static IEnumerator Until(Func<bool> predicate,string context,float seconds=8)
        {
            float deadline=Time.realtimeSinceStartup+seconds;
            while (!predicate() && Time.realtimeSinceStartup<deadline) yield return null;
            Assert.IsTrue(predicate(),context);
        }

        IEnumerator Launch(BattleMode mode,bool unlockedShield=false,bool emptyMine=false)
        {
            Click("start");
            if (mode==BattleMode.Campaign)
            {
                Click("campaign"); Click("fight");
                if (emptyMine) Click("p0slot1");
                Click("fight"); Click("advance"); Click("advance");
            }
            else
            {
                Click("skirmish");
                if (mode==BattleMode.LocalPvP) Click("local");
                else Click(Command.AI);
                Click("continue");
                if (mode==BattleMode.LocalPvP)
                {
                    Click("joinSecond");
                    if (unlockedShield)
                    {
                        var progress=Read<CampaignPreviewProgress>(ui,"progress");
                        Assert.IsTrue(progress.RecordResult(new BattleMatchResult(MatchWinner.Blue,BattleMode.Campaign,TerritoryOwner.Blue,1,true)));
                        Assert.IsTrue(progress.RecordResult(new BattleMatchResult(MatchWinner.Blue,BattleMode.Campaign,TerritoryOwner.Blue,2,true)));
                        ui.Inspect(Command.Choice,13);
                        Click("p1choice2");
                    }
                    Click("localFight");
                }
                else { Click(Command.Difficulty); Click("fight"); }
            }
            yield return Until(()=>ui.launch.IsActive,"Additive battle did not load");
            yield return null;
            Assert.AreEqual(mode,ui.launch.Context.Mode);
            Assert.AreEqual(mode==BattleMode.BattleVsAI?1:0,ui.launch.Context.AiDifficulty);
            Assert.AreEqual(2,SceneManager.sceneCount);
            Assert.IsFalse(ui.network.Session.IsAuthenticated);
            Assert.IsTrue(Ship(TerritoryOwner.Blue).GetComponent<CombatTarget>().Hitbox.enabled);
            Assert.IsTrue(Ship(TerritoryOwner.Red).GetComponent<CombatTarget>().Hitbox.enabled);
        }

        static Vector2[] Nodes(BuildingPlacementController placement) =>
            Read<IList>(placement,"nodes").Cast<object>()
                .Where(n=>!(bool)n.GetType().GetField("Contested").GetValue(n))
                .Select(n=>(Vector2)n.GetType().GetField("Position").GetValue(n)).ToArray();

        IEnumerator BuyAndPlace(TerritoryOwner team,Key slot,int cost,Func<Vector2[],Vector2> choose)
        {
            var placement=Placement(team);
            var zeppelin=Zeppelin(team);
            Move(zeppelin,Read<Transform>(placement,"ship").position+Vector3.up*.52f);
            var action=team==TerritoryOwner.Blue?Key.Space:Key.Enter;
            yield return KeyPress(slot);
            int before=Economy.GetGold(team);
            yield return KeyPress(action);
            Assert.IsTrue(placement.IsCarrying,$"{team} {slot} purchase");
            Assert.That(Economy.GetGold(team),Is.InRange(before-cost,before-cost+2));
            Assert.IsNotEmpty(Nodes(placement),$"{team} {slot} valid nodes");
            Move(zeppelin,choose(Nodes(placement))+Vector2.up*1.1f);
            yield return KeyPress(action);
            Assert.IsFalse(placement.IsCarrying,$"{team} {slot} placement");
        }

        static Vector2 ClosestToCenter(Vector2[] points) => points.OrderBy(p=>Mathf.Abs(p.x)).First();

        [UnityTest] public IEnumerator SoloModesPlayThroughMainMenuWithOneHuman([ValueSource(nameof(soloModes))] BattleMode mode)
        {
            yield return Launch(mode,emptyMine:mode==BattleMode.Campaign);
            Assert.IsTrue(Zeppelin(TerritoryOwner.Blue).GetComponent<ZeppelinLocalInput>().enabled);
            Assert.IsFalse(Zeppelin(TerritoryOwner.Red).GetComponent<ZeppelinLocalInput>().enabled);
            var redSpawn=Zeppelin(TerritoryOwner.Red).position;
            var blueSpawn=Zeppelin(TerritoryOwner.Blue).position;
            yield return Hold(.16f,Key.D,Key.RightArrow);
            Assert.Greater(Zeppelin(TerritoryOwner.Blue).position.x,blueSpawn.x);
            Assert.Less(Vector3.Distance(redSpawn,Zeppelin(TerritoryOwner.Red).position),.001f);

            int redGold=Economy.GetGold(TerritoryOwner.Red);
            Move(Zeppelin(TerritoryOwner.Red),Ship(TerritoryOwner.Red).transform.position+Vector3.up*.52f);
            yield return KeyPress(Key.Numpad1);
            yield return KeyPress(Key.Enter);
            Assert.IsFalse(Placement(TerritoryOwner.Red).IsCarrying);
            Assert.GreaterOrEqual(Economy.GetGold(TerritoryOwner.Red),redGold);
            if (mode==BattleMode.Campaign)
            {
                Assert.AreEqual(-1,BattleCards.Card(ui.launch.Context.BlueLoadout,1));
                Assert.AreEqual(BattleCards.Starters,ui.launch.Context.RedLoadout);
                Move(Zeppelin(TerritoryOwner.Blue),Ship(TerritoryOwner.Blue).transform.position+Vector3.up*.52f);
                int gold=Economy.GetGold(TerritoryOwner.Blue);
                yield return KeyPress(Key.Digit2);
                yield return KeyPress(Key.Space);
                Assert.IsFalse(Placement(TerritoryOwner.Blue).IsCarrying);
                Assert.GreaterOrEqual(Economy.GetGold(TerritoryOwner.Blue),gold);
            }
            yield return BuyAndPlace(TerritoryOwner.Blue,Key.Digit3,45,ClosestToCenter);
            var cannon=CannonTower.ActiveTowers.Single();
            Move(Zeppelin(TerritoryOwner.Blue),cannon.DockPoint.position);
            yield return KeyPress(Key.E);
            var dock=Zeppelin(TerritoryOwner.Blue).GetComponent<ZeppelinTowerController>();
            Assert.IsTrue(dock.IsDocked);
            yield return KeyPress(Key.Space);
            Assert.IsFalse(dock.IsDocked);
            Assert.Greater(cannon.CooldownRemaining,0f);
            yield return Until(()=>Economy.GetGold(TerritoryOwner.Red)>redGold,"Opponent passive income");
        }

        [UnityTest] public IEnumerator LocalPvpInputsPlaceSelectedBalloonMineCannonAndUnlockedShield()
        {
            yield return Launch(BattleMode.LocalPvP,true);
            Assert.AreEqual(BattleCards.Shield,BattleCards.Card(ui.launch.Context.RedLoadout,3));
            var blueStart=Zeppelin(TerritoryOwner.Blue).position;
            var redStart=Zeppelin(TerritoryOwner.Red).position;
            yield return Hold(.16f,Key.D,Key.LeftArrow);
            Assert.Greater(Zeppelin(TerritoryOwner.Blue).position.x,blueStart.x);
            Assert.Less(Zeppelin(TerritoryOwner.Red).position.x,redStart.x);
            var hud=Object.FindFirstObjectByType<BattleFieldHud>();
            Move(Zeppelin(TerritoryOwner.Red),Ship(TerritoryOwner.Red).transform.position+Vector3.up*.52f);
            yield return KeyPress(Key.Escape);
            Assert.IsTrue(hud.pausePanel.activeInHierarchy);
            yield return KeyPress(Key.Enter);
            Assert.IsFalse(hud.pausePanel.activeInHierarchy);
            Assert.IsFalse(Placement(TerritoryOwner.Red).IsCarrying,"Resume must not also purchase a building");

            yield return BuyAndPlace(TerritoryOwner.Blue,Key.Digit1,20,
                nodes=>nodes.Where(n=>n.y>-2.4f).OrderBy(n=>Mathf.Abs(n.x)).First());
            Assert.IsTrue(TerritorySource.ActiveSources.Any(s=>s.Owner==TerritoryOwner.Blue && Mathf.Approximately(s.Radius,2.25f)));
            yield return BuyAndPlace(TerritoryOwner.Blue,Key.Digit2,15,ClosestToCenter);
            var mine=Object.FindFirstObjectByType<MiningCamp>();
            Assert.IsNotNull(mine);
            Assert.IsTrue(GoldDeposit.ActiveDeposits.Count < 3);
            Time.timeScale=4f;
            int income=Economy.GetGold(TerritoryOwner.Blue);
            bool minePaid=false;
            void RecordIncome(TerritoryOwner owner,int amount)
            {
                if (owner!=TerritoryOwner.Blue) return;
                minePaid |= amount-income==5;
                income=amount;
            }
            Economy.GoldChanged+=RecordIncome;
            yield return Until(()=>minePaid,"Mining Camp should pay a 5-gold installment");
            Economy.GoldChanged-=RecordIncome;
            yield return BuyAndPlace(TerritoryOwner.Blue,Key.Digit3,45,ClosestToCenter);
            yield return BuyAndPlace(TerritoryOwner.Red,Key.Numpad4,45,ClosestToCenter);
            Assert.IsFalse(Object.FindFirstObjectByType<BattleFieldHud>().pausePanel.activeInHierarchy);
            var cannon=CannonTower.ActiveTowers.Single(c=>c.Owner==TerritoryOwner.Blue);
            var shield=ShieldTower.ActiveTowers.Single(s=>s.Owner==TerritoryOwner.Red);
            Move(Zeppelin(TerritoryOwner.Red),shield.DockPoint.position);
            yield return KeyPress(Key.RightCtrl);
            var redDock=Zeppelin(TerritoryOwner.Red).GetComponent<ZeppelinTowerController>();
            Assert.IsTrue(redDock.IsDocked);
            yield return KeyPress(Key.Enter);
            Assert.IsFalse(redDock.IsDocked);
            Assert.AreEqual(2,shield.RemainingLayers);
            Time.timeScale=1f;
            Move(Zeppelin(TerritoryOwner.Blue),cannon.DockPoint.position);
            yield return KeyPress(Key.E);
            var blueDock=Zeppelin(TerritoryOwner.Blue).GetComponent<ZeppelinTowerController>();
            Assert.IsTrue(blueDock.IsDocked);
            float angle=cannon.AimAngle;
            yield return Hold(.2f,Key.W);
            Assert.AreNotEqual(angle,cannon.AimAngle);
            // Bring the already purchased shield into a short firing lane. Keep its real facing and layers.
            Vector3 shieldOffset=Read<Transform>(shield,"shieldOrigin").position-shield.transform.position;
            Move(shield.transform,cannon.Muzzle.position+new Vector3(2.16f,.24f,0)-shieldOffset);
            yield return Until(()=>Read<System.Collections.Generic.List<SpriteRenderer>>(cannon,"trajectoryArrows")
                .Any(a=>a.gameObject.activeInHierarchy),"Live cannon trajectory");
            Assert.AreEqual(2,shield.RemainingLayers,"Preview must not consume real layers");
            uint[] terrain=TerrainState();
            yield return KeyPress(Key.Space);
            Assert.IsFalse(blueDock.IsDocked);
            Assert.Greater(cannon.CooldownRemaining,0f);
            yield return Until(()=>shield.RemainingLayers==1,"Real level-one projectile should break one shield layer");
            var target=shield.GetComponent<CombatTarget>();
            Assert.AreEqual(15,target.Health.CurrentHealth);
            CollectionAssert.AreEqual(terrain,TerrainState());

            Move(Zeppelin(TerritoryOwner.Red),shield.DockPoint.position);
            float cooldown=shield.CooldownRemaining;
            yield return KeyPress(Key.RightShift);
            Assert.AreEqual(2,shield.CurrentLevel);
            Assert.AreEqual(2,shield.RemainingLayers,"Upgrade should add only the new layer");
            Assert.That(shield.CooldownRemaining,Is.InRange(cooldown-1f,cooldown));

            Time.timeScale=6f;
            yield return Until(()=>cannon.CooldownRemaining<=0f,"Second shot cooldown");
            Move(Zeppelin(TerritoryOwner.Blue),cannon.DockPoint.position);
            yield return KeyPress(Key.E);
            Assert.IsTrue(blueDock.IsDocked);
            PlaceTargetInLine(target,cannon);
            yield return KeyPress(Key.Space);
            yield return Until(()=>target.Health.CurrentHealth==12,"Direct hit should deal 5 damage to the upgraded building");
            CollectionAssert.AreEqual(terrain,TerrainState());
        }

        [UnityTest] public IEnumerator ActualPlayerCannonFireEndsAdditiveLocalMatchAndReplayResets()
        {
            yield return Launch(BattleMode.LocalPvP);
            var scene=SceneManager.GetSceneByName("Level_01");
            var ground=Object.FindFirstObjectByType<DestructibleTerrain>();
            var intact=ground.Mask.Checksum();
            yield return BuyAndPlace(TerritoryOwner.Blue,Key.Digit3,45,ClosestToCenter);
            var cannon=CannonTower.ActiveTowers.Single();
            // Position the existing target ship in a repeatable range. Damage is from actual player-fired rounds.
            PlaceTargetInLine(Ship(TerritoryOwner.Red).GetComponent<CombatTarget>(),cannon);
            Time.timeScale=6f;
            for(int shot=1;shot<=6;shot++)
            {
                yield return Until(()=>cannon.CooldownRemaining<=0f,"Cannon cooldown",6);
                Move(Zeppelin(TerritoryOwner.Blue),cannon.DockPoint.position);
                yield return KeyPress(Key.E);
                Assert.IsTrue(Zeppelin(TerritoryOwner.Blue).GetComponent<ZeppelinTowerController>().IsDocked);
                yield return KeyPress(Key.Space);
                int expected=30-shot*5;
                yield return Until(()=>Ship(TerritoryOwner.Red).CurrentHealth==expected,"Actual shell damage");
            }
            yield return Until(()=>ui.launch.Result.HasValue,"Real victory should publish result");
            Assert.AreEqual(MatchWinner.Blue,ui.launch.Result.Value.Winner);
            Assert.AreEqual(Page.Victory,ui.Current);
            Time.timeScale=1f;
            var context=ui.launch.Context;
            Click("replay");
            yield return Until(()=>!scene.isLoaded && ui.launch.IsActive && !ui.launch.Result.HasValue,"Replay");
            yield return null;
            Assert.AreSame(context,ui.launch.Context);
            Assert.AreEqual(30,Ship(TerritoryOwner.Red).CurrentHealth);
            Assert.AreEqual(intact,Object.FindFirstObjectByType<DestructibleTerrain>().Mask.Checksum());
            Assert.AreEqual(100,Economy.GetGold(TerritoryOwner.Blue));
            Assert.IsEmpty(CannonTower.ActiveTowers);
            uint[] terrain=TerrainState();
            yield return BuyAndPlace(TerritoryOwner.Blue,Key.Digit3,45,ClosestToCenter);
            cannon=CannonTower.ActiveTowers.Single();
            Move(Zeppelin(TerritoryOwner.Blue),cannon.DockPoint.position);
            yield return KeyPress(Key.E);
            yield return KeyPress(Key.Space);
            yield return Until(()=>!terrain.SequenceEqual(TerrainState()),"Real cannon impact removed terrain pixels");
            var leave=Object.FindFirstObjectByType<BattleFieldHud>();
            yield return KeyPress(Key.Escape);
            Assert.IsTrue(leave.pausePanel.activeInHierarchy);
            leave.leave.onClick.Invoke();
            yield return Until(()=>!ui.launch.Busy,"Return to menu");
            Assert.AreEqual(Page.MainMenu,ui.Current);
            Assert.AreEqual(1,SceneManager.sceneCount);
        }
    }
}
#endif
