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

        IEnumerator BuyAndPlace(TerritoryOwner team,Key slot,int cost,Func<Vector2[],Vector2> choose,
            Func<BuildingPlacementController,Vector2,IEnumerator> inspectCarry=null)
        {
            var placement=Placement(team);
            var zeppelin=Zeppelin(team);
            Move(zeppelin,Read<Transform>(placement,"ship").position+Vector3.up*.52f);
            var action=team==TerritoryOwner.Blue?Key.Space:Key.Enter;
            int before=Economy.GetGold(team);
            yield return KeyPress(action);
            yield return Until(()=>placement.ShopOpen,"Tender docks and opens the shop");
            Assert.IsFalse(placement.IsCarrying,"Dock must not buy");
            Assert.GreaterOrEqual(Economy.GetGold(team),before);
            int index = team == TerritoryOwner.Blue ? (int)slot - (int)Key.Digit1 : (int)slot - (int)Key.Numpad1;
            var next = team == TerritoryOwner.Blue ? Key.D : Key.RightArrow;
            for (int move = 0; move < index; move++) yield return KeyPress(next);
            before=Economy.GetGold(team);
            yield return KeyPress(action);
            Assert.IsTrue(placement.IsCarrying,$"{team} {slot} purchase");
            Assert.That(Economy.GetGold(team),Is.InRange(before-cost,before-cost+2));
            yield return WaitForShipDeparture(zeppelin);
            Assert.IsNotEmpty(Nodes(placement),$"{team} {slot} valid nodes");
            Vector2 point=choose(Nodes(placement));
            if (inspectCarry != null) yield return inspectCarry(placement,point);
            Move(zeppelin,point+Vector2.up*1.1f);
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
            CheckBerth(TerritoryOwner.Blue,false);
            CheckBerth(TerritoryOwner.Red,false);
            var redSpawn=Zeppelin(TerritoryOwner.Red).position;
            var blueSpawn=Zeppelin(TerritoryOwner.Blue).position;
            yield return Hold(.48f,Key.D,Key.RightArrow);
            Assert.Greater(Zeppelin(TerritoryOwner.Blue).position.x,blueSpawn.x);
            Assert.IsTrue(Zeppelin(TerritoryOwner.Blue).GetComponent<ZeppelinLocalInput>().enabled);
            Assert.IsFalse(Zeppelin(TerritoryOwner.Red).GetComponent<ZeppelinLocalInput>().enabled);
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

        static SpriteRenderer PlacementMarker(BuildingPlacementController placement,Vector2 point) =>
            placement.GetComponentsInChildren<SpriteRenderer>()
                .SingleOrDefault(marker=>marker.transform.parent.name=="PlacementNode" &&
                    Vector2.Distance(marker.transform.parent.position,point)<.01f);

        [UnityTest] public IEnumerator PhotoshopPlacementNodesFollowBothPlayersAndKeepCaptureRules()
        {
            yield return Launch(BattleMode.LocalPvP,true);
            foreach (var team in new[]{TerritoryOwner.Blue,TerritoryOwner.Red})
            {
                bool blue=team==TerritoryOwner.Blue;
                yield return BuyAndPlace(team,blue?Key.Digit1:Key.Numpad1,20,
                    points=>ClosestToCenter(points.Where(p=>p.y>-2.4f).ToArray()),
                    (placement,point)=>CheckPlacementMarker(team,placement,point,"Air"));
                yield return Until(()=>TerritorySource.ActiveSources.Any(s=>s.Owner==team &&
                    Mathf.Approximately(s.Radius,2.25f)),"Balloon territory completed");
                yield return BuyAndPlace(team,blue?Key.Digit2:Key.Numpad2,15,ClosestToCenter,
                    (placement,point)=>CheckPlacementMarker(team,placement,point,"Gold"));
                yield return BuyAndPlace(team,blue?Key.Digit3:Key.Numpad3,45,ClosestToCenter,
                    (placement,point)=>CheckPlacementMarker(team,placement,point,"Ground"));
                Time.timeScale=4;
                yield return Until(()=>Economy.GetGold(team)>=45,"Income for Shield purchase",12);
                Time.timeScale=1;
                // This fixture needs a second buildable footprint after the mine and cannon occupy the shore.
                AddGroundingTerritory(team, blue ? -3.25f : 3.25f);
                yield return BuyAndPlace(team,blue?Key.Digit4:Key.Numpad4,45,ClosestToCenter,
                    (placement,point)=>CheckPlacementMarker(team,placement,point,"GroundShield"));
                Assert.IsTrue(ShieldTower.ActiveTowers.Any(tower=>tower.Owner==team));
            }
        }

        IEnumerator CheckPlacementMarker(TerritoryOwner team,BuildingPlacementController placement,
            Vector2 point,string context)
        {
            string spriteKind=context=="GroundShield"?"Ground":context;
            string spriteName="PlacementNode_"+spriteKind;
            var marker=PlacementMarker(placement,point);
            Assert.IsNotNull(marker);
            Assert.AreEqual(spriteName,marker.sprite.name);
            Assert.AreEqual(400,marker.sprite.pixelsPerUnit);
            Assert.AreEqual(spriteKind=="Air"?new Vector2(95,95):new Vector2(112,14),marker.sprite.pivot);
            float restScale=marker.transform.localScale.x;
            yield return new WaitForSeconds(.22f);
            Assert.AreNotEqual(restScale,marker.transform.localScale.x,"Uncaptured marker pulses");
            Assert.That(marker.color.r,Is.EqualTo(marker.color.g));

            if (spriteKind=="Air")
            {
                var enemy=new GameObject("QA contested air territory").AddComponent<TerritorySource>();
                SceneManager.MoveGameObjectToScene(enemy.gameObject,placement.gameObject.scene);
                enemy.transform.position=point+Vector2.up*.7f;
                enemy.Configure(team==TerritoryOwner.Blue?TerritoryOwner.Red:TerritoryOwner.Blue,.75f);
                Move(Zeppelin(team),point+Vector2.up*1.1f);
                yield return Until(()=>PlacementMarker(placement,point)?.sprite.name=="PlacementNode_Invalid",
                    "Contested candidate should show the shared red X");
                yield return KeyPress(team==TerritoryOwner.Blue?Key.Space:Key.Enter);
                Assert.IsTrue(placement.IsCarrying,"The contested target must reject placement");
                Assert.That(PlacementMarker(placement,point).transform.localScale.x,Is.LessThan(.9f));
                Object.Destroy(enemy.gameObject);
                yield return Until(()=>PlacementMarker(placement,point)?.sprite.name==spriteName,
                    "The valid candidate returns after overlap ends");
            }

            Move(Zeppelin(team),point+Vector2.up*1.1f);
            yield return Until(()=>PlacementMarker(placement,point)?.color.g==1 &&
                PlacementMarker(placement,point)?.color.r<1,"Captured marker is highlighted");
            var preview=Read<GameObject>(placement,"preview");
            yield return Until(()=>preview.transform.localScale.x>.98f &&
                Vector2.Distance(preview.transform.position,point)<.04f,"Captured preview settles on gameplay anchor");
            marker=PlacementMarker(placement,point);
            Assert.That(marker.transform.localScale.x,Is.EqualTo(spriteKind=="Air"?1.27f*.476f/.475f:1.27f).Within(.001f));
            if (spriteKind=="Gold")
            {
                Vector2 foot = preview.transform.TransformPoint(0f, -.30f, 0f);
                var deposit=GoldDeposit.ActiveDeposits.Single(d=>Mathf.Abs(d.Position.x-foot.x)<.01f);
                Assert.That(marker.transform.position.y-foot.y,Is.EqualTo(.30f).Within(.001f));
                Assert.Greater(marker.transform.position.y-.0125f*marker.transform.localScale.y,deposit.Position.y+.275f,
                    "The metadata alpha bounds clear the ore at maximum highlight scale");
            }
            else
            {
                Vector2 anchor = spriteKind == "Air" ? point : preview.transform.TransformPoint(0f, -.45f, 0f);
                Assert.That(Vector2.Distance(marker.transform.position,anchor),Is.LessThan(.001f));
            }
        }

        static SpriteRenderer TerritoryMask(TerritoryOwner team) =>
            GameObject.Find(team+" territory union").GetComponent<SpriteRenderer>();

        static float TerritoryAlpha(TerritoryOwner team,Vector2 world)
        {
            var mask=TerritoryMask(team);
            Vector2 pixel=(world-(Vector2)mask.transform.position)*mask.sprite.pixelsPerUnit;
            return mask.sprite.texture.GetPixel(Mathf.FloorToInt(pixel.x),Mathf.FloorToInt(pixel.y)).a;
        }

        [UnityTest] public IEnumerator TerritoryVisualShowsShipBaselinesBalloonGrowthAndTeamOverlap()
        {
            yield return Launch(BattleMode.LocalPvP);
            var territory=Object.FindFirstObjectByType<TerritorySystem>();
            var view=territory.GetComponent<TerritoryGridView>();
            var blueShip=Ship(TerritoryOwner.Blue).GetComponentInChildren<TerritorySource>();
            var redShip=Ship(TerritoryOwner.Red).GetComponentInChildren<TerritorySource>();
            view.Refresh();
            foreach (var ship in new[]{blueShip,redShip})
            {
                var inward=ship.Owner==TerritoryOwner.Blue?Vector2.right:Vector2.left;
                Assert.That(TerritoryAlpha(ship.Owner,ship.Center),Is.EqualTo(.22f).Within(.008f));
                Assert.That(TerritoryAlpha(ship.Owner,ship.Center+inward*ship.Radius),Is.GreaterThan(.4f));
                Assert.That(TerritoryAlpha(ship.Owner,ship.Center+inward*(ship.Radius+.09f)),Is.GreaterThan(0));
                Assert.AreEqual(TerritoryCoverage.None,territory.GetCoverage(ship.Center+inward*(ship.Radius+.09f)));
                Assert.AreEqual(0,TerritoryAlpha(ship.Owner,ship.Center+inward*(ship.Radius+.25f)));
            }
            Assert.Less(TerritoryMask(TerritoryOwner.Blue).sortingOrder,
                GameObject.Find("SeaVisual").GetComponent<SpriteRenderer>().sortingOrder);
            Assert.Less(TerritoryMask(TerritoryOwner.Red).sortingOrder,
                Object.FindFirstObjectByType<DestructibleTerrain>().GetComponent<SpriteRenderer>().sortingOrder);

            Vector2 Advance(Vector2[] points) =>
                points.OrderBy(p=>Mathf.Abs(p.x)+.4f*Mathf.Abs(p.y-.9f)).First();
            yield return BuyAndPlace(TerritoryOwner.Blue,Key.Digit1,20,Advance);
            var firstBalloon=TerritorySource.ActiveSources.Single(source=>source.Owner==TerritoryOwner.Blue && source!=blueShip);
            var construction=firstBalloon.GetComponent<BuildingConstruction>();
            Vector2 away=((Vector2)firstBalloon.transform.position-blueShip.Center).normalized;
            Vector2 expanded=firstBalloon.Center+away*1.75f;
            Assert.IsFalse(construction.Completed);
            yield return Until(()=>TerritoryAlpha(TerritoryOwner.Blue,expanded)<.01f &&
                firstBalloon.Radius>0,"Early construction leaves the future area clear");
            yield return Until(()=>!construction.Completed && firstBalloon.Radius>1.84f &&
                TerritoryAlpha(TerritoryOwner.Blue,expanded)>.19f,"The rendered territory expands before construction ends");
            yield return Until(()=>construction.Completed,"First balloon construction");
            Vector2 join=(blueShip.Center+firstBalloon.Center)*.5f;
            Assert.IsTrue(blueShip.Contains(join) && firstBalloon.Contains(join));
            Assert.That(TerritoryAlpha(TerritoryOwner.Blue,join),Is.EqualTo(.22f).Within(.008f));

            for (int step=0;step<6;step++)
            {
                var team=step%2==0?TerritoryOwner.Red:TerritoryOwner.Blue;
                yield return BuyAndPlace(team,team==TerritoryOwner.Red?Key.Numpad1:Key.Digit1,20,Advance);
                yield return Until(()=>TerritorySource.ActiveSources.All(source=>
                    !source.TryGetComponent<BuildingConstruction>(out var build) || build.Completed),
                    "Advancing balloon construction");
            }

            view.Refresh();
            Vector2? overlap=null;
            for (float y=0; y<=2.5f && !overlap.HasValue; y+=.1f)
            for (float x=-3; x<=3 && !overlap.HasValue; x+=.1f)
            {
                Vector2 point=new(x,y);
                if (territory.GetCoverage(point)==TerritoryCoverage.Contested &&
                    TerritoryAlpha(TerritoryOwner.Blue,point)>=.21f && TerritoryAlpha(TerritoryOwner.Red,point)>=.21f)
                    overlap=point;
            }
            Assert.IsTrue(overlap.HasValue,"Real balloon territories should overlap above terrain");
            Assert.IsFalse(territory.CanBuildInTerritory(TerritoryOwner.Blue,overlap.Value));
            Assert.IsFalse(territory.CanBuildInTerritory(TerritoryOwner.Red,overlap.Value));
        }

        static Color RenderTerrainPixel(Vector3 world)
        {
            var camera=Camera.main;
            var originalRect=camera.rect;
            var originalTarget=camera.targetTexture;
            var previous=RenderTexture.active;
            var output=RenderTexture.GetTemporary(960,540,24,RenderTextureFormat.ARGB32);
            var pixel=new Texture2D(1,1,TextureFormat.RGB24,false);
            try
            {
                camera.rect=new Rect(0,0,1,1);
                camera.targetTexture=output;
                camera.Render();
                Vector3 screen=camera.WorldToViewportPoint(world);
                RenderTexture.active=output;
                pixel.ReadPixels(new Rect(Mathf.FloorToInt(screen.x*960),Mathf.FloorToInt(screen.y*540),1,1),0,0);
                return pixel.GetPixel(0,0);
            }
            finally
            {
                Object.Destroy(pixel);
                camera.targetTexture=originalTarget;
                camera.rect=originalRect;
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(output);
            }
        }

        [UnityTest] public IEnumerator ArtworkSurfaceTracksSequentialCutsAndSeparatedComponents()
        {
            yield return Launch(BattleMode.LocalPvP);
            var terrain=Object.FindFirstObjectByType<DestructibleTerrain>();
            var body=terrain.transform.Find("Terrain artwork/Terrain Body");
            var surface=body.GetComponent<SpriteRenderer>();
            var visual=terrain.ArtworkVisual;
            var source=terrain.Artwork.Body;
            Assert.IsTrue(terrain.UsesArtwork);
            Assert.AreSame(source,surface.sprite.texture);
            Assert.AreEqual("PirateGame/Terrain Artwork",surface.sharedMaterial.shader.name);
            Assert.IsTrue(surface.sharedMaterial.shader.isSupported);
            Assert.AreEqual(0x3024A2D1u,terrain.Mask.Checksum());
            Assert.AreEqual(new Vector2Int(2048,1024),terrain.Artwork.ArtworkResolution);
            Assert.AreEqual(new Vector2Int(800,352),terrain.Artwork.CollisionResolution);
            Assert.AreEqual(1,terrain.Topology.ComponentCount);
            var back=terrain.transform.Find("Terrain artwork/Back Vegetation").GetComponent<SpriteRenderer>();
            var foreground=terrain.transform.Find("Terrain artwork/Front Vegetation").GetComponent<SpriteRenderer>();
            Assert.AreSame(terrain.Artwork.FrontVegetation,foreground.sprite.texture);
            Assert.That(back.sortingOrder,Is.LessThan(surface.sortingOrder));
            Assert.That(foreground.sortingOrder,Is.GreaterThan(surface.sortingOrder));
            Assert.IsFalse(terrain.GetComponent<SpriteRenderer>().enabled);
            Assert.IsNull(terrain.transform.Find("Foreground grass"));
            Assert.IsNull(terrain.transform.Find("Terrain vine"));
            var island = Object.FindObjectsByType<DestructibleTerrain>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Single(t => t.TerrainId == 2 && t.gameObject.scene == terrain.gameObject.scene);
            typeof(DestructibleTerrain).GetField("artwork", Private).SetValue(island, TerrainArtworkTests.DiagnosticIsland());
            island.transform.position = new Vector3(1.55f, .60f, 0f);
            island.gameObject.SetActive(true);
            uint islandInitial = island.Mask.Checksum();
            Assert.AreEqual(new Vector2Int(192,96),island.Grid.Dimensions);
            Assert.AreNotSame(visual.Visibility,island.ArtworkVisual.Visibility);
            var transparentWorld = island.Grid.ArtworkUVToWorld(new Vector2(.51f,.51f));
            var transparentCell = island.Grid.WorldToCell(transparentWorld);
            Assert.IsTrue(island.Mask.IsSolid(transparentCell.x,transparentCell.y));
            var openSky = RenderTerrainPixel(island.Grid.ArtworkUVToWorld(new Vector2(.51f,.94f)));
            Assert.That(ColorDistance(openSky,RenderTerrainPixel(transparentWorld)),Is.LessThan(.045f),
                "A transparent texel still renders as sky over a solid physical cell");
            var ore=GoldDeposit.ActiveDeposits.OrderBy(d=>Mathf.Abs(d.Position.x)).First();
            var oreCenter=ore.Position;
            var oreContact=ore.GetComponent<TerrainDepositContact>();
            Assert.IsTrue(oreContact.IsEmbedded);
            Assert.That(ore.transform.Find("Visual").localPosition.y,Is.EqualTo(.10f).Within(.001f));
            Vector3 Cell(int x,int y) => terrain.Grid.CellToWorld(new Vector2(x+.5f,y+.5f));
            var background=RenderTerrainPixel(Cell(354,260));
            var bodyPixel=RenderTerrainPixel(Cell(354,219));
            Assert.That(ColorDistance(background,bodyPixel),Is.GreaterThan(.12f));
            Assert.IsFalse(terrain.Mask.IsSolid(353,242));
            Assert.IsTrue(visual.IsVisible(353,242),"The visibility mask does not clip undamaged artwork to the solid silhouette");
            Assert.IsFalse(terrain.Mask.IsSolid(104,156));
            Assert.That(ColorDistance(RenderTerrainPixel(Cell(104,181)),RenderTerrainPixel(Cell(104,156))),
                Is.GreaterThan(.06f),"Back vegetation is visible outside the collision silhouette");

            var surfaceQuery = new SurfaceQuery(Cell(354, 278), 0f, 5f);
            var beforeCut = DynamicSurfaceSolver.FindBelow(terrain, surfaceQuery);
            Assert.IsTrue(beforeCut.Found);
            Assert.Positive(terrain.ApplyDestruction(354,237,33));
            var afterCut = DynamicSurfaceSolver.FindBelow(terrain, surfaceQuery);
            Assert.That(afterCut.Contact.y, Is.LessThan(beforeCut.Contact.y));
            Assert.IsTrue(afterCut.IsContinuationOf(beforeCut));
            Assert.IsFalse(visual.IsVisible(354,231));
            Assert.IsFalse(visual.IsVisible(353,242),"The same circle clips vegetation outside the solid mask");
            Assert.IsTrue(visual.IsVisible(354,201));
            Assert.That(ColorDistance(background,RenderTerrainPixel(Cell(354,219))),Is.LessThan(.045f),
                "URP composites the same sky through the cut");

            Assert.Positive(terrain.ApplyDestruction(319,225,26));
            Assert.IsFalse(visual.IsVisible(354,231));
            Assert.IsFalse(visual.IsVisible(319,217));
            Assert.Zero(terrain.ApplyDestruction(319,225,26));

            for (int y=25;y<=190;y+=55) Assert.Positive(terrain.ApplyDestruction(354,y,30));
            Assert.AreEqual(2,terrain.Topology.ComponentCount);
            Assert.AreNotEqual(terrain.Topology.GetComponentId(325,100),terrain.Topology.GetComponentId(480,100));
            Assert.AreEqual(SurfaceStatus.NoSurface, DynamicSurfaceSolver.FindBelow(terrain, surfaceQuery).Status);
            var leftFragment = DynamicSurfaceSolver.FindBelow(terrain, new SurfaceQuery(Cell(280, 278), .4f, 5f));
            var rightFragment = DynamicSurfaceSolver.FindBelow(terrain, new SurfaceQuery(Cell(430, 278), .4f, 5f));
            Assert.IsTrue(leftFragment.Found && rightFragment.Found);
            Assert.IsFalse(leftFragment.IsContinuationOf(rightFragment));
            Assert.IsTrue(visual.IsVisible(386,135));
            Assert.IsFalse(visual.IsVisible(354,135));
            Assert.IsTrue(visual.IsVisible(80,130));
            Assert.AreEqual(islandInitial,island.Mask.Checksum());
            Assert.IsTrue(island.ArtworkVisual.IsVisible(95,50));
            Assert.AreSame(source,surface.sprite.texture);
            Assert.Less(TerritoryMask(TerritoryOwner.Blue).sortingOrder,surface.sortingOrder);
            Assert.Positive(terrain.ApplyDestruction(400,235,22));
            Assert.That(ore.Phase,Is.EqualTo(DepositPhase.Falling));
            Assert.IsFalse(oreContact.IsEmbedded);
            yield return Until(() => ore.IsAvailable && ore.Position.y < oreCenter.y - .15f,
                "Ore settles below its previous artwork-backed contact");
            Assert.IsTrue(oreContact.IsEmbedded);
        }

        static float ColorDistance(Color a, Color b) =>
            new Vector3(a.r - b.r, a.g - b.g, a.b - b.b).magnitude;

        static TerritorySource AddGroundingTerritory(TerritoryOwner team, float x)
        {
            var source = new GameObject($"QA {team} terrain coverage").AddComponent<TerritorySource>();
            SceneManager.MoveGameObjectToScene(source.gameObject, SceneManager.GetSceneByName("Level_01"));
            source.transform.position = new Vector3(x, -1.65f);
            source.Configure(team, 3.05f);
            return source;
        }

        static Vector2 NearX(Vector2[] nodes, float x) =>
            nodes.OrderBy(point => Mathf.Abs(point.x - x)).ThenByDescending(point => point.y).First();

        static float SurfaceAngle(Transform groundObject) => Mathf.DeltaAngle(0f, groundObject.eulerAngles.z);

        static GoldDeposit Resource(int id) =>
            Object.FindObjectsByType<GoldDeposit>(FindObjectsSortMode.None).Single(gold => gold.DepositId == id);

        static int CutAt(DestructibleTerrain field, Vector2 point, int radius)
        {
            Vector2 cell = (point - (Vector2)field.transform.position) * TerrainMask.PixelsPerUnit;
            return field.ApplyDestruction(Mathf.FloorToInt(cell.x), Mathf.FloorToInt(cell.y), radius);
        }

        static void CutMiningBench(DestructibleTerrain field, Vector2 point, int radius)
        {
            // Overlap five normal cuts to leave enough flat width for a camp at the bottom.
            for (int i = -2; i <= 2; i++)
                Assert.Positive(CutAt(field, point + Vector2.right * (.20f * i), radius));
        }

        IEnumerator BuyMineToCarry(TerritoryOwner team)
        {
            var action = team == TerritoryOwner.Blue ? Key.Space : Key.Enter;
            var placement = Placement(team);
            var tender = Zeppelin(team);
            Move(tender, Ship(team).transform.position + Vector3.up * .52f);
            yield return KeyPress(action);
            yield return Until(() => placement.ShopOpen, "Ship opens the shop");
            yield return KeyPress(team == TerritoryOwner.Blue ? Key.D : Key.RightArrow);
            yield return KeyPress(action);
            Assert.IsTrue(placement.IsCarrying);
            yield return WaitForShipDeparture(tender);
        }

        [UnityTest] public IEnumerator DynamicGoldFollowsCutsCampReleaseNewTerritoryAndReplay()
        {
            yield return Launch(BattleMode.LocalPvP);
            var scene = SceneManager.GetSceneByName("Level_01");
            var field = Object.FindObjectsByType<DestructibleTerrain>(FindObjectsSortMode.None).Single(t => t.TerrainId == 1);
            var center = Resource(2);
            var original = Enumerable.Range(1, 3).Select(Resource)
                .ToDictionary(d => d.DepositId, d => (d.Position, d.transform.rotation, d.TerrainId, d.ComponentId));
            Assert.AreEqual(3, GoldDeposit.ActiveDeposits.Count);
            Assert.That(center.InitialTerrainId, Is.EqualTo(field.TerrainId));
            Assert.That(center.InitialRotation, Is.EqualTo(Quaternion.identity));
            Vector2 start = center.Position;
            var territory = AddGroundingTerritory(TerritoryOwner.Blue, 0f);
            yield return BuyMineToCarry(TerritoryOwner.Blue);
            var placement = Placement(TerritoryOwner.Blue);
            Assert.IsTrue(Nodes(placement).Any(p => Mathf.Abs(p.x - start.x) < .1f));

            Assert.Positive(CutAt(field, start + Vector2.right * .18f, 3));
            Assert.That(center.Phase, Is.EqualTo(DepositPhase.Grounded));
            Assert.That(center.Position, Is.EqualTo(start));
            Assert.Positive(CutAt(field, start, 35));
            Assert.That(center.Phase, Is.EqualTo(DepositPhase.Falling));
            Assert.That(center.Position, Is.EqualTo(start), "Terrain callback must not teleport the resource");
            Assert.IsFalse(GoldDeposit.ActiveDeposits.Contains(center));
            Move(Zeppelin(TerritoryOwner.Blue), start + Vector2.up * 1.5f);
            yield return KeyPress(Key.Space);
            Assert.IsTrue(placement.IsCarrying, "A moving ore cannot be placed");
            Assert.IsEmpty(MiningCamp.Active);
            Assert.IsFalse(center.GetComponentsInChildren<SpriteRenderer>().Any(r => r.name == "Deposit sparkle" && r.enabled));
            yield return Until(() => center.Phase == DepositPhase.Falling && center.Position.y < start.y - .08f,
                "Resource falls under gravity");
            CutMiningBench(field, start + Vector2.down * .30f, 48);
            yield return Until(() => center.IsAvailable, "Resource settles on the latest crater floor");
            Vector2 relocated = center.Position;
            Assert.That(relocated.y, Is.LessThan(start.y - .60f));
            Assert.That(relocated.x, Is.EqualTo(start.x).Within(.03f));
            yield return Until(() => Nodes(placement).Any(p => Mathf.Abs(p.x - relocated.x) < .1f), "Node follows the ore");
            Move(Zeppelin(TerritoryOwner.Blue), new Vector2(-3.5f, 2.5f));
            var contested = AddGroundingTerritory(TerritoryOwner.Red, 0f);
            yield return Until(() => !Nodes(placement).Any(p => Mathf.Abs(p.x - relocated.x) < .1f),
                "A contested relocated ore has no valid camp node");
            Assert.IsTrue(center.IsAvailable);
            Object.Destroy(contested.gameObject);
            yield return Until(() => Nodes(placement).Any(p => Mathf.Abs(p.x - relocated.x) < .1f),
                "Camp node returns when contested coverage clears");
            Vector2 node = ClosestToCenter(Nodes(placement));
            yield return CheckPlacementMarker(TerritoryOwner.Blue, placement, node, "Gold");
            yield return KeyPress(Key.Space);
            var mine = MiningCamp.Active.Single();
            Assert.AreSame(center, mine.Deposit);
            Assert.IsTrue(center.IsOccupied);
            var support = mine.GetComponent<BuildingSupport>();
            yield return Until(() => mine.GetComponent<BuildingConstruction>().Completed, "Relocated mine completes");
            yield return Until(() => mine.GoldPerSecond > 0f, "Relocated mine produces gold");

            Vector2 beforeCampDrop = center.Position;
            CutMiningBench(field, mine.GetComponent<BuildingFootprint>().GroundAnchor, 47);
            Assert.That(support.Phase, Is.EqualTo(BuildingPhase.Falling));
            yield return Until(() => center.Position.y < beforeCampDrop.y - .10f, "Claimed ore follows its falling camp");
            Assert.IsTrue(center.IsOccupied);
            Assert.IsFalse(GoldDeposit.ActiveDeposits.Contains(center));
            yield return Until(() => support.Phase == BuildingPhase.Grounded, "Camp settles on its connected terrain");
            yield return Until(() => mine.GoldPerSecond > 0f, "Production resumes after the camp lands");
            Vector2 finalCampResource = center.Position;
            Move(Zeppelin(TerritoryOwner.Blue), mine.transform.position);
            yield return Hold(1.7f, Key.X);
            yield return Until(() => !center.IsOccupied && center.IsAvailable, "Selling the camp releases the same resource");
            Assert.That(center.Position.y, Is.EqualTo(finalCampResource.y).Within(.07f));
            Assert.That(center.Position.y, Is.LessThan(relocated.y - .10f));

            Object.Destroy(territory.gameObject);
            AddGroundingTerritory(TerritoryOwner.Red, 0f);
            yield return null;
            yield return BuyAndPlace(TerritoryOwner.Red, Key.Numpad2, 15, ClosestToCenter);
            var redMine = MiningCamp.Active.Single();
            Assert.AreSame(center, redMine.Deposit);
            Assert.That(center.DepositId, Is.EqualTo(2));
            redMine.GetComponent<CombatHealth>().ApplyDamage(100);
            yield return Until(() => !center.IsOccupied && center.IsAvailable, "Destroyed camp releases the ore");
            Assert.That(Object.FindObjectsByType<GoldDeposit>(FindObjectsSortMode.None).Length, Is.EqualTo(3));
            Ship(TerritoryOwner.Red).ApplyDamage(100);
            yield return Until(() => ui.Current == Page.Victory, "Real match result");
            Click("replay");
            yield return Until(() => !scene.isLoaded && ui.launch.IsActive && !ui.launch.Result.HasValue, "Replay loads new scene");
            yield return Until(() => GoldDeposit.ActiveDeposits.Count == 3, "All replay resources are grounded");
            foreach (var entry in original)
            {
                var restored = Resource(entry.Key);
                Assert.That(restored.Position, Is.EqualTo(entry.Value.Position));
                Assert.That(Quaternion.Angle(restored.transform.rotation, entry.Value.rotation), Is.LessThan(.001f));
                Assert.That(restored.TerrainId, Is.EqualTo(entry.Value.TerrainId));
                Assert.That(restored.ComponentId, Is.EqualTo(entry.Value.ComponentId));
                Assert.IsFalse(restored.IsOccupied);
            }
        }

        [UnityTest] public IEnumerator DynamicGoldSlidesToAnotherTerrainAndExpiresAtWorldBoundary()
        {
            yield return Launch(BattleMode.LocalPvP);
            var terrain = Object.FindObjectsByType<DestructibleTerrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var source = terrain.Single(t => t.TerrainId == 1);
            var other = terrain.Single(t => t.TerrainId == 2);
            var redOre = Resource(3);
            var westOre = Resource(1);
            Vector2 start = redOre.Position;

            // Activate the existing development island with controlled coverage for this PlayMode scenario.
            var coverage = new Texture2D(TerrainMask.Width, TerrainMask.Height, TextureFormat.RGBA32, false);
            var pixels = new Color32[TerrainMask.Width * TerrainMask.Height];
            other.transform.position = new Vector3(start.x - 2f, -4.1f);
            for (int x = 41; x <= 196; x++)
            {
                int top = x <= 111 ? 33 + (x - 111) / 4 : Mathf.Min(103, 33 + 2 * (x - 111));
                for (int y = 10; y < top; y++)
                    pixels[y * TerrainMask.Width + x] = new Color32(255, 255, 255, 255);
            }
            coverage.SetPixels32(pixels);
            coverage.Apply();
            typeof(DestructibleTerrain).GetField("authoredCoverage", Private).SetValue(other, coverage);
            other.gameObject.SetActive(true);
            Object.Destroy(coverage);

            Assert.Positive(CutAt(source, start, 139));
            Assert.That(redOre.Phase, Is.EqualTo(DepositPhase.Falling));
            yield return Until(() => redOre.Phase == DepositPhase.Sliding, "Ore engages the steep slope on the second terrain");
            yield return Until(() => redOre.Phase == DepositPhase.Sliding && redOre.Position.x < start.x - .015f,
                "Ore slides downhill without a position jump");
            float movingX = redOre.Position.x;
            yield return Until(() => redOre.IsAvailable, "Ore settles on a valid shoulder of the second terrain");
            Assert.That(redOre.TerrainId, Is.EqualTo(other.TerrainId));
            Assert.That(redOre.ComponentId, Is.Positive);
            Assert.That(redOre.Position.x, Is.LessThan(movingX));
            Assert.That(SurfaceAngle(redOre.transform), Is.InRange(4f, 60f));

            Assert.Positive(CutAt(source, westOre.Position + Vector2.down, 105));
            Assert.That(westOre.Phase, Is.EqualTo(DepositPhase.Falling));
            yield return Until(() => westOre.Phase == DepositPhase.Unavailable, "Ore leaves the world by gravity");
            Assert.That(westOre.Position.y, Is.EqualTo(TerrainLandingUtility.WorldKillY).Within(.01f));
            Assert.IsFalse(GoldDeposit.ActiveDeposits.Contains(westOre));
            Assert.IsFalse(Read<GameObject>(westOre, "depositVisual").activeSelf);
        }

        [UnityTest] public IEnumerator GroundingPlacesAllThreeStructuresOnFlatLevel01Surfaces()
        {
            yield return Launch(BattleMode.LocalPvP, true);
            var team = TerritoryOwner.Blue;
            AddGroundingTerritory(team, 0f).Configure(team, 7f);
            Economy.AddGold(team, 10);
            yield return BuyAndPlace(team, Key.Digit2, 15, ClosestToCenter);
            yield return BuyAndPlace(team, Key.Digit3, 45, nodes => NearX(nodes, -4f));
            yield return BuyAndPlace(team, Key.Digit4, 45, nodes => NearX(nodes, 4f));
            var mine = MiningCamp.Active.Single();
            var cannon = CannonTower.ActiveTowers.Single();
            var shield = ShieldTower.ActiveTowers.Single();
            foreach (var building in new Component[] { mine, cannon, shield })
            {
                var construction = building.GetComponent<BuildingConstruction>();
                yield return Until(() => construction.Completed, "Flat ground completes construction");
                Assert.That(SurfaceAngle(building.transform), Is.Zero.Within(.1f));
                Assert.That(building.GetComponent<BuildingSupport>().Phase, Is.EqualTo(BuildingPhase.Grounded));
            }
            Assert.AreSame(Read<GoldDeposit>(mine, "deposit"),
                Object.FindObjectsByType<GoldDeposit>(FindObjectsSortMode.None).Single(d => Mathf.Abs(d.Position.x) < .01f));
        }

        [UnityTest] public IEnumerator GroundingPreservesPreviewPoseAndAlignsBothTeamsThroughConstruction()
        {
            yield return Launch(BattleMode.LocalPvP,true);
            var ground = Object.FindFirstObjectByType<DestructibleTerrain>();
            AddGroundingTerritory(TerritoryOwner.Blue, -3.25f);
            AddGroundingTerritory(TerritoryOwner.Red, 3.25f);

            // The authored ore sites are flat. This temporary slope fixture still uses a real deposit and shop flow.
            var ore = GoldDeposit.ActiveDeposits.OrderBy(d => d.Position.x).First();
            var oreSurface = DynamicSurfaceSolver.FindBelow(ground, new SurfaceQuery(new Vector2(-2f, 0f), 0f, 3f));
            Assert.IsTrue(oreSurface.Found);
            Move(ore.transform, oreSurface.Contact);
            ore.GetComponent<TerrainDepositContact>().RecheckSupport();
            yield return Until(() => ore.IsAvailable, "Ore finds the QA slope before it can be claimed");
            yield return BuyAndPlace(TerritoryOwner.Blue, Key.Digit2, 15, nodes => NearX(nodes, -2f));
            var mine = MiningCamp.Active.Single();
            Assert.AreSame(ore, Read<GoldDeposit>(mine, "deposit"));
            Assert.That(SurfaceAngle(mine.transform), Is.InRange(12f, 35f));

            Vector3 previewPosition = default;
            Quaternion previewRotation = default;
            IEnumerator RecordPreview(BuildingPlacementController placement, Vector2 point)
            {
                Move(Zeppelin(TerritoryOwner.Blue), point + Vector2.up * 1.1f);
                yield return Until(() => placement.Captured, "Sloped preview has a real capture");
                yield return null;
                var preview = Read<GameObject>(placement, "preview").transform;
                previewPosition = preview.position;
                previewRotation = preview.rotation;
                Assert.That(SurfaceAngle(preview), Is.InRange(12f, 40f));
                Assert.That(preview.localScale, Is.EqualTo(Vector3.one));
                Assert.IsTrue(placement.GetComponentsInChildren<SpriteRenderer>().Any(marker =>
                    marker.sprite && marker.sprite.name == "PlacementNode_Invalid" && marker.transform.position.x < -5.5f),
                    "The steep exposed coast shows the invalid placement marker");
            }

            yield return BuyAndPlace(TerritoryOwner.Blue, Key.Digit3, 45, nodes => NearX(nodes, -2.95f), RecordPreview);
            var cannon = CannonTower.ActiveTowers.Single();
            Assert.That(Vector3.Distance(cannon.transform.position, previewPosition), Is.LessThan(.001f));
            Assert.That(Quaternion.Angle(cannon.transform.rotation, previewRotation), Is.LessThan(.01f));
            Assert.IsNull(cannon.transform.Find("Slope footing"));
            yield return BuyAndPlace(TerritoryOwner.Red, Key.Numpad4, 45, nodes => NearX(nodes, 2.1f));
            var shield = ShieldTower.ActiveTowers.Single();
            Assert.That(SurfaceAngle(shield.transform), Is.InRange(-40f, -10f));
            yield return Until(() => shield.GetComponent<BuildingConstruction>().Completed, "Slope shield construction");
            Assert.That(Quaternion.Angle(cannon.transform.rotation, previewRotation), Is.LessThan(.01f));
            Assert.That(Vector2.Angle(cannon.Muzzle.right, Quaternion.Euler(0, 0, cannon.AimAngle) * Vector2.right),
                Is.LessThan(.01f));
            Assert.That(Economy.IncomePerMinute(TerritoryOwner.Blue), Is.EqualTo(120));

            yield return BuyAndPlace(TerritoryOwner.Red, Key.Numpad3, 45, nodes => NearX(nodes, 4.55f));
            var flat = CannonTower.ActiveTowers.Single(t => t.Owner == TerritoryOwner.Red);
            Assert.That(SurfaceAngle(flat.transform), Is.Zero.Within(1f));
            yield return Until(() => flat.GetComponent<BuildingConstruction>().Completed, "Flat cannon construction");

            Move(Zeppelin(TerritoryOwner.Red), shield.DockPoint.position);
            yield return KeyPress(Key.Enter);
            Assert.IsTrue(shield.IsOccupied);
            yield return KeyPress(Key.Enter);
            Assert.That(shield.RemainingLayers, Is.EqualTo(2));
            var towerView = shield.GetComponent<TowerInteractionView>();
            var number = Read<TMPro.TextMeshPro>(towerView, "counter");
            Assert.IsNotNull(number);
            Assert.That(Quaternion.Angle(number.transform.rotation, Quaternion.identity), Is.LessThan(.01f));
            var layers = Read<System.Collections.Generic.List<ShieldLayer>>(shield, "layers");
            var shieldOrigin = Read<Transform>(shield, "shieldOrigin");
            Assert.That(Vector3.Distance(layers[0].transform.position, shieldOrigin.position), Is.LessThan(.001f));
            Assert.That(Mathf.DeltaAngle(layers[0].transform.eulerAngles.z, 180f), Is.Zero.Within(.01f));

            Move(Zeppelin(TerritoryOwner.Blue), cannon.DockPoint.position);
            yield return KeyPress(Key.Space);
            Assert.IsTrue(cannon.IsOccupied);
            Economy.AddGold(TerritoryOwner.Blue, 155);
            yield return KeyPress(Key.LeftShift);
            Assert.That(cannon.CurrentLevel, Is.EqualTo(2));
            Assert.That(Quaternion.Angle(cannon.transform.rotation, previewRotation), Is.LessThan(.01f));
            Assert.IsTrue(AimAtShield(cannon, layers[0]), "Slope-to-slope shield interception route");
            yield return Until(() => Read<System.Collections.Generic.List<SpriteRenderer>>(cannon, "trajectoryArrows")
                .Any(a => a.gameObject.activeInHierarchy), "Trajectory from sloped cannon");
            Assert.That(shield.RemainingLayers, Is.EqualTo(2), "Trajectory prediction preserves real layers");
            yield return KeyPress(Key.Space);
            yield return Until(() => shield.RemainingLayers < 2, "Real shell intercepts a shield on the negative slope");
            Move(Zeppelin(TerritoryOwner.Blue), cannon.DockPoint.position);
            yield return KeyPress(Key.Space);
            yield return KeyPress(Key.LeftShift);
            Assert.That(cannon.CurrentLevel, Is.EqualTo(3));
            Assert.That(Quaternion.Angle(cannon.transform.rotation, previewRotation), Is.LessThan(.01f));
            Assert.That(Vector2.Angle(cannon.Muzzle.right, Quaternion.Euler(0, 0, cannon.AimAngle) * Vector2.right),
                Is.LessThan(.01f));

            var anchor = cannon.GetComponent<BuildingFootprint>().GroundAnchor;
            var support = cannon.GetComponent<BuildingSupport>();
            var cell = (anchor - (Vector2)ground.transform.position) * TerrainMask.PixelsPerUnit;
            Assert.Positive(ground.ApplyDestruction(Mathf.RoundToInt(cell.x) + 10, Mathf.RoundToInt(cell.y) + 8, 3));
            Assert.That(support.Phase, Is.Not.EqualTo(BuildingPhase.Falling), "A small cut leaves adequate continuous support");
            yield return Until(() => support.Phase == BuildingPhase.Grounded, "Partial support returns to stable ground");
            Assert.Positive(ground.ApplyDestruction(Mathf.RoundToInt(cell.x), Mathf.RoundToInt(cell.y), 35));
            Assert.That(support.Phase, Is.EqualTo(BuildingPhase.Falling));
            yield return Until(() => support.Phase == BuildingPhase.Settling, "Cannon starts its Ease Out landing");
            Assert.Positive(ground.ApplyDestruction(Mathf.RoundToInt(cell.x), Mathf.RoundToInt(cell.y) - 32, 31));
            Assert.That(support.Phase, Is.EqualTo(BuildingPhase.Falling), "A new cut cancels the outdated landing");
            yield return Until(() => support.Phase == BuildingPhase.Grounded, "Cannon lands on the updated connected floor");
            var landedAnchor = cannon.GetComponent<BuildingFootprint>().GroundAnchor;
            Assert.That(landedAnchor.x, Is.EqualTo(anchor.x).Within(.001f));
            Assert.That(landedAnchor.y, Is.LessThan(anchor.y - .6f));
        }

        static bool AimAtShield(CannonTower cannon, ShieldLayer target)
        {
            var ballistics = new CannonBallistics();
            var simulated = new System.Collections.Generic.HashSet<ShieldLayer>();
            var field = typeof(CannonTower).GetField("normalizedAim", Private);
            var apply = typeof(CannonTower).GetMethod("ApplyAim", Private);
            var shell = cannon.ProjectilePrefab;
            var gravity = Physics2D.gravity * shell.GetComponent<Rigidbody2D>().gravityScale;
            float step = Time.fixedDeltaTime;
            int steps = Mathf.CeilToInt(shell.Lifetime / step);
            Physics2D.SyncTransforms();
            for (int angle = 20; angle <= 78; angle += 2)
            for (int power = 100; power >= 48; power -= 4)
            {
                Vector2 aim = (Vector2)(Quaternion.Euler(0, 0, angle) * Vector2.right) * (power / 100f);
                field.SetValue(cannon, aim);
                apply.Invoke(cannon, null);
                Vector2 position = cannon.Muzzle.position;
                Vector2 velocity = aim * cannon.MaxProjectileSpeed;
                int level = cannon.CurrentLevel;
                simulated.Clear();
                for (int i = 0; i < steps; i++)
                {
                    bool terminal = ballistics.StepShielded(cannon.gameObject.scene, cannon.Owner,
                        ref position, ref velocity, gravity, shell.CollisionRadius, step, ref level, simulated, out var impact);
                    if (impact.Layer == target) return true;
                    if (terminal) break;
                }
            }
            return false;
        }

        [UnityTest] public IEnumerator TerritoryVisualFollowsFallingCannonAndClearsDestroyedSource()
        {
            yield return Launch(BattleMode.LocalPvP);
            var view=Object.FindFirstObjectByType<TerritoryGridView>();
            var fixture=new GameObject("QA starting territory").AddComponent<TerritorySource>();
            SceneManager.MoveGameObjectToScene(fixture.gameObject,view.gameObject.scene);
            fixture.transform.position=new Vector2(0,-.5f);
            fixture.Configure(TerritoryOwner.Blue,2.5f);
            var team=TerritoryOwner.Blue;
            yield return BuyAndPlace(team,Key.Digit3,45,ClosestToCenter);
            var tower=CannonTower.ActiveTowers.Single(c=>c.Owner==team);
            var support=tower.GetComponent<BuildingSupport>();
            var source=tower.GetComponent<TerritorySource>();
            var construction=tower.GetComponent<BuildingConstruction>();
            yield return Until(()=>construction.Completed,"Central cannon construction");
            Object.Destroy(fixture.gameObject);
            yield return null;
            view.Refresh();
            Assert.That(source.Center.x,Is.EqualTo(0).Within(.01f));
            Vector2 upper=source.Center+Vector2.up*(source.Radius-.4f);
            Assert.That(TerritoryAlpha(team,upper),Is.EqualTo(.22f).Within(.008f));
            var terrain=Object.FindFirstObjectByType<DestructibleTerrain>();
            terrain.ApplyDestruction(400,236,45);
            Assert.AreEqual(BuildingPhase.Falling,support.Phase);
            yield return Until(()=>support.Phase==BuildingPhase.Falling &&
                TerritoryAlpha(team,upper)<.01f,"The upper mask clears while the cannon is falling");
            yield return Until(()=>support.Phase==BuildingPhase.Grounded,"Cannon lands on connected terrain");
            Vector2 moved=source.Center+Vector2.up*(source.Radius-.25f);
            yield return Until(()=>TerritoryAlpha(team,moved)>.18f,"The mask follows the landing position");
            tower.GetComponent<CombatHealth>().ApplyDamage(100);
            yield return Until(()=>TerritoryAlpha(team,moved)==0,"Destruction clears the previous area");
        }

        static IEnumerator WaitForShipDeparture(Transform pilot) =>
            Until(()=>!pilot.GetComponent<ZeppelinTowerController>().IsShipTransitioning,"Tender completes departure");

        [UnityTest] public IEnumerator BothTendersEaseIntoBerthAndDepartWithOrWithoutPurchase()
        {
            yield return Launch(BattleMode.LocalPvP);
            foreach (var team in new[]{TerritoryOwner.Blue,TerritoryOwner.Red})
            {
                bool blue=team==TerritoryOwner.Blue;
                var action=blue?Key.Space:Key.Enter;
                var cancel=blue?Key.X:Key.Backspace;
                var tender=Zeppelin(team);
                var controller=tender.GetComponent<ZeppelinTowerController>();
                var movement=tender.GetComponent<ZeppelinLocalInput>();
                var art=tender.GetComponent<ClassicPirateArt>();
                var ship=Ship(team).transform;
                var shipArt=ship.GetComponent<ClassicPirateArt>();
                var openLock=ship.Find("ShipVisualRoot/DockLockLeftOpen").gameObject;
                var placement=Placement(team);
                CheckBerth(team,false);

                var seatPosition=tender.position;
                float start=Time.fixedTime;
                yield return KeyPress(cancel);
                Assert.IsTrue(controller.IsShipTransitioning);
                Assert.IsFalse(controller.IsShipDocked || placement.ShopOpen || movement.enabled);
                Assert.IsTrue(openLock.activeSelf);
                yield return Until(()=>tender.position.y>seatPosition.y+.14f,"Departure reaches an intermediate position");
                Assert.That(tender.position.y,Is.LessThan(seatPosition.y+.55f));
                Assert.IsTrue(controller.IsShipTransitioning);
                yield return WaitForShipDeparture(tender);
                Assert.That(Time.fixedTime-start,Is.InRange(.26f,.40f));
                Assert.That(tender.position.y,Is.EqualTo(seatPosition.y+.55f).Within(.015f));
                Assert.IsTrue(movement.enabled);

                Move(tender,ship.position+new Vector3(blue?.4f:-.4f,1.3f,0));
                Vector3 approach=tender.position;
                start=Time.fixedTime;
                yield return KeyPress(action);
                Assert.IsTrue(controller.IsShipTransitioning);
                Assert.IsFalse(controller.IsShipDocked || placement.ShopOpen || movement.enabled);
                Assert.IsTrue(openLock.activeSelf);
                yield return KeyPress(action,blue?Key.W:Key.UpArrow);
                Assert.Greater(Vector3.Distance(tender.position,approach),.03f);
                Assert.Greater(Vector3.Distance(art.DockPoint,shipArt.DockPoint),.03f);
                Assert.IsFalse(placement.ShopOpen || placement.IsCarrying || movement.enabled);
                yield return Until(()=>placement.ShopOpen,"Shop opens after socket alignment");
                Assert.That(Time.fixedTime-start,Is.InRange(.36f,.52f));
                CheckBerth(team,true);

                int gold=Economy.GetGold(team);
                yield return KeyPress(cancel);
                Assert.IsTrue(controller.IsShipTransitioning);
                Assert.IsFalse(placement.ShopOpen || placement.IsCarrying || movement.enabled);
                yield return KeyPress(action);
                Assert.IsFalse(placement.ShopOpen || placement.IsCarrying);
                yield return WaitForShipDeparture(tender);
                Assert.That(Economy.GetGold(team),Is.InRange(gold,gold+2));
                Assert.IsTrue(movement.enabled);

                Move(tender,ship.position+Vector3.up*1.15f);
                yield return KeyPress(action);
                yield return Until(()=>placement.ShopOpen,"Tender returns to the shop");
                gold=Economy.GetGold(team);
                yield return KeyPress(action);
                Assert.IsTrue(controller.IsShipTransitioning && placement.IsCarrying);
                Assert.IsFalse(placement.ShopOpen || movement.enabled);
                Assert.IsTrue(openLock.activeSelf);
                Assert.IsFalse(Read<GameObject>(placement,"preview").activeSelf);
                Assert.IsFalse(placement.TryPlaceBuilding());
                Assert.IsFalse(placement.TryPurchaseBuilding());
                yield return KeyPress(action);
                Assert.That(Economy.GetGold(team),Is.InRange(gold-20,gold-18));
                yield return WaitForShipDeparture(tender);
                Assert.IsTrue(movement.enabled);
                var preview=Read<GameObject>(placement,"preview");
                Assert.IsTrue(preview.activeSelf);
                Assert.That(preview.transform.localScale.x,Is.EqualTo(.45f).Within(.01f));
                Vector3 socket=preview.transform.TransformPoint(0,.2225f,0);
                Assert.That(Vector3.Distance(socket,art.CargoPoint+Vector3.down*.09f),Is.LessThan(.015f));
                Assert.Greater(preview.transform.position.y,Ship(team).GetComponent<CombatTarget>().Hitbox.bounds.max.y);
                Assert.That(Economy.GetGold(team),Is.InRange(gold-20,gold-18));
            }
        }

        [UnityTest] public IEnumerator MatchEndCancelsBothShipTransitionsAndReplayStartsDocked()
        {
            yield return Launch(BattleMode.LocalPvP);
            var oldScene=Zeppelin(TerritoryOwner.Blue).gameObject.scene;
            var blue=Zeppelin(TerritoryOwner.Blue).GetComponent<ZeppelinTowerController>();
            var red=Zeppelin(TerritoryOwner.Red).GetComponent<ZeppelinTowerController>();
            yield return KeyPress(Key.Enter,Key.X);
            yield return WaitForShipDeparture(blue.transform);
            Assert.IsTrue(Placement(TerritoryOwner.Red).ShopOpen);
            Move(blue.transform,Ship(TerritoryOwner.Blue).transform.position+Vector3.up*1.15f);
            yield return KeyPress(Key.Space,Key.Enter);
            Assert.IsTrue(blue.IsShipTransitioning && red.IsShipTransitioning);
            Assert.IsTrue(Placement(TerritoryOwner.Red).IsCarrying);

            Ship(TerritoryOwner.Red).ApplyDamage(30);
            yield return Until(()=>ui.launch.Result.HasValue,"Match ends during the two transitions");
            Assert.IsFalse(blue.IsShipTransitioning || red.IsShipTransitioning);
            Assert.IsFalse(Placement(TerritoryOwner.Red).IsCarrying);
            Assert.IsFalse(Placement(TerritoryOwner.Red).ShopOpen);
            Assert.IsFalse(blue.GetComponent<ZeppelinLocalInput>().enabled || red.GetComponent<ZeppelinLocalInput>().enabled);

            Click("replay");
            yield return Until(()=>!oldScene.isLoaded && ui.launch.IsActive && !ui.launch.Result.HasValue,"Replay loads a fresh berth");
            yield return null;
            CheckBerth(TerritoryOwner.Blue,false);
            CheckBerth(TerritoryOwner.Red,false);
        }

        [UnityTest] public IEnumerator ClassicPirateSeatsBothTendersAndKeepsCargoAndViewportAligned()
        {
            yield return Launch(BattleMode.LocalPvP,true);
            var blue=Zeppelin(TerritoryOwner.Blue);
            var red=Zeppelin(TerritoryOwner.Red);
            var bluePilot=blue.GetComponent<ZeppelinTowerController>();
            var redPilot=red.GetComponent<ZeppelinTowerController>();
            var blueArt=blue.GetComponent<ClassicPirateArt>();
            var redArt=red.GetComponent<ClassicPirateArt>();
            CheckBerth(TerritoryOwner.Blue,false);
            CheckBerth(TerritoryOwner.Red,false);

            var camera=Camera.main;
            var viewport=camera.GetComponent<BattleViewport>();
            var resize=typeof(BattleViewport).GetMethod("Resize",Private);
            var content=(RectTransform)GameObject.Find("Battle viewport content").transform;
            foreach (var screen in new[]{new Vector2Int(1920,1080),new Vector2Int(1280,720),
                new Vector2Int(1024,768),new Vector2Int(2560,1080)})
            {
                resize.Invoke(viewport,new object[]{screen.x,screen.y});
                var fit=BattleViewport.Fit(screen.x,screen.y);
                Assert.That(fit.width*screen.x/(fit.height*screen.y),Is.EqualTo(16f/9f).Within(.0001));
                Assert.AreEqual(fit,camera.rect);
                Assert.AreEqual(fit.min,content.anchorMin);
                Assert.AreEqual(fit.max,content.anchorMax);
                var bounds=camera.ViewportToWorldPoint(new Vector3(1,1,10))-
                    camera.ViewportToWorldPoint(new Vector3(0,0,10));
                Assert.That(bounds.x,Is.EqualTo(20f).Within(.001));
                Assert.That(bounds.y,Is.EqualTo(11.25f).Within(.001));
            }
            resize.Invoke(viewport,new object[]{Screen.width,Screen.height});

            yield return Hold(.48f,Key.D,Key.LeftArrow);
            Assert.IsFalse(bluePilot.IsShipDocked || redPilot.IsShipDocked);
            Assert.IsTrue(blueArt.FacingRight);
            Assert.IsFalse(redArt.FacingRight);
            yield return Hold(.18f,Key.A,Key.RightArrow);
            Assert.IsFalse(blueArt.FacingRight);
            Assert.IsTrue(redArt.FacingRight);
            yield return Hold(.12f,Key.W,Key.UpArrow);
            Assert.IsFalse(blueArt.FacingRight);
            Assert.IsTrue(redArt.FacingRight);

            foreach (var team in new[]{TerritoryOwner.Blue,TerritoryOwner.Red})
            {
                bool isBlue=team==TerritoryOwner.Blue;
                var ship=Ship(team).transform;
                Move(Zeppelin(team),ship.position+Vector3.up*.8f);
                yield return KeyPress(isBlue?Key.Space:Key.Enter);
                yield return Until(()=>Placement(team).ShopOpen,"Returned to berth");
                CheckBerth(team,true);
                int gold=Economy.GetGold(team);
                yield return KeyPress(isBlue?Key.X:Key.Backspace);
                yield return WaitForShipDeparture(Zeppelin(team));
                Assert.IsFalse(Zeppelin(team).GetComponent<ZeppelinTowerController>().IsShipDocked);
                Assert.That(Economy.GetGold(team),Is.InRange(gold,gold+1));
                Assert.IsTrue(ship.Find("ShipVisualRoot/DockLockLeftOpen").gameObject.activeSelf);
            }

            yield return BuyAndPlace(TerritoryOwner.Blue,Key.Digit1,20,
                nodes=>ClosestToCenter(nodes.Where(point=>point.y>-2.4f).ToArray()),
                (p,n)=>CheckCargo(p,n,new Vector2(0,.2225f)));
            yield return Until(()=>TerritorySource.ActiveSources.Any(source=>source.Owner==TerritoryOwner.Blue &&
                Mathf.Approximately(source.Radius,2.25f)),"Balloon construction for mine territory");
            yield return BuyAndPlace(TerritoryOwner.Blue,Key.Digit2,15,ClosestToCenter,
                (p,n)=>CheckCargo(p,n,new Vector2(.02f,.43f)));
            yield return BuyAndPlace(TerritoryOwner.Blue,Key.Digit3,45,ClosestToCenter,
                (p,n)=>CheckCargo(p,n,new Vector2(0,.635f)));
            yield return BuyAndPlace(TerritoryOwner.Red,Key.Numpad4,45,ClosestToCenter,
                (p,n)=>CheckCargo(p,n,new Vector2(0,.5525f)));
        }

        static void CheckBerth(TerritoryOwner team,bool shop)
        {
            bool blue=team==TerritoryOwner.Blue;
            var ship=Ship(team);
            var shipArt=ship.GetComponent<ClassicPirateArt>();
            var tender=Zeppelin(team);
            var art=tender.GetComponent<ClassicPirateArt>();
            Assert.IsTrue(tender.GetComponent<ZeppelinTowerController>().IsShipDocked);
            Assert.AreEqual(shop,Placement(team).GetType().GetProperty("ShopOpen",Private).GetValue(Placement(team)));
            Assert.That(Vector3.Distance(shipArt.DockPoint,art.DockPoint),Is.LessThan(.002f));
            Assert.That(Vector3.Distance(tender.position,tender.GetComponent<Rigidbody2D>().position),Is.LessThan(.002f));
            Assert.That(tender.position.x-ship.transform.position.x,Is.EqualTo(blue?-1.095f:1.095f).Within(.002f));
            Assert.That(tender.position.y-ship.transform.position.y,Is.EqualTo(.705f).Within(.002f));
            Assert.AreEqual(blue,shipArt.FacingRight);
            Assert.AreEqual(blue,art.FacingRight);
            Assert.AreEqual(Vector3.one,tender.localScale);
            Assert.That(ship.transform.position.y,Is.EqualTo(-3.4f).Within(.001f));
            Assert.AreEqual(ship.transform.position,ship.transform.Find("ShipVisualRoot/WaterlineAnchor").position);
            Assert.IsTrue(ship.transform.Find("ShipVisualRoot/DockLockRightClosed").gameObject.activeSelf);
            Assert.IsFalse(ship.transform.Find("ShipVisualRoot/DockLockRightOpen").gameObject.activeSelf);
            Assert.That(tender.Find("AirTenderVisualRoot/HookPivot").localPosition.y,Is.EqualTo(-.1475f).Within(.001f));
            var hitbox=ship.GetComponent<CombatTarget>().Hitbox;
            Assert.AreEqual(new Vector2(2.4f,.6f),hitbox.size);
        }

        IEnumerator CheckCargo(BuildingPlacementController placement,Vector2 point,Vector2 socket)
        {
            var tender=Read<Transform>(placement,"zeppelin");
            var art=tender.GetComponent<ClassicPirateArt>();
            var preview=Read<GameObject>(placement,"preview").transform;
            var rope=Read<SpriteRenderer>(placement,"rope").transform;
            Assert.IsFalse(tender.GetComponent<ZeppelinTowerController>().IsShipDocked);
            Assert.That(tender.Find("AirTenderVisualRoot/HookPivot").localPosition.y,Is.EqualTo(-.3025f).Within(.001f));
            var team=ReferenceEquals(placement,Placement(TerritoryOwner.Blue))?TerritoryOwner.Blue:TerritoryOwner.Red;
            Move(tender,new Vector2(team==TerritoryOwner.Blue?-4:4,3.8f));
            yield return Until(()=>Vector2.Distance(preview.TransformPoint(socket),
                art.CargoPoint+Vector3.down*.09f)<.025f,"Compact cargo settles under the hook");
            Assert.That(preview.localScale.x,Is.EqualTo(.45f).Within(.025f));
            Move(tender,point+Vector2.up*1.1f);
            yield return Until(()=>preview.localScale.x>.98f && Vector2.Distance(preview.position,point)<.04f,
                "Captured cargo keeps the gameplay anchor");
            Assert.That(Vector2.Distance(rope.TransformPoint(Vector3.up*.5f),
                preview.TransformPoint(socket)),Is.LessThan(.005f));
            Assert.That(Vector2.Distance(rope.TransformPoint(Vector3.down*.5f),art.CargoPoint),Is.LessThan(.005f));
        }

        [UnityTest] public IEnumerator LocalPvpInputsPlaceSelectedBalloonMineCannonAndUnlockedShield()
        {
            yield return Launch(BattleMode.LocalPvP,true);
            Assert.AreEqual(BattleCards.Shield,BattleCards.Card(ui.launch.Context.RedLoadout,3));
            var blueStart=Zeppelin(TerritoryOwner.Blue).position;
            var redStart=Zeppelin(TerritoryOwner.Red).position;
            yield return Hold(.48f,Key.D,Key.LeftArrow);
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
            Assert.That(TerritoryAlpha(TerritoryOwner.Blue,between),Is.EqualTo(.22f).Within(.008f));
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
            yield return BuyAndPlace(TerritoryOwner.Red, Key.Numpad1, 20,
                nodes => nodes.Where(n => n.y > -2.4f).OrderBy(n => Mathf.Abs(n.x)).First());
            yield return Until(() => TerritorySource.ActiveSources.Any(s => s.Owner == TerritoryOwner.Red &&
                Mathf.Approximately(s.Radius, 2.25f)), "Red balloon reaches placeable ground");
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

        [UnityTest] public IEnumerator PhotoshopMinesUseBothTeamsAndReleaseDepositsAfterSaleAndDestruction()
        {
            yield return Launch(BattleMode.LocalPvP);
            var teams=new[] { TerritoryOwner.Blue, TerritoryOwner.Red };
            var mines=new MiningCamp[2];
            var deposits=new GoldDeposit[2];
            foreach (var team in teams)
                yield return BuyAndPlace(team,team==TerritoryOwner.Blue ? Key.Digit1 : Key.Numpad1,20,
                    nodes=>ClosestToCenter(nodes.Where(node=>node.y>-2.4f).ToArray()));
            yield return Until(()=>TerritorySource.ActiveSources.Count(s=>Mathf.Approximately(s.Radius,2.25f))==2,"both balloons constructed");
            for (int i=0;i<teams.Length;i++)
            {
                var team=teams[i];
                var red=team==TerritoryOwner.Red;
                var pilot=Zeppelin(team);
                var placement=Placement(team);
                var action=red ? Key.Enter : Key.Space;
                Move(pilot,Ship(team).transform.position+Vector3.up*.52f);
                yield return KeyPress(action);
                yield return Until(()=>placement.ShopOpen,"Tender docks and opens the shop");
                yield return KeyPress(red ? Key.RightArrow : Key.D);
                int before=Economy.GetGold(team);
                yield return KeyPress(action);
                Assert.IsTrue(placement.IsCarrying);
                Assert.That(Economy.GetGold(team),Is.InRange(before-15,before-13));
                yield return WaitForShipDeparture(pilot);
                var preview=Read<GameObject>(placement,"preview");
                var visual=preview.GetComponentsInChildren<SpriteRenderer>();
                Assert.AreEqual(12,visual.Length);
                Assert.IsTrue(visual.All(part=>part.sprite.name.StartsWith("MiningCamp_"+team+"_")));
                Move(pilot,ClosestToCenter(Nodes(placement))+Vector2.up*1.1f);
                yield return KeyPress(action);
                mines[i]=MiningCamp.Active.Single(mine=>mine.Owner==team);
                var mine=mines[i];
                var deposit=Read<GoldDeposit>(mine,"deposit");
                deposits[i]=deposit;
                Assert.IsTrue(deposit.IsOccupied);
                Assert.IsFalse(Read<GameObject>(deposit,"depositVisual").activeSelf);
                Assert.IsFalse(GoldDeposit.ActiveDeposits.Contains(deposit));
                Vector2 groundAnchor = mine.GetComponent<BuildingFootprint>().GroundAnchor;
                Assert.AreEqual(deposit.Position.x,groundAnchor.x,.001f);
                Assert.AreEqual(deposit.Position.y,groundAnchor.y,.02f);
                Assert.IsFalse(mine.GetComponent<BuildingConstruction>().Completed);
                Assert.IsNull(mine.GetComponent<BuildingUpgrade>());
                Assert.AreEqual(10,mine.GetComponent<CombatHealth>().MaxHealth);
                Assert.IsTrue(mine.transform.Find("ArtRoot").GetComponentsInChildren<SpriteRenderer>()
                    .All(part=>part.sprite.name.StartsWith("MiningCamp_"+team+"_") && part.color.a<1 && part.sprite.pixelsPerUnit==400));
            }
            var paid=new bool[2];
            void Payment(TerritoryOwner team,int amount,Vector3 origin)
            {
                Assert.AreEqual(5,amount);
                paid[team==TerritoryOwner.Blue ? 0 : 1]=true;
            }
            Economy.MinePaid+=Payment;
            try
            {
                Time.timeScale=5f;
                yield return Until(()=>paid.All(value=>value),"both mines paid real income");
            }
            finally { Time.timeScale=1f; Economy.MinePaid-=Payment; }
            for (int i=0;i<teams.Length;i++)
            {
                var team=teams[i];
                var mine=mines[i];
                Assert.AreEqual(10,mine.GetComponent<CombatHealth>().CurrentHealth);
                Assert.AreEqual(1.5f,mine.GetComponent<TerritorySource>().Radius);
                Move(Zeppelin(team),mine.transform.position);
                yield return Hold(1.7f,team==TerritoryOwner.Blue ? Key.X : Key.Backspace);
                Assert.IsFalse(deposits[i].IsOccupied);
                Assert.IsTrue(Read<GameObject>(deposits[i],"depositVisual").activeSelf);
                Assert.IsTrue(GoldDeposit.ActiveDeposits.Contains(deposits[i]));
            }
            for (int i=0;i<teams.Length;i++)
            {
                var team=teams[i];
                var deposit=deposits[i];
                yield return BuyAndPlace(team,team==TerritoryOwner.Blue ? Key.Digit2 : Key.Numpad2,15,
                    nodes=>nodes.OrderBy(node=>Vector2.Distance(node,deposit.Position)).First());
                Assert.IsTrue(deposit.IsOccupied);
                yield return BuyAndPlace(team,team==TerritoryOwner.Blue ? Key.Digit3 : Key.Numpad3,45,ClosestToCenter);
                Economy.AddGold(team,200); // Fund the fixture's two upgrades after testing normal transactions.
            }
            foreach (var cannon in CannonTower.ActiveTowers.OrderBy(tower=>tower.Owner).ToArray())
            {
                var team=cannon.Owner;
                var action=team==TerritoryOwner.Blue ? Key.Space : Key.Enter;
                var upgradeKey=team==TerritoryOwner.Blue ? Key.LeftShift : Key.RightShift;
                var enemy=MiningCamp.Active.Single(mine=>mine.Owner!=team);
                var deposit=Read<GoldDeposit>(enemy,"deposit");
                yield return Until(()=>cannon.GetComponent<BuildingConstruction>().Completed &&
                    enemy.GetComponent<BuildingConstruction>().Completed,"Cannon and mine construction");
                Move(Zeppelin(team),cannon.DockPoint.position);
                yield return KeyPress(upgradeKey);
                yield return KeyPress(upgradeKey);
                Assert.AreEqual(3,cannon.CurrentLevel);
                yield return KeyPress(action);
                PlaceTargetInLine(enemy.GetComponent<CombatTarget>(),cannon);
                yield return KeyPress(action);
                yield return Until(()=>!enemy || !enemy.isActiveAndEnabled,"enemy cannon destroyed the mine");
                Assert.IsFalse(deposit.IsOccupied);
                Assert.IsTrue(Read<GameObject>(deposit,"depositVisual").activeSelf);
                Assert.AreEqual(deposit.Phase == DepositPhase.Grounded, GoldDeposit.ActiveDeposits.Contains(deposit));
                Assert.AreNotEqual(DepositPhase.Unavailable, deposit.Phase, "The projectile must not destroy the resource");
            }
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
                yield return Until(()=>placement.ShopOpen,"Tender docks and opens the shop");
                int before=Economy.GetGold(team);
                yield return KeyPress(action);
                Assert.That(Economy.GetGold(team),Is.InRange(before-20,before-18));
                Assert.IsTrue(placement.IsCarrying);
                yield return WaitForShipDeparture(pilot);
                var preview=Read<GameObject>(placement,"preview");
                var carried=preview.GetComponentsInChildren<SpriteRenderer>();
                Assert.AreEqual(4,carried.Length);
                Assert.IsTrue(carried.All(part => part.sprite.name.StartsWith("TerritoryBalloon_"+team+"_")));
                Assert.IsFalse(TerritorySource.ActiveSources.Any(source => source.GetComponent<TeamBuildingArt>() && source.Owner==team));
                Move(pilot,ClosestToCenter(Nodes(placement).Where(node=>node.y>-2.4f).ToArray())+Vector2.up*1.1f);
                yield return KeyPress(action);
                Assert.IsFalse(placement.IsCarrying);
                var balloon=TerritorySource.ActiveSources.Single(source=>source.Owner==team && source.GetComponent<TeamBuildingArt>());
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
                    source.GetComponent<TeamBuildingArt>()).GetComponent<CombatTarget>();
                yield return Until(()=>cannon.GetComponent<BuildingConstruction>().Completed,"Cannon construction");
                var action=cannon.Owner==TerritoryOwner.Blue ? Key.Space : Key.Enter;
                Move(Zeppelin(cannon.Owner),cannon.DockPoint.position);
                yield return KeyPress(action);
                PlaceTargetInLine(target,cannon);
                yield return KeyPress(action);
                yield return Until(()=>!target || !target.isActiveAndEnabled,"Enemy cannon destroyed the balloon");
            }
            Assert.IsFalse(TerritorySource.ActiveSources.Any(source=>source.GetComponent<TeamBuildingArt>()));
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
            AddGroundingTerritory(TerritoryOwner.Blue, -3.25f);
            var scene=SceneManager.GetSceneByName("Level_01");
            var ground=Object.FindFirstObjectByType<DestructibleTerrain>();
            var intact=ground.Mask.Checksum();
            var firstMask = ground.ArtworkVisual.Visibility;
            Vector2 cavityStart = (Vector2)ground.transform.position + new Vector2(520.5f, 200.5f) /
                TerrainMask.PixelsPerUnit;
            var cavityQuery = new SurfaceQuery(cavityStart, 0f, 1f);
            Assert.AreEqual(SurfaceStatus.NoSurface, DynamicSurfaceSolver.FindBelow(ground, cavityQuery).Status);
            Assert.Positive(ground.ApplyDestruction(520,200,15));
            var cavityFloor = DynamicSurfaceSolver.FindBelow(ground, cavityQuery);
            Assert.IsTrue(cavityFloor.Found);
            Assert.IsFalse(ground.ArtworkVisual.IsVisible(520,200));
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
            CheckBerth(TerritoryOwner.Blue,false);
            CheckBerth(TerritoryOwner.Red,false);
            Assert.AreEqual(30,Ship(TerritoryOwner.Red).CurrentHealth);
            var restored=Object.FindFirstObjectByType<DestructibleTerrain>();
            Assert.AreEqual(intact,restored.Mask.Checksum());
            Assert.AreEqual(1, restored.Topology.Revision);
            Assert.AreEqual(SurfaceStatus.NoSurface, DynamicSurfaceSolver.FindBelow(restored, cavityQuery).Status);
            Assert.IsTrue(restored.ArtworkVisual.IsVisible(520,200));
            Assert.AreNotSame(firstMask,restored.ArtworkVisual.Visibility);
            Assert.IsTrue(firstMask == null, "The previous session's visibility texture is disposed");
            Assert.AreEqual(100,Economy.GetGold(TerritoryOwner.Blue));
            Assert.IsEmpty(CannonTower.ActiveTowers);
            AddGroundingTerritory(TerritoryOwner.Blue, -3.25f);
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
