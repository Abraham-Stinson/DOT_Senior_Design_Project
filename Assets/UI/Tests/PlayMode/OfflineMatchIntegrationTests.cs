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
                if (emptyMine)
                {
                    yield return KeyPress(Key.X);
                    Click("p0slot1");
                    yield return KeyPress(Key.D);
                    yield return KeyPress(Key.D);
                    yield return KeyPress(Key.Space);
                    Assert.AreEqual(Page.Mission, ui.Current, "Incomplete collection cannot ready");
                    Assert.IsFalse(ui.View.Item("p0choice2").GetComponent<Button>().IsInteractable());
                    yield return KeyPress(Key.A);
                    yield return KeyPress(Key.A);
                    yield return KeyPress(Key.Space);
                }
                yield return KeyPress(Key.Space);
                Click("advance"); Click("advance");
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
                        ui.Inspect(Command.Choice,3);
                        Click("p0choice2");
                        ui.Inspect(Command.Choice,13);
                        Click("p1choice2");
                    }
                    yield return KeyPress(Key.Space);
                    Assert.IsTrue(ui.IsArmyReady(0));
                    Assert.IsFalse(ui.launch.Busy);
                    yield return KeyPress(Key.Enter);
                }
                else { Click(Command.Difficulty); yield return KeyPress(Key.Space); }
            }
            yield return Until(()=>ui.launch.IsActive,"Additive battle did not load");
            yield return null;
            Assert.AreEqual(mode,ui.launch.Context.Mode);
            Assert.AreEqual(mode==BattleMode.BattleVsAI?1:0,ui.launch.Context.AiDifficulty);
            Assert.AreEqual(2,SceneManager.sceneCount);
            Assert.IsFalse(ui.network.Session.IsAuthenticated);
            Assert.IsTrue(Ship(TerritoryOwner.Blue).GetComponent<CombatTarget>().Hitbox.enabled);
            Assert.IsTrue(Ship(TerritoryOwner.Red).GetComponent<CombatTarget>().Hitbox.enabled);
            yield return null;
            Assert.AreEqual("30/30",Read<TMPro.TextMeshPro>(Ship(TerritoryOwner.Blue).GetComponent<CombatTarget>(),"healthLabel").text);
            Assert.AreEqual("30/30",Read<TMPro.TextMeshPro>(Ship(TerritoryOwner.Red).GetComponent<CombatTarget>(),"healthLabel").text);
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
            int before=Economy.GetGold(team);
            yield return KeyPress(action);
            Assert.IsFalse(placement.IsCarrying,"Dock must not buy");
            Assert.GreaterOrEqual(Economy.GetGold(team),before);
            int index = team == TerritoryOwner.Blue ? (int)slot - (int)Key.Digit1 : (int)slot - (int)Key.Numpad1;
            var next = team == TerritoryOwner.Blue ? Key.D : Key.RightArrow;
            for (int move = 0; move < index; move++) yield return KeyPress(next);
            before=Economy.GetGold(team);
            yield return KeyPress(action);
            Assert.IsTrue(placement.IsCarrying,$"{team} {slot} purchase");
            Assert.That(Economy.GetGold(team),Is.InRange(before-cost,before-cost+2));
            Assert.IsNotEmpty(Nodes(placement),$"{team} {slot} valid nodes");
            Move(zeppelin,choose(Nodes(placement))+Vector2.up*1.1f);
            if (team == TerritoryOwner.Blue && slot == Key.Digit3)
            {
                yield return new WaitForFixedUpdate();
                yield return null;
                yield return null;
                AssertBuildCueClearsCargo(placement);
            }
            yield return KeyPress(action);
            Assert.IsFalse(placement.IsCarrying,$"{team} {slot} placement");
        }

        static Vector2 ClosestToCenter(Vector2[] points) => points.OrderBy(p=>Mathf.Abs(p.x)).First();

        static void AssertBuildCueClearsCargo(BuildingPlacementController placement)
        {
            var canvas=GameObject.Find("Gameplay presentation").GetComponent<RectTransform>();
            var build=canvas.GetComponentsInChildren<TMPro.TMP_Text>().Single(t=>t.text=="BUILD");
            var row=(RectTransform)build.transform.parent;
            var context=(RectTransform)row.parent;
            Assert.That(row.rect.height,Is.InRange(28,36));
            Assert.That(row.rect.width,Is.InRange(110,170));
            var cargo=(Bounds)typeof(BuildingPlacementController).GetMethod("CarryBounds",Private).Invoke(placement,null);
            Vector2 Local(Vector3 world) => canvas.rect.min + Vector2.Scale(canvas.rect.size,Camera.main.WorldToViewportPoint(world));
            var min=Local(cargo.min);
            var max=Local(cargo.max);
            var obstacle=Rect.MinMaxRect(min.x,min.y,max.x,max.y);
            var cue=new Rect(context.anchoredPosition-context.sizeDelta*.5f,context.sizeDelta);
            Assert.IsFalse(cue.Overlaps(obstacle),"Commands must clear the Zeppelin, rope, cargo and captured node");
            Assert.IsTrue(canvas.rect.Contains(cue.min) && canvas.rect.Contains(cue.max));
        }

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
                Assert.AreEqual(BattleCards.Starters,ui.launch.Context.RedLoadout);
            yield return BuyAndPlace(TerritoryOwner.Blue,Key.Digit3,45,ClosestToCenter);
            var cannon=CannonTower.ActiveTowers.Single();
            yield return Until(()=>cannon.GetComponent<BuildingConstruction>().Completed,"Construction");
            Move(Zeppelin(TerritoryOwner.Blue),cannon.DockPoint.position);
            yield return KeyPress(Key.Space);
            var dock=Zeppelin(TerritoryOwner.Blue).GetComponent<ZeppelinTowerController>();
            Assert.IsTrue(dock.IsDocked);
            yield return KeyPress(Key.Space);
            Assert.IsFalse(dock.IsDocked);
            Assert.Greater(cannon.CooldownRemaining,0f);
            yield return Until(()=>Economy.GetGold(TerritoryOwner.Red)>redGold,"Opponent passive income");
        }

        [UnityTest] public IEnumerator R1CannonConstructionAndContextUseThePurchasedTeamArt()
        {
            yield return Launch(BattleMode.LocalPvP);
            yield return BuyAndPlace(TerritoryOwner.Blue,Key.Digit1,20,
                nodes => ClosestToCenter(nodes.Where(node => node.y > -2.4f).ToArray()));
            yield return BuyAndPlace(TerritoryOwner.Red,Key.Numpad1,20,
                nodes => ClosestToCenter(nodes.Where(node => node.y > -2.4f).ToArray()));
            yield return Until(() => TerritorySource.ActiveSources.Count(source =>
                Mathf.Approximately(source.Radius,2.25f)) == 2,"both territories expanded to flat ground");
            Vector2 FlatNode(Vector2[] nodes) => ClosestToCenter(nodes.Where(node =>
                Mathf.Abs(node.y + 1.515625f) < .03f).ToArray());
            yield return BuyAndPlace(TerritoryOwner.Blue,Key.Digit3,45,FlatNode);
            yield return BuyAndPlace(TerritoryOwner.Red,Key.Numpad3,45,FlatNode);
            var blue = CannonTower.ActiveTowers.Single(t => t.Owner == TerritoryOwner.Blue);
            var red = CannonTower.ActiveTowers.Single(t => t.Owner == TerritoryOwner.Red);
            var construction = red.GetComponent<BuildingConstruction>();
            var redBody = red.transform.Find("R1 Body").GetComponent<SpriteRenderer>();
            Assert.AreEqual("CannonTower_Lv1_Red_Body",redBody.sprite.name);
            Assert.AreEqual("CannonTower_Lv1_Blue_Body",blue.transform.Find("R1 Body").GetComponent<SpriteRenderer>().sprite.name);
            Assert.IsFalse(construction.Completed);
            Assert.Less(redBody.color.a,1);
            Assert.IsFalse(red.TryOccupy(TerritoryOwner.Red));
            yield return Until(() => construction.Completed && blue.GetComponent<BuildingConstruction>().Completed,"both R1 towers constructed");
            Assert.That(redBody.color.a,Is.EqualTo(1).Within(.001));
            Move(Zeppelin(TerritoryOwner.Blue),blue.DockPoint.position);
            Move(Zeppelin(TerritoryOwner.Red),red.DockPoint.position);
            yield return null;
            var blueControl = Zeppelin(TerritoryOwner.Blue).GetComponent<ZeppelinTowerController>();
            var redControl = Zeppelin(TerritoryOwner.Red).GetComponent<ZeppelinTowerController>();
            Assert.AreEqual(blue.transform,blueControl.Focus);
            Assert.AreEqual(red.transform,redControl.Focus);
            yield return KeyPress(Key.Space);
            yield return KeyPress(Key.Enter);
            Assert.IsTrue(blueControl.IsDocked);
            Assert.IsTrue(redControl.IsDocked);
            yield return Until(() => Read<System.Collections.Generic.List<SpriteRenderer>>(blue,"trajectoryArrows")
                .Any(arrow => arrow.gameObject.activeInHierarchy),"R1 live trajectory");
            yield return KeyPress(Key.Space);
            yield return KeyPress(Key.Enter);
            Assert.IsFalse(blueControl.IsDocked);
            Assert.IsFalse(redControl.IsDocked);

            Economy.AddGold(TerritoryOwner.Blue,200);
            Economy.AddGold(TerritoryOwner.Red,200);
            var blueBody = blue.transform.Find("R1 Body").GetComponent<SpriteRenderer>();
            for (int level=2; level<=3; level++)
            {
                Move(Zeppelin(TerritoryOwner.Blue),blue.DockPoint.position);
                Move(Zeppelin(TerritoryOwner.Red),red.DockPoint.position);
                yield return KeyPress(Key.LeftShift);
                yield return KeyPress(Key.RightShift);
                Assert.AreEqual(level,blue.CurrentLevel);
                Assert.AreEqual(level,red.CurrentLevel);
                Assert.IsTrue(blueBody.enabled && redBody.enabled);
                Assert.AreEqual("CannonTower_Lv1_Red_Body",redBody.sprite.name);
                Assert.AreEqual("R1 Muzzle",blue.Muzzle.name);
                Time.timeScale=6f;
                yield return Until(() => blue.CooldownRemaining <= 0 && red.CooldownRemaining <= 0,"upgraded cannon cooldowns");
                Time.timeScale=1f;
                yield return KeyPress(Key.Space);
                yield return KeyPress(Key.Enter);
                Assert.IsTrue(blueControl.IsDocked && redControl.IsDocked);
                yield return KeyPress(Key.Space);
                yield return KeyPress(Key.Enter);
                Assert.IsFalse(blueControl.IsDocked || redControl.IsDocked);
            }
        }

        [UnityTest] public IEnumerator PhotoshopShieldsInRealLocalPvpKeepBothTeamsAndActiveUpgrade()
        {
            yield return Launch(BattleMode.LocalPvP,true);
            foreach (var team in new[] { TerritoryOwner.Blue, TerritoryOwner.Red })
                yield return BuyAndPlace(team,team == TerritoryOwner.Blue ? Key.Digit1 : Key.Numpad1,20,
                    nodes => ClosestToCenter(nodes.Where(node => node.y > -2.4f).ToArray()));
            yield return Until(() => TerritorySource.ActiveSources.Count(source =>
                Mathf.Approximately(source.Radius,2.25f)) == 2,"both territories expanded to flat ground");
            Vector2 FlatNode(Vector2[] nodes) => ClosestToCenter(nodes.Where(node =>
                Mathf.Abs(node.y + 1.515625f) < .03f).ToArray());
            yield return BuyAndPlace(TerritoryOwner.Blue,Key.Digit4,45,FlatNode);
            yield return BuyAndPlace(TerritoryOwner.Red,Key.Numpad4,45,FlatNode);
            var towers=ShieldTower.ActiveTowers.OrderBy(tower => tower.Owner).ToArray();
            Assert.AreEqual(2,towers.Length);
            yield return Until(() => towers.All(tower => tower.GetComponent<BuildingConstruction>().Completed),"both Shield Towers constructed");
            foreach (var tower in towers)
            {
                var team=tower.Owner;
                Assert.AreEqual("ShieldTower_Lv1_"+team+"_Base",tower.transform.Find("PS Base").GetComponent<SpriteRenderer>().sprite.name);
                Move(Zeppelin(team),tower.DockPoint.position);
                Economy.AddGold(team,150);
            }
            yield return KeyPress(Key.Space);
            yield return KeyPress(Key.Enter);
            yield return Hold(.22f,Key.W,Key.UpArrow);
            yield return KeyPress(Key.Space);
            yield return KeyPress(Key.Enter);
            Assert.IsTrue(towers.All(tower => tower.RemainingLayers==2));
            var blueLayers=Read<System.Collections.Generic.List<ShieldLayer>>(towers[0],"layers");
            Assert.IsTrue(blueLayers[0].TryBreak());
            for (int level=2;level<=3;level++)
            {
                yield return KeyPress(Key.LeftShift);
                yield return KeyPress(Key.RightShift);
                Assert.IsTrue(towers.All(tower => tower.CurrentLevel==level));
                Assert.AreEqual(level,towers[0].RemainingLayers);
                Assert.AreEqual(level+1,towers[1].RemainingLayers);
                Assert.IsFalse(blueLayers[0].gameObject.activeSelf);
            }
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
            yield return Until(()=>TerritorySource.ActiveSources.Any(s=>s.Owner==TerritoryOwner.Blue && Mathf.Approximately(s.Radius,2.25f)), "Balloon territory grows");
            var blueTerritory=TerritorySource.ActiveSources.Where(s=>s.Owner==TerritoryOwner.Blue).ToArray();
            Assert.AreEqual(2,blueTerritory.Length);
            Vector2 between=(blueTerritory[0].Center+blueTerritory[1].Center)*.5f;
            Assert.IsTrue(blueTerritory.All(source=>source.Contains(between)),"Fixture must contain a real overlap");
            yield return new WaitForSecondsRealtime(.12f);
            var mask=GameObject.Find("Blue territory union").GetComponent<SpriteRenderer>();
            Vector2 pixel=(between-(Vector2)mask.transform.position)*mask.sprite.pixelsPerUnit;
            Assert.That(mask.sprite.texture.GetPixel((int)pixel.x,(int)pixel.y).a,Is.EqualTo(24f/255).Within(.008f));
            Assert.Less(mask.sortingOrder,GameObject.Find("SeaVisual").GetComponent<SpriteRenderer>().sortingOrder);
            Assert.Less(mask.sortingOrder,Object.FindFirstObjectByType<DestructibleTerrain>().GetComponent<SpriteRenderer>().sortingOrder);
            yield return BuyAndPlace(TerritoryOwner.Blue,Key.Digit2,15,ClosestToCenter);
            var mine=Object.FindFirstObjectByType<MiningCamp>();
            Assert.IsNotNull(mine);
            Assert.IsTrue(GoldDeposit.ActiveDeposits.Count < 3);
            Assert.AreEqual(60,Economy.IncomePerMinute(TerritoryOwner.Blue),"Unfinished mine must not add production");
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
            Assert.AreEqual(120,Economy.IncomePerMinute(TerritoryOwner.Blue));
            yield return BuyAndPlace(TerritoryOwner.Blue,Key.Digit3,45,ClosestToCenter);
            yield return BuyAndPlace(TerritoryOwner.Red,Key.Numpad4,45,ClosestToCenter);
            Assert.IsFalse(Object.FindFirstObjectByType<BattleFieldHud>().pausePanel.activeInHierarchy);
            var cannon=CannonTower.ActiveTowers.Single(c=>c.Owner==TerritoryOwner.Blue);
            var shield=ShieldTower.ActiveTowers.Single(s=>s.Owner==TerritoryOwner.Red);
            yield return Until(()=>shield.GetComponent<BuildingConstruction>().Completed,"Shield construction");
            Move(Zeppelin(TerritoryOwner.Red),shield.DockPoint.position);
            yield return KeyPress(Key.Enter);
            var redDock=Zeppelin(TerritoryOwner.Red).GetComponent<ZeppelinTowerController>();
            Assert.IsTrue(redDock.IsDocked);
            yield return KeyPress(Key.Enter);
            Assert.IsFalse(redDock.IsDocked);
            Assert.AreEqual(2,shield.RemainingLayers);
            Time.timeScale=1f;
            Move(Zeppelin(TerritoryOwner.Blue),cannon.DockPoint.position);
            yield return KeyPress(Key.Space);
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
            yield return KeyPress(Key.Space);
            Assert.IsTrue(blueDock.IsDocked);
            PlaceTargetInLine(target,cannon);
            yield return KeyPress(Key.Space);
            yield return Until(()=>target.Health.CurrentHealth==12,"Direct hit should deal 5 damage to the upgraded building");
            CollectionAssert.AreEqual(terrain,TerrainState());
            Time.timeScale=1;
            Move(Zeppelin(TerritoryOwner.Blue),mine.transform.position);
            int last=Economy.GetGold(TerritoryOwner.Blue);
            int refunds=0;
            void RecordRefund(TerritoryOwner team,int amount)
            {
                if (team!=TerritoryOwner.Blue) return;
                if (amount-last==7) refunds++;
                last=amount;
            }
            Economy.GoldChanged+=RecordRefund;
            yield return Hold(1.7f,Key.X);
            Economy.GoldChanged-=RecordRefund;
            Assert.AreEqual(1,refunds);
            Assert.IsTrue(!mine || !mine.isActiveAndEnabled);
            Assert.AreEqual(60,Economy.IncomePerMinute(TerritoryOwner.Blue));
        }

        [UnityTest] public IEnumerator ConstructionAndSaleUseRealPlacementAndSingleRefund()
        {
            yield return Launch(BattleMode.LocalPvP);
            yield return BuyAndPlace(TerritoryOwner.Blue,Key.Digit3,45,ClosestToCenter);
            var tower = CannonTower.ActiveTowers.Single();
            var construction = tower.GetComponent<BuildingConstruction>();
            var health = tower.GetComponent<CombatHealth>();
            var source = tower.GetComponent<TerritorySource>();
            Assert.IsFalse(construction.Completed);
            Assert.That(health.CurrentHealth,Is.InRange(1,14));
            Assert.Less(source.Radius,1.5f);
            Assert.IsFalse(tower.TryOccupy(TerritoryOwner.Blue));
            yield return Until(()=>health.CurrentHealth>=5,"Built HP");
            Assert.IsTrue(health.ApplyDamage(3));
            yield return Until(()=>construction.Completed,"Construction completes");
            Assert.AreEqual(12,health.CurrentHealth);
            Assert.AreEqual(1.5f,source.Radius);

            Move(Zeppelin(TerritoryOwner.Blue),tower.DockPoint.position);
            int refunds = 0, previous = Economy.GetGold(TerritoryOwner.Blue);
            void GoldChanged(TerritoryOwner team,int value)
            {
                if (team!=TerritoryOwner.Blue) return;
                if (value-previous==22) refunds++;
                previous=value;
            }
            Economy.GoldChanged += GoldChanged;
            yield return Hold(.3f, Key.X);
            Assert.AreEqual(0,refunds);
            Assert.IsTrue(tower.isActiveAndEnabled);
            yield return Hold(1.7f,Key.X);
            Assert.AreEqual(1,refunds);
            Assert.IsEmpty(CannonTower.ActiveTowers);
            yield return Hold(.2f,Key.X);
            Assert.AreEqual(1,refunds);
            Economy.GoldChanged -= GoldChanged;
            yield return BuyAndPlace(TerritoryOwner.Blue,Key.Digit3,45,ClosestToCenter);
            var unfinished = CannonTower.ActiveTowers.Single();
            Assert.IsFalse(unfinished.GetComponent<BuildingConstruction>().Completed);
            Assert.IsTrue(unfinished.GetComponent<CombatHealth>().ApplyDamage(30));
            Assert.IsEmpty(CannonTower.ActiveTowers);
        }

        [UnityTest] public IEnumerator PhotoshopBalloonsCompleteTheRealLifecycleForBothTeams()
        {
            yield return Launch(BattleMode.LocalPvP);
            foreach (var team in new[] { TerritoryOwner.Blue, TerritoryOwner.Red })
            {
                var red=team==TerritoryOwner.Red;
                var action=red ? Key.Enter : Key.Space;
                var placement=Placement(team);
                var pilot=Zeppelin(team);
                Move(pilot,Ship(team).transform.position+Vector3.up*.52f);
                yield return KeyPress(action);
                Assert.IsTrue(placement.ShopOpen);
                int before=Economy.GetGold(team);
                yield return KeyPress(action);
                Assert.That(Economy.GetGold(team),Is.InRange(before-20,before-18));
                Assert.IsTrue(placement.IsCarrying);
                var preview=Read<GameObject>(placement,"preview");
                var carried=preview.GetComponentsInChildren<SpriteRenderer>();
                Assert.AreEqual(4,carried.Length);
                Assert.IsTrue(carried.All(part => part.sprite.name.StartsWith("TerritoryBalloon_"+team+"_")));
                Assert.IsFalse(TerritorySource.ActiveSources.Any(source => source.GetComponent<TerritoryBalloonArt>() && source.Owner==team));
                Move(pilot,ClosestToCenter(Nodes(placement).Where(node=>node.y>-2.4f).ToArray())+Vector2.up*1.1f);
                yield return KeyPress(action);
                Assert.IsFalse(placement.IsCarrying);
                var balloon=TerritorySource.ActiveSources.Single(source=>source.Owner==team && source.GetComponent<TerritoryBalloonArt>());
                var construction=balloon.GetComponent<BuildingConstruction>();
                var target=balloon.GetComponent<CombatTarget>();
                var parts=balloon.transform.Find("ArtRoot").GetComponentsInChildren<SpriteRenderer>();
                Assert.AreEqual(4,parts.Length);
                Assert.IsTrue(parts.All(part => part.sprite.name.StartsWith("TerritoryBalloon_"+team+"_") &&
                    part.sprite.pixelsPerUnit==400 && part.color.a<1));
                Assert.Less(balloon.Radius,2.25f);
                Assert.IsFalse(target.AllowsInteraction);
                Assert.IsNull(balloon.GetComponent<BuildingUpgrade>());
                Assert.AreEqual(new Vector2(.35f,.45f),target.Hitbox.size);
                Assert.IsNull(balloon.transform.Find("CombatHealthBar"));
                yield return Until(()=>construction.Completed,"Balloon construction");
                Assert.AreEqual(5,target.Health.CurrentHealth);
                Assert.AreEqual(2.25f,balloon.Radius);
            }
            foreach (var team in new[] { TerritoryOwner.Blue, TerritoryOwner.Red })
                yield return BuyAndPlace(team,team == TerritoryOwner.Blue ? Key.Digit3 : Key.Numpad3,45,ClosestToCenter);
            foreach (var cannon in CannonTower.ActiveTowers.OrderBy(tower=>tower.Owner).ToArray())
            {
                var target=TerritorySource.ActiveSources.Single(source=>source.Owner!=cannon.Owner &&
                    source.GetComponent<TerritoryBalloonArt>()).GetComponent<CombatTarget>();
                yield return Until(()=>cannon.GetComponent<BuildingConstruction>().Completed,"Cannon construction");
                var action=cannon.Owner==TerritoryOwner.Blue ? Key.Space : Key.Enter;
                Move(Zeppelin(cannon.Owner),cannon.DockPoint.position);
                yield return KeyPress(action);
                PlaceTargetInLine(target,cannon);
                yield return KeyPress(action);
                yield return Until(()=>!target || !target.isActiveAndEnabled,"Enemy cannon destroyed the balloon");
            }
            Assert.IsFalse(TerritorySource.ActiveSources.Any(source=>source.GetComponent<TerritoryBalloonArt>()));
        }

        [UnityTest] public IEnumerator BalloonIsNeverInteractiveAndEnemyRoundsStillDestroyIt()
        {
            yield return Launch(BattleMode.LocalPvP);
            yield return BuyAndPlace(TerritoryOwner.Blue,Key.Digit1,20,
                nodes=>nodes.Where(n=>n.y>-2.4f).OrderBy(n=>Mathf.Abs(n.x)).First());
            var balloon=TerritorySource.ActiveSources.Single(source=>source.Owner==TerritoryOwner.Blue &&
                source.GetComponent<BuildingConstruction>());
            var building=balloon.GetComponent<BuildingConstruction>();
            var target=balloon.GetComponent<CombatTarget>();
            Assert.IsFalse(building.Completed);
            Assert.IsNull(balloon.transform.Find("CombatHealthBar"));
            yield return Until(()=>building.Completed,"Balloon construction");
            Assert.AreEqual(5,target.Health.CurrentHealth);
            float originalRadius=balloon.Radius;
            Move(balloon.transform,new Vector2(-4.6f,1.4f));
            Move(Zeppelin(TerritoryOwner.Blue),balloon.Center);
            yield return null;
            yield return null;
            var player=Zeppelin(TerritoryOwner.Blue).GetComponent<ZeppelinTowerController>();
            Assert.IsNull(Read<Transform>(player,"focus"));
            Assert.IsNull(balloon.transform.Find("CombatHealthBar"));
            Assert.IsNull(balloon.transform.Find("World feedback/Focus halo"));
            var sell=typeof(BuildingConstruction).GetMethod("TrySell",Private);
            Assert.IsFalse((bool)sell.Invoke(building,new object[]{TerritoryOwner.Blue,Economy,balloon.Center,2f}));
            int gold=Economy.GetGold(TerritoryOwner.Blue);
            yield return Hold(1.7f,Key.X);
            Assert.IsTrue(balloon && balloon.isActiveAndEnabled);
            Assert.That(Economy.GetGold(TerritoryOwner.Blue),Is.InRange(gold,gold+3));
            Assert.IsTrue(target.Health.ApplyDamage(1));
            Assert.AreEqual(4,target.Health.CurrentHealth);
            Assert.IsNull(balloon.transform.Find("CombatHealthBar"));
            Assert.AreEqual(originalRadius,balloon.Radius);

            yield return BuyAndPlace(TerritoryOwner.Blue,Key.Digit3,45,ClosestToCenter);
            var friendly=CannonTower.ActiveTowers.Single();
            yield return Until(()=>friendly.GetComponent<BuildingConstruction>().Completed,"Friendly tower construction");
            Move(friendly.transform,balloon.Center+Vector2.right*.42f-((Vector2)friendly.DockPoint.position-(Vector2)friendly.transform.position));
            Move(Zeppelin(TerritoryOwner.Blue),balloon.Center);
            yield return null;
            yield return null;
            Assert.AreEqual(friendly.transform,Read<Transform>(player,"focus"));
            yield return KeyPress(Key.Space);
            Assert.IsTrue(player.IsDocked);
            yield return KeyPress(Key.X);

            yield return BuyAndPlace(TerritoryOwner.Red,Key.Numpad3,45,ClosestToCenter);
            var enemy=CannonTower.ActiveTowers.Single(tower=>tower.Owner==TerritoryOwner.Red);
            yield return Until(()=>enemy.GetComponent<BuildingConstruction>().Completed,"Enemy tower construction");
            Move(Zeppelin(TerritoryOwner.Red),enemy.DockPoint.position);
            yield return KeyPress(Key.Enter);
            PlaceTargetInLine(target,enemy);
            yield return KeyPress(Key.Enter);
            yield return Until(()=>!balloon || !balloon.isActiveAndEnabled,"Red cannon destroys the balloon");
            Assert.IsFalse(TerritorySource.ActiveSources.Contains(balloon));
        }

        [UnityTest] public IEnumerator ActualPlayerCannonFireEndsAdditiveLocalMatchAndReplayResets()
        {
            yield return Launch(BattleMode.LocalPvP);
            var scene=SceneManager.GetSceneByName("Level_01");
            var ground=Object.FindFirstObjectByType<DestructibleTerrain>();
            var intact=ground.Mask.Checksum();
            yield return BuyAndPlace(TerritoryOwner.Blue,Key.Digit3,45,ClosestToCenter);
            var cannon=CannonTower.ActiveTowers.Single();
            yield return Until(()=>cannon.GetComponent<BuildingConstruction>().Completed,"Construction");
            // Position the existing target ship in a repeatable range. Damage is from actual player-fired rounds.
            PlaceTargetInLine(Ship(TerritoryOwner.Red).GetComponent<CombatTarget>(),cannon);
            Time.timeScale=6f;
            for(int shot=1;shot<=6;shot++)
            {
                yield return Until(()=>cannon.CooldownRemaining<=0f,"Cannon cooldown",6);
                Move(Zeppelin(TerritoryOwner.Blue),cannon.DockPoint.position);
                yield return KeyPress(Key.Space);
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
            yield return Until(()=>cannon.GetComponent<BuildingConstruction>().Completed,"Construction");
            Move(Zeppelin(TerritoryOwner.Blue),cannon.DockPoint.position);
            yield return KeyPress(Key.Space);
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
