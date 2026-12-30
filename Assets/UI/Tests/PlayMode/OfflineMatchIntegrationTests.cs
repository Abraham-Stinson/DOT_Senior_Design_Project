#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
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
    public partial class OfflineMatchIntegrationTests
    {
        ScreenRouter ui;
        Keyboard keyboard;
        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode routing;
        bool previousDebug;
        bool previousSharedKeyboard;
        string previousProgressKey;
        float previousTimeScale;
        static readonly BattleMode[] soloModes = { BattleMode.Campaign, BattleMode.BattleVsAI };
        static readonly Key[] cutsceneSkipKeys = { Key.LeftShift, Key.RightShift };

        [UnitySetUp] public IEnumerator Open()
        {
            previousProgressKey = CampaignPreviewProgress.EditorTestSaveKey;
            CampaignPreviewProgress.EditorTestSaveKey = string.Empty;
            previousDebug = GameplayDebugTools.Enabled;
            GameplayDebugTools.Enabled = false;
            previousSharedKeyboard = LocalPvpDevices.AllowSharedKeyboard;
            LocalPvpDevices.AllowSharedKeyboard = true;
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
            CampaignPreviewProgress.EditorTestSaveKey = previousProgressKey;
            Time.timeScale = previousTimeScale;
            GameplayDebugTools.Enabled = previousDebug;
            LocalPvpDevices.AllowSharedKeyboard = previousSharedKeyboard;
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

        IEnumerator Launch(BattleMode mode,bool unlockedShield=false)
        {
            if (mode==BattleMode.Campaign)
            {
                Click("campaign"); Click("fight");
                yield return Until(() => ui.Current == Page.Dialogue && ui.launch.IntroductionPending, "Campaign story starts after Versus");
                var intro = Object.FindFirstObjectByType<CampaignIntroduction>();
                for (int i = 0; i < ui.catalog.dialogue.Length; i++)
                {
                    yield return Until(() => intro.LineIsComplete, "Reveal campaign dialogue");
                    yield return KeyPress(Key.Space);
                }
                yield return ContinuePastObjective(Key.Enter);
            }
            else
            {
                Click("skirmish");
                if (mode==BattleMode.LocalPvP) Click("local");
                else Click(Command.AI);
                Click("continue");
                // These legacy fixtures exercise the coordinate-specific Level_01 test map.
                typeof(ScreenRouter).GetField("skirmishMap", Private).SetValue(ui, BattleLaunchContext.DefaultMap);
                if (mode==BattleMode.LocalPvP)
                {
                    yield return KeyPress(Key.Enter);
                    if (unlockedShield)
                    {
                        var progress=Read<CampaignPreviewProgress>(ui,"progress");
                        Assert.IsTrue(progress.RecordResult(new BattleMatchResult(MatchWinner.Blue,BattleMode.Campaign,TerritoryOwner.Blue,1,true)));
                        Assert.IsTrue(progress.RecordResult(new BattleMatchResult(MatchWinner.Blue,BattleMode.Campaign,TerritoryOwner.Blue,2,true)));
                        ui.Inspect(Command.Choice,3);
                        ui.Execute(Command.Choice,3);
                        ui.Inspect(Command.Choice,13);
                        ui.Execute(Command.Choice,13);
                        yield return KeyPress(Key.X);
                        yield return KeyPress(Key.Backspace);
                    }
                    yield return KeyPress(Key.Space);
                    yield return KeyPress(Key.Space);
                    Assert.IsTrue(ui.IsArmyReady(0));
                    Assert.IsFalse(ui.launch.Busy);
                    yield return KeyPress(Key.Enter);
                    yield return KeyPress(Key.Enter);
                }
                else
                {
                    yield return KeyPress(Key.LeftShift);
                    yield return KeyPress(Key.Space);
                    yield return KeyPress(Key.Space);
                }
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

        IEnumerator ContinuePastObjective(Key key)
        {
            LevelObjectiveOverlay objective = null;
            yield return Until(() => (objective = Object.FindFirstObjectByType<LevelObjectiveOverlay>()) && objective.CanContinue,
                "Open objective after the letterbox closes");
            Assert.IsTrue(ui.launch.IntroductionPending);
            yield return KeyPress(key);
            yield return Until(() => ui.launch.IsActive, "Release the match after the objective");
        }

        IEnumerator SkipCampaignVictoryDialogue()
        {
            yield return Until(() => ui.Current == Page.Dialogue && ui.launch.Result.HasValue,
                "Campaign victory dialogue");
            yield return KeyPress(Key.LeftShift);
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
            var economy = Economy;
            int balance = economy.GetGold(team), charges = 0, paid = 0;
            void RecordCharge(TerritoryOwner owner, int current)
            {
                if (owner != team) return;
                if (current < balance)
                {
                    charges++;
                    paid += balance - current;
                }
                balance = current;
            }
            economy.GoldChanged += RecordCharge;
            try { yield return KeyPress(action); }
            finally { economy.GoldChanged -= RecordCharge; }
            Assert.IsTrue(placement.IsCarrying,$"{team} {slot} purchase");
            Assert.AreEqual(1, charges, "Purchase deducts gold once");
            Assert.AreEqual(cost, paid, "Purchase charge is independent of passive income and mine payments");
            yield return WaitForShipDeparture(zeppelin);
            Assert.IsNotEmpty(Nodes(placement),$"{team} {slot} valid nodes");
            Vector2 point=choose(Nodes(placement));
            if (inspectCarry != null) yield return inspectCarry(placement,point);
            Move(zeppelin,point+Vector2.up*(slot is Key.Digit1 or Key.Numpad1 ? .53f : 1.1f));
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

        [UnityTest] public IEnumerator CampaignCinematicKeepsMatchIdleThroughDialogue()
        {
            yield return KeyPress(Key.Enter);
            yield return Until(() => ui.Current == Page.Campaign, "Open Campaign with the menu keyboard");
            yield return KeyPress(Key.Space);
            bool visitedMission = false;
            yield return Until(() =>
            {
                visitedMission |= ui.Current == Page.Mission;
                return ui.launch.IsSceneReady;
            }, "Load Campaign_01");
            Assert.IsFalse(visitedMission);
            Assert.AreEqual(BattleCards.Starters, ui.launch.Context.BlueLoadout);
            Assert.AreEqual(BattleCards.Starters, ui.launch.Context.RedLoadout);
            Assert.IsTrue(ui.launch.IntroductionPending);
            Assert.IsFalse(ui.launch.IsActive);
            Assert.AreEqual("Campaign_01", SceneManager.GetActiveScene().name);
            var intro = Object.FindFirstObjectByType<CampaignIntroduction>();
            if (!intro)
            {
                yield return null;
                intro = Object.FindFirstObjectByType<CampaignIntroduction>();
            }
            Assert.IsNotNull(intro);
            var top = (RectTransform)intro.transform.Find("CinematicLetterbox/TopBar");
            var bottom = (RectTransform)intro.transform.Find("CinematicLetterbox/BottomBar");
            var blue = (RectTransform)intro.transform.Find("VersusScreen/PlayerGroup");
            var red = (RectTransform)intro.transform.Find("VersusScreen/EnemyGroup");
            var hud = Object.FindFirstObjectByType<BattleFieldHud>().GetComponentInParent<Canvas>();
            var field = Object.FindFirstObjectByType<BattleSessionBootstrap>();
            var ship = Ship(TerritoryOwner.Red);
            int health = ship.CurrentHealth, gold = Economy.GetGold(TerritoryOwner.Blue);
            var spawn = field.BluePosition;
            float size = Camera.main.orthographicSize;
            var viewport = Camera.main.rect;

            yield return Until(() => top.offsetMax.y > 0f && bottom.offsetMax.y < 0f, "Both bars slide into the frame");
            yield return Until(() => intro.CurrentPhase == CampaignIntroduction.Phase.Entering, "Fleet slide starts after letterbox");
            Assert.That(top.offsetMax.y, Is.EqualTo(0f).Within(.002f));
            Assert.That(bottom.offsetMax.y, Is.EqualTo(0f).Within(.002f));
            Assert.Less(blue.anchoredPosition.x, -480f);
            Assert.Greater(red.anchoredPosition.x, 480f);
            yield return Until(() => intro.CurrentPhase == CampaignIntroduction.Phase.Holding, "Fleet slide completes");
            float holdStart = Time.unscaledTime;
            Assert.That(blue.anchoredPosition.x, Is.EqualTo(-480f).Within(.002f));
            Assert.That(red.anchoredPosition.x, Is.EqualTo(480f).Within(.002f));
            Assert.IsNull(top.Find("SkipHint"));
            var commands = bottom.Find("DialogueContainer/Commands");
            var skip = commands.Find("SkipHint");
            var next = commands.Find("NextHint");
            Assert.IsFalse(skip.gameObject.activeInHierarchy);
            Assert.IsFalse(next.gameObject.activeInHierarchy);
            Assert.IsFalse(hud.enabled);
            Assert.IsFalse(ship.ApplyDamage(1));
            yield return Hold(.30f, Key.D, Key.X, Key.Enter, Key.Escape);
            yield return Until(() => intro.CurrentPhase == CampaignIntroduction.Phase.VersusExit, "Versus exits only after the hold");
            Assert.That(Time.unscaledTime - holdStart, Is.GreaterThanOrEqualTo(1.97f));
            var fleets = intro.transform.Find("VersusScreen").GetComponent<CanvasGroup>();
            yield return Until(() => fleets.alpha > 0f && fleets.alpha < 1f, "Versus group fades before dialogue");
            yield return Until(() => intro.CurrentPhase == CampaignIntroduction.Phase.Dialogue, "Versus yields to story");
            Assert.That(top.offsetMax.y, Is.EqualTo(0f).Within(.002f));
            Assert.That(bottom.offsetMax.y, Is.EqualTo(0f).Within(.002f));
            var bottomContent = bottom.Find("DialogueContainer");
            var line = bottomContent.Find("Line").GetComponent<TMPro.TMP_Text>();
            var speaker = bottomContent.Find("Speaker").GetComponent<TMPro.TMP_Text>();
            Assert.IsTrue(skip.gameObject.activeInHierarchy && next.gameObject.activeInHierarchy);
            Assert.IsTrue(skip.GetComponentsInChildren<Graphic>().All(graphic => !graphic.raycastTarget));
            Assert.IsTrue(next.GetComponentsInChildren<Graphic>().All(graphic => !graphic.raycastTarget));
            var skipCaption = skip.Find("Caption").GetComponent<TMPro.TMP_Text>();
            skipCaption.ForceMeshUpdate();
            Assert.AreEqual(1, skipCaption.textInfo.lineCount);
            Assert.IsFalse(skipCaption.isTextOverflowing);
            var nextCaption = next.Find("Action").GetComponent<TMPro.TMP_Text>();
            Assert.AreEqual(skipCaption.fontSize, nextCaption.fontSize);
            Assert.AreEqual(((RectTransform)skip).rect.height, ((RectTransform)next).rect.height);
            Assert.AreEqual(((RectTransform)skip.Find("Keycap")).rect.size,
                ((RectTransform)next.Find("SpaceKeycap")).rect.size);
            Assert.AreEqual(skipCaption.rectTransform.anchoredPosition.x, nextCaption.rectTransform.anchoredPosition.x);
            Assert.AreEqual(ui.catalog.dialogue[0].text, line.text);
            Assert.AreEqual(ui.catalog.dialogue[0].speakerDisplayName, speaker.text);
            yield return Until(() => line.maxVisibleCharacters > 0 && !intro.LineIsComplete, "First line types progressively");
            yield return Hold(.25f, Key.Space, Key.Enter);
            Assert.IsTrue(intro.LineIsComplete);
            Assert.AreEqual(ui.catalog.dialogue[0].text, line.text, "Holding Space must not advance");
            yield return KeyPress(Key.Enter);
            Assert.AreEqual(ui.catalog.dialogue[1].text, line.text);
            Assert.AreEqual(ui.catalog.dialogue[1].speakerDisplayName, speaker.text);
            Assert.IsFalse(intro.LineIsComplete);

            const string turkish = "ÇĞİÖŞÜ çğıöşü";
            foreach (char character in turkish.Where(character => character != ' '))
                Assert.IsTrue(line.font.HasCharacter(character), character.ToString());
            string longLine = string.Join(" ", Enumerable.Repeat(turkish, 9));
            intro.ShowDialogue(new CampaignDialogueLine { speakerDisplayName = "PRINCE", text = "<b>" + longLine + "</b>" });
            yield return Until(() => line.maxVisibleCharacters > 0, "Wrapped line starts typing");
            int wrappedLines = line.textInfo.lineCount;
            Assert.Greater(wrappedLines, 1);
            yield return KeyPress(Key.Space);
            Assert.AreEqual(longLine.Length, line.maxVisibleCharacters, "Rich Text tags do not count as characters");
            Assert.AreEqual(wrappedLines, line.textInfo.lineCount);
            Assert.IsFalse(line.isTextOverflowing);
            Assert.AreEqual(gold, Economy.GetGold(TerritoryOwner.Blue));
            Assert.AreEqual(health, ship.CurrentHealth);
            Assert.That(Vector3.Distance(spawn, field.BluePosition), Is.LessThan(.01f));
            Assert.AreEqual(viewport, Camera.main.rect);
            Assert.AreEqual(size, Camera.main.orthographicSize);
            Assert.IsFalse(ui.launch.IsActive);
            for (int index = 2; index < ui.catalog.dialogue.Length; index++)
            {
                yield return KeyPress(Key.Enter);
                Assert.AreEqual(ui.catalog.dialogue[index].text, line.text);
                yield return Until(() => intro.LineIsComplete, "Reveal the remaining Campaign lines");
            }
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space,Key.Enter));
            yield return Until(() => intro && intro.CurrentPhase == CampaignIntroduction.Phase.Closing,
                "Advance the fully visible final line once");
            Assert.IsFalse(skip.gameObject.activeInHierarchy || next.gameObject.activeInHierarchy);
            LevelObjectiveOverlay objective = null;
            yield return Until(() => (objective = Object.FindFirstObjectByType<LevelObjectiveOverlay>()) && objective.CanContinue,
                "Held dialogue keys reach, but do not skip, the objective");
            Assert.IsFalse(ui.launch.IsActive);
            Assert.IsFalse(hud.enabled);
            var match = field.GetComponent<BattleMatch>();
            Assert.IsNull(match.GameplayStartedAt);
            Assert.AreEqual(0d,match.ActiveGameplaySeconds);
            Assert.AreEqual(gold,Economy.GetGold(TerritoryOwner.Blue));
            Assert.AreEqual(health,ship.CurrentHealth);
            Assert.IsFalse(ship.ApplyDamage(1));
            Assert.IsFalse(Object.FindFirstObjectByType<CampaignIntroduction>());
            var panels = objective.transform.Find("ReferenceFrame/Content");
            foreach (string challenge in new[] {"Victory","Speed","Survival"})
                Assert.AreEqual("Campaign_Badge_Unearned",panels.Find(challenge+"/Star").GetComponent<Image>().sprite.name);
            var dim = objective.transform.Find("SpotlightDimmer").GetComponent<Image>();
            Assert.Greater(dim.material.GetVector("_Hole").z, 0f);
            var arrow = (RectTransform)objective.transform.Find("ReferenceFrame/EnemyTargetArrow");
            Assert.IsNotNull(arrow.GetComponent<CanvasRenderer>());
            var beforeBob = arrow.anchoredPosition;
            yield return KeyPress(Key.LeftShift);
            Assert.IsTrue(objective.CanContinue);
            yield return new WaitForSecondsRealtime(.10f);
            Assert.That(Mathf.Abs(arrow.anchoredPosition.y-beforeBob.y),Is.GreaterThan(.1f));
            yield return KeyPress(Key.Enter);
            yield return Until(() => ui.launch.IsActive && hud.enabled, "Start gameplay only after the close");
            Assert.IsNotNull(match.GameplayStartedAt);
            Assert.IsNull(Object.FindFirstObjectByType<LevelObjectiveOverlay>());
            yield return KeyPress(Key.X);
            yield return WaitForShipDeparture(Zeppelin(TerritoryOwner.Blue));
            yield return Hold(.35f, Key.D);
            Assert.Greater(field.BluePosition.x, spawn.x + .1f);
            yield return Until(() => Economy.GetGold(TerritoryOwner.Blue) > gold, "Passive income starts with the match");
            field.SetOfflinePaused(true);
            double elapsed = match.ActiveGameplaySeconds;
            yield return new WaitForSecondsRealtime(.25f);
            Assert.AreEqual(elapsed,match.ActiveGameplaySeconds);
            field.SetOfflinePaused(false);
            yield return null;
            Assert.IsTrue(ship.ApplyDamage(health));
            yield return Until(() => match.Result.HasValue, "Real destroyed enemy HQ produces a result");
            Assert.That(match.Result.Value.CampaignMetrics?.ActiveSeconds, Is.GreaterThan(0d));
            var sessionProgress = Read<CampaignPreviewProgress>(ui,"progress");
            Assert.AreEqual(CampaignChallenge.Victory | CampaignChallenge.Survival,
                sessionProgress.ChallengesFor(1));
            yield return SkipCampaignVictoryDialogue();
            yield return Until(() => ui.CampaignResult && ui.CampaignResult.InputReady, "Campaign result navigation is ready");
            yield return null;
            yield return KeyPress(Key.DownArrow);
            yield return KeyPress(Key.Enter);
            yield return Until(() => ui.Current == Page.Campaign && !ui.launch.Busy, "Return to Campaign after victory");
            var counter = ui.View.transform.Find("ScreenOverlay/CampaignProgress/Counter").GetComponent<TMPro.TMP_Text>();
            Assert.AreEqual("1 / 10",counter.text);
        }

        [UnityTest] public IEnumerator CampaignDialogueSkipClosesOnceAndResetsOnReentry(
            [ValueSource(nameof(cutsceneSkipKeys))] Key shift)
        {
            var intro = default(CampaignIntroduction);
            yield return OpenStory();
            Assert.IsFalse(intro.LineIsComplete);
            var bottom = intro.transform.Find("CinematicLetterbox/BottomBar/DialogueContainer");
            var commands = bottom.Find("Commands");
            Assert.IsTrue(commands.gameObject.activeInHierarchy);
            yield return KeyPress(shift == Key.RightShift ? new[] { shift, Key.Space } : new[] { shift });
            Assert.AreEqual(CampaignIntroduction.Phase.Closing, intro.CurrentPhase);
            Assert.IsFalse(bottom.gameObject.activeInHierarchy || commands.gameObject.activeInHierarchy);
            Assert.IsTrue(ui.launch.IntroductionPending);
            Assert.IsFalse(ui.launch.IsActive);
            yield return ContinuePastObjective(shift == Key.RightShift ? Key.Enter : Key.Space);
            Assert.IsFalse(ui.launch.IntroductionPending);
            yield return KeyPress(shift);
            Assert.IsTrue(ui.launch.IsActive);
            Assert.IsNull(Object.FindFirstObjectByType<CampaignIntroduction>());

            if (shift == Key.RightShift)
            {
                ui.launch.Leave();
                yield return Until(() => ui.Current == Page.MainMenu && !ui.launch.Busy, "Return to menu after skip");
                yield return OpenStory();
                var speaker = intro.transform.Find("CinematicLetterbox/BottomBar/DialogueContainer/Speaker").GetComponent<TMPro.TMP_Text>();
                Assert.AreEqual(ui.catalog.dialogue[0].speakerDisplayName, speaker.text);
                Assert.IsFalse(intro.LineIsComplete);
                Assert.IsFalse(ui.launch.IsActive);
            }

            IEnumerator OpenStory()
            {
                Click("campaign");
                yield return KeyPress(Key.Enter);
                yield return Until(() => ui.Current == Page.Dialogue && ui.launch.IntroductionPending, "Reach first story line");
                intro = Object.FindFirstObjectByType<CampaignIntroduction>();
                Assert.IsNotNull(intro);
            }
        }

        [UnityTest] public IEnumerator CampaignArtworkStartsThroughMainMenu()
        {
            yield return Launch(BattleMode.Campaign);
            Assert.AreEqual(BattleLaunchContext.CampaignMap, SceneManager.GetActiveScene().name);
            var fields = Object.FindObjectsByType<DestructibleTerrain>(FindObjectsSortMode.None).OrderBy(t => t.TerrainId).ToArray();
            CollectionAssert.AreEqual(new[] { 11, 12, 13 }, fields.Select(t => t.TerrainId));
            var maskSizes = new[] { new Vector2Int(240, 272), new Vector2Int(544, 384), new Vector2Int(136, 76) };
            for (int i = 0; i < fields.Length; i++)
            {
                var field = fields[i];
                Assert.That(field.Artwork.CollisionResolution, Is.EqualTo(maskSizes[i]));
                Assert.That(field.Artwork.ArtworkResolution, Is.EqualTo(maskSizes[i] * 3));
                Assert.That(field.Mask.Resolution, Is.EqualTo(64));
                Assert.AreEqual(1, field.Topology.ComponentCount);
                Assert.Positive(field.GetComponent<TerrainColliderBuilder>().GeneratedShapeCount);
                var layers = field.transform.Find("Terrain artwork");
                Assert.AreEqual(3, layers.childCount);
                CollectionAssert.AreEquivalent(new[] { -1, 0, 24 }, layers.GetComponentsInChildren<SpriteRenderer>().Select(r => r.sortingOrder));
            }

            CheckBerth(TerritoryOwner.Blue, false);
            CheckBerth(TerritoryOwner.Red, false);
            Assert.IsEmpty(CannonTower.ActiveTowers);
            Assert.AreEqual(2, GoldDeposit.ActiveDeposits.Count);
            Assert.AreEqual(11, Resource(1).TerrainId);
            Assert.AreEqual(12, Resource(2).TerrainId);
            foreach (var ore in GoldDeposit.ActiveDeposits)
            {
                Assert.That(ore.transform.Find("Visual").GetComponent<SpriteRenderer>().sprite.pixelsPerUnit, Is.EqualTo(400f));
                Assert.IsTrue(HasDepositGlow(ore));
            }
            Assert.That(Camera.main.orthographicSize, Is.EqualTo(5.625f));
            var resource = Resource(2);
            var territory = Object.FindFirstObjectByType<TerritorySystem>();
            Assert.AreEqual(TerritoryCoverage.None, territory.GetCoverage(resource.Position));
            foreach (var team in new[] { TerritoryOwner.Red, TerritoryOwner.Blue })
            {
                var source = AddGroundingTerritory(team, resource.Position.x);
                source.transform.position = resource.Position;
                source.Configure(team, .4f);
                yield return null;
                Assert.AreEqual(team == TerritoryOwner.Red ? TerritoryCoverage.Red : TerritoryCoverage.Contested,
                    territory.GetCoverage(resource.Position));
                Assert.IsTrue(HasDepositGlow(resource));
            }
            var sparkle = resource.transform.Find("Visual/Gold Deposit Sparkle").GetComponent<SpriteRenderer>();
            yield return Until(() => sparkle.enabled && sparkle.color.a > .2f, "Visible sparkle animates in contested territory");
            yield return Until(() => !sparkle.enabled, "Sparkle pauses between pulses");
        }

        [UnityTest] public IEnumerator CampaignTerracesAreReachableFromBothShips()
        {
            bool oldUnlock = BattleCards.EditorUnlockEnabled;
            try
            {
                BattleCards.EditorUnlockEnabled = true;
                ushort hand = (ushort)(BattleCards.Starters | BattleCards.EncodeSlot(BattleCards.Shield, 3, true));
                ui.launch.LaunchOffline(new BattleLaunchContext(BattleMode.LocalPvP, 0, 0, hand, hand,
                    mapId: BattleLaunchContext.CampaignMap));
            }
            finally { BattleCards.EditorUnlockEnabled = oldUnlock; }
            yield return Until(() => ui.launch.IsActive, "Campaign map opens in two-seat test setup");
            var blue = TerritoryOwner.Blue;
            var red = TerritoryOwner.Red;
            Economy.AddGold(blue, 160);
            yield return KeyPress(Key.X, Key.Backspace);
            yield return WaitForShipDeparture(Zeppelin(blue));
            yield return WaitForShipDeparture(Zeppelin(red));

            yield return CampaignBalloon(blue, new Vector2(-7, -2));
            yield return CampaignBalloon(blue, new Vector2(-5, -1));
            var ore = Resource(1);
            yield return BuyAndPlace(blue, Key.Digit2, 15, nodes => NearX(nodes, ore.Position.x));
            var mine = MiningCamp.Active.Single();
            Assert.AreSame(ore, mine.Deposit);
            Assert.IsFalse(HasDepositGlow(ore));
            yield return Until(() => mine.GoldPerSecond > 0, "Island_01 mine produces gold");

            yield return CampaignBalloon(red, new Vector2(7, -2));
            yield return BuyAndPlace(red, Key.Numpad4, 45, nodes => NearX(nodes, 6));
            var shield = Object.FindFirstObjectByType<ShieldTower>();
            Assert.AreEqual(12, shield.GetComponent<BuildingSupport>().SourceTerrain.TerrainId);

            foreach (var point in new[] { new Vector2(-3, -1), new Vector2(-1, 0), new Vector2(1, 1), new Vector2(2, 2) })
                yield return CampaignBalloon(blue, point);
            yield return BuyAndPlace(blue, Key.Digit3, 45, nodes => NearX(nodes.Where(p => p.y > 1.8f).ToArray(), 3));
            var cannon = CannonTower.ActiveTowers.Single();
            var support = cannon.GetComponent<BuildingSupport>();
            var floating = support.SourceTerrain;
            Assert.AreEqual(13, floating.TerrainId);
            yield return Until(() => cannon.GetComponent<BuildingConstruction>().Completed, "Floating island cannon completes");
            var actor = cannon.GetComponent<BuildingActor>();
            BuildingDestruction? destroyed = null;
            actor.Destroyed += result => destroyed = result;
            Assert.Positive(CutAt(floating, cannon.GetComponent<BuildingFootprint>().GroundAnchor, 64));
            yield return Until(() => destroyed.HasValue, "Building falls from the floating island onto Island_02");
            Assert.That(destroyed.Value.Reason, Is.EqualTo(DestructionReason.DifferentTerrain));

            Move(Zeppelin(blue), mine.transform.position);
            yield return Hold(1.7f, Key.X);
            yield return Until(() => HasDepositGlow(ore), "Selling releases the ore visuals");
        }

        [UnityTest] public IEnumerator CampaignCannonDamageKeepsIndependentMasksAndRelocatesGold()
        {
            yield return Launch(BattleMode.Campaign);
            var blue = TerritoryOwner.Blue;
            Economy.AddGold(blue, 40);
            yield return CampaignBalloon(blue, new Vector2(-7, -2));
            yield return CampaignBalloon(blue, new Vector2(-5, -1));
            yield return BuyAndPlace(blue, Key.Digit3, 45, nodes => NearX(nodes, -6));
            var cannon = CannonTower.ActiveTowers.Single();
            yield return Until(() => cannon.GetComponent<BuildingConstruction>().Completed, "Shooter completes");
            var island = cannon.GetComponent<BuildingSupport>().SourceTerrain;
            var remaining = Object.FindObjectsByType<DestructibleTerrain>(FindObjectsSortMode.None)
                .Where(t => t != island).ToDictionary(t => t, t => (t.Mask.Checksum(), t.Topology.Revision));
            var ore = Resource(1);
            Vector2 start = ore.Position;
            yield return ShootGroundAt(cannon, island, start + Vector2.right * .06f, 3, .09f);
            var column = island.Grid.WorldToCell(start - Vector2.up * .04f);
            Assert.IsFalse(island.Mask.IsSolid(column.x, column.y));
            Assert.IsFalse(island.ArtworkVisual.IsVisible(column.x, column.y));
            foreach (var entry in remaining)
            {
                Assert.That(entry.Key.Mask.Checksum(), Is.EqualTo(entry.Value.Item1));
                Assert.That(entry.Key.Topology.Revision, Is.EqualTo(entry.Value.Item2));
                Assert.AreNotSame(island.ArtworkVisual.Visibility, entry.Key.ArtworkVisual.Visibility);
            }
            Assert.IsTrue(HasDepositGlow(ore));
            yield return Until(() => ore.IsAvailable && ore.Position.y < start.y - .05f, "Cannon crater relocates the ore");
            Assert.AreEqual(11, ore.TerrainId);
            yield return CampaignBalloon(blue, new Vector2(-3, -2));
            Assert.AreEqual(TerritoryCoverage.Blue, Object.FindFirstObjectByType<TerritorySystem>().GetCoverage(ore.Position));
            yield return BuyAndPlace(blue, Key.Digit2, 15, nodes => NearX(nodes, ore.Position.x));
            var mine = MiningCamp.Active.Single();
            Assert.AreSame(ore, mine.Deposit);
            mine.GetComponent<CombatHealth>().ApplyDamage(100);
            yield return Until(() => HasDepositGlow(ore), "Destroyed camp releases the R1 visuals");
        }

        [UnityTest] public IEnumerator CampaignOrganicProjectileCutsUpdateArtworkColliderAndSupport()
        {
            yield return Launch(BattleMode.Campaign);
            var blue = TerritoryOwner.Blue;
            AddGroundingTerritory(blue, -1f).Configure(blue, 4f);
            yield return BuyAndPlace(blue, Key.Digit3, 45, nodes => NearX(nodes, -1f));
            var cannon = CannonTower.ActiveTowers.Single();
            yield return Until(() => cannon.GetComponent<BuildingConstruction>().Completed, "Supported cannon completes");
            var support = cannon.GetComponent<BuildingSupport>();
            var terrain = support.SourceTerrain;
            var collider = terrain.GetComponent<CustomCollider2D>();
            var anchor = cannon.GetComponent<BuildingFootprint>().GroundAnchor;
            var visual = terrain.ArtworkVisual;
            yield return Shoot(anchor.x + 1.05f, .30f, 1);
            var previousEdges = new List<Vector2Int>();
            for (int y = 0; y < terrain.Mask.PixelHeight; y++)
            for (int x = 0; x < terrain.Mask.PixelWidth; x++)
                if (visual.EdgeShade(x, y) > 0) previousEdges.Add(new Vector2Int(x, y));
            Assert.IsNotEmpty(previousEdges);

            yield return Shoot(anchor.x + .89f, .30f, 1);
            var erasedRim = previousEdges.FindAll(p => terrain.Mask.WasRemoved(p.x, p.y));
            Assert.IsNotEmpty(erasedRim, "Second live projectile overlaps the first edge");
            foreach (var p in erasedRim)
            {
                Assert.Zero(visual.EdgeShade(p.x, p.y));
                Assert.IsFalse(visual.IsVisible(p.x, p.y));
                Assert.IsFalse(collider.OverlapPoint(terrain.Grid.CellToWorld((Vector2)p + Vector2.one * .5f)));
            }

            Assert.AreSame(terrain, support.SourceTerrain);
            yield return Shoot(anchor.x, .60f, 3);
            Assert.That(support.Phase, Is.Not.EqualTo(BuildingPhase.Grounded), "Projectile removes the support beneath the cannon");
            yield return Until(() => !support || support.Phase == BuildingPhase.Grounded,
                "Existing support system settles or clears the cannon");
            if (support) Assert.Less(cannon.GetComponent<BuildingFootprint>().GroundAnchor.y, anchor.y - .1f);

            var rock = Shader.PropertyToID("_CutRock");
            var block = new MaterialPropertyBlock();
            foreach (var renderer in terrain.transform.Find("Terrain artwork").GetComponentsInChildren<SpriteRenderer>())
            {
                renderer.GetPropertyBlock(block);
                Assert.AreSame(visual.Visibility, block.GetTexture(ArtworkTerrainVisual.VisibilityMask));
                Assert.AreEqual(renderer.name == "Terrain Body" ? 1f : 0f, block.GetFloat(rock));
            }

            IEnumerator Shoot(float x, float radius, int level)
            {
                var contact = Physics2D.RaycastAll(new Vector2(x, anchor.y + 1.3f), Vector2.down, 4f)
                    .First(hit => hit.collider == collider).point;
                var origin = contact + Vector2.up * .45f;
                var projectile = Object.Instantiate(Placement(blue).FindShotPrefab(), origin, Quaternion.identity);
                SceneManager.MoveGameObjectToScene(projectile.gameObject, terrain.gameObject.scene);
                int revision = terrain.Topology.Revision;
                projectile.Launch(blue, Vector2.down * 4f, level, level == 1 ? 5 : 10, radius);
                yield return Until(() => terrain.Topology.Revision > revision, "Real projectile cuts this terrain");
                Physics2D.SyncTransforms();
            }
        }

        [UnityTest] public IEnumerator CampaignDamagedTerraceSupportsLandingAndNewBuildings()
        {
            yield return Launch(BattleMode.Campaign);
            var blue = TerritoryOwner.Blue;
            AddGroundingTerritory(blue, -1f).Configure(blue, 4f);
            yield return BuyAndPlace(blue, Key.Digit3, 45, nodes => NearX(nodes, -1f));
            var cannon = CannonTower.ActiveTowers.Single();
            yield return Until(() => cannon.GetComponent<BuildingConstruction>().Completed, "Cannon completes");
            var support = cannon.GetComponent<BuildingSupport>();
            var mainland = support.SourceTerrain;
            Assert.AreEqual(12, mainland.TerrainId);
            Vector2 baseBefore = cannon.GetComponent<BuildingFootprint>().GroundAnchor;
            float column = Object.FindFirstObjectByType<TerritorySystem>().SnapToGrid(new Vector2(-1f, 0f)).x;
            Assert.That(baseBefore.x, Is.EqualTo(column).Within(.01f));
            int fragment = support.SourceComponent;

            CutMiningBench(mainland, baseBefore, 36);
            Assert.AreEqual(BuildingPhase.Falling, support.Phase);
            yield return Until(() => support && support.Phase == BuildingPhase.Grounded,
                "Cannon lands on the connected damaged terrace");
            Assert.AreSame(mainland, support.SourceTerrain);
            Assert.AreEqual(fragment, support.SourceComponent);
            Assert.That(cannon.GetComponent<BuildingFootprint>().GroundAnchor.y, Is.LessThan(baseBefore.y - .20f));

            Move(Zeppelin(blue), cannon.transform.position);
            yield return Hold(1.7f, Key.X);
            yield return Until(() => CannonTower.ActiveTowers.Count == 0, "Damaged site is no longer occupied");
            yield return BuyAndPlace(blue, Key.Digit3, 45, nodes => NearX(nodes, baseBefore.x));
            var replacement = CannonTower.ActiveTowers.Single().GetComponent<BuildingFootprint>();
            Assert.That(replacement.GroundAnchor.x, Is.EqualTo(column).Within(.4f + 36 * mainland.Mask.CellSize));
            Assert.AreSame(mainland, replacement.GetComponent<BuildingSupport>().SourceTerrain);
            Assert.That(replacement.GroundAnchor.y, Is.LessThan(baseBefore.y - .15f));
        }

        [UnityTest] public IEnumerator CampaignStaticEnvironmentKeepsUnderwaterProjectileCutsVisible()
        {
            yield return Launch(BattleMode.Campaign);
            var environment = GameObject.Find("Environment").transform;
            var sea = environment.Find("Sea");
            var surface = sea.Find("Surface").GetComponent<SpriteRenderer>();
            var original = sea.Find("SeaVisual").GetComponent<SpriteRenderer>();
            var overlay = sea.Find("UnderwaterOverlay").GetComponent<SpriteRenderer>();
            var sky = environment.Find("Background/Sky").GetComponent<SpriteRenderer>();
            Assert.IsFalse(original.enabled);
            Assert.That(surface.transform.position.y, Is.EqualTo(original.bounds.max.y).Within(.001f));
            Assert.That(surface.transform.position.y, Is.EqualTo(-3.4f).Within(.001f));
            Assert.That(overlay.bounds.max.y, Is.EqualTo(surface.transform.position.y).Within(.001f));
            Assert.That(overlay.bounds.min.y, Is.LessThan(-5.625f));
            Assert.That(sky.bounds.min.x, Is.LessThan(-10f));
            Assert.That(sky.bounds.max.x, Is.GreaterThan(10f));
            Assert.That(sky.bounds.min.y, Is.LessThan(-5.625f));
            Assert.That(sky.bounds.max.y, Is.GreaterThan(5.625f));
            Assert.That(overlay.sortingOrder, Is.LessThan(surface.sortingOrder));
            Assert.IsEmpty(sea.GetComponentsInChildren<Collider2D>(true));

            var island = Object.FindObjectsByType<DestructibleTerrain>(FindObjectsSortMode.None).Single(field => field.TerrainId == 11);
            Vector2 sample = new(-6.22f, -3.75f);
            Vector2Int cell = island.Grid.WorldToCell(sample);
            Assert.IsTrue(island.Mask.IsSolid(cell.x, cell.y));
            Color rock = RenderTerrainPixel(sample);
            overlay.enabled = false;
            Color dryRock = RenderTerrainPixel(sample);
            overlay.enabled = true;
            Assert.Greater(rock.b, dryRock.b, "Submerged rock is tinted blue");

            var projectile = Object.Instantiate(Placement(TerritoryOwner.Blue).FindShotPrefab(),
                new Vector3(-6.73f, sample.y, 0f), Quaternion.identity);
            int revision = island.Topology.Revision;
            projectile.Launch(TerritoryOwner.Blue, Vector2.right * 4f, 3, 10, .60f);
            yield return Until(() => island.Topology.Revision > revision, "Cannon projectile cuts the submerged rock");
            Assert.IsFalse(island.Mask.IsSolid(cell.x, cell.y));
            Assert.IsFalse(island.ArtworkVisual.IsVisible(cell.x, cell.y));
            yield return Until(() => !projectile, "Cannon impact finishes");
            Color water = RenderTerrainPixel(sample);
            var artwork = island.transform.Find("Terrain artwork").gameObject;
            artwork.SetActive(false);
            Color waterWithoutIsland = RenderTerrainPixel(sample);
            artwork.SetActive(true);
            Assert.That(ColorDistance(water, waterWithoutIsland), Is.LessThan(.015f), "The hole shows only the environment");
            Assert.That(ColorDistance(water, rock), Is.GreaterThan(.06f), "The cut visibly changes the submerged pixel");
        }

        static readonly Key[] waterDeathCards = { Key.Digit3, Key.Digit4, Key.Digit2 };

        [UnityTest] public IEnumerator CampaignFallingBuildingReachesItsWaterDeathPoint(
            [ValueSource(nameof(waterDeathCards))] Key card)
        {
            bool oldUnlock = BattleCards.EditorUnlockEnabled;
            try
            {
                BattleCards.EditorUnlockEnabled = true;
                ushort hand = (ushort)(BattleCards.Starters | BattleCards.EncodeSlot(BattleCards.Shield, 3, true));
                ui.launch.LaunchOffline(new BattleLaunchContext(BattleMode.Campaign, 1, 0, hand, BattleCards.Starters,
                    mapId: BattleLaunchContext.CampaignMap));
            }
            finally { BattleCards.EditorUnlockEnabled = oldUnlock; }
            yield return Until(() => ui.launch.IsActive && SceneManager.GetActiveScene().name == BattleLaunchContext.CampaignMap,
                "Campaign is active");
            var blue = TerritoryOwner.Blue;
            var sea = Object.FindFirstObjectByType<SeaLevel>();
            AddGroundingTerritory(blue, -5).Configure(blue, 4f);
            bool mineCard = card == Key.Digit2;
            yield return BuyAndPlace(blue, card, mineCard ? 15 : 45, nodes => NearX(nodes, mineCard ? -3.60417f : -6f));
            var footprint = BuildingFootprint.ActiveBuildings.Single();
            var actor = footprint.GetComponent<BuildingActor>();
            var support = footprint.GetComponent<BuildingSupport>();
            var marker = footprint.GetComponentInChildren<WaterDeathPoint>();
            var field = support.SourceTerrain;
            var ore = Resource(1);
            Vector3 markerOffset = marker.transform.localPosition;
            float expectedOffset = card == Key.Digit3 ? -.3775f : card == Key.Digit4 ? -.3675f : -.2425f;
            Assert.That(markerOffset.y, Is.EqualTo(expectedOffset).Within(.0001f));
            Assert.IsNull(marker.GetComponent<Collider2D>());
            yield return Until(() => footprint.GetComponent<BuildingConstruction>().Completed, "Structure completes");
            if (mineCard) yield return Until(() => footprint.GetComponent<MiningCamp>().GoldPerSecond > 0, "Mine pays gold");

            int notifications = 0;
            actor.Destroyed += _ => notifications++;
            Vector2 start = footprint.GroundAnchor;
            int radius = Mathf.CeilToInt((start.y - sea.Height + .24f) * field.Mask.Resolution);
            int removed = 0;
            for (int i = -2; i <= 2; i++) removed += CutAt(field, start + Vector2.right * (.20f * i), radius);
            Assert.Positive(removed);
            Assert.AreEqual(BuildingPhase.Falling, support.Phase);
            var belowWater = DynamicSurfaceSolver.FindBelow(field, new SurfaceQuery(new Vector2(start.x, sea.Height), 0f, 1.2f));
            Assert.IsTrue(belowWater.Found, "Solid submerged floor still exists");
            Assert.Less(belowWater.Contact.y, sea.Height);

            for (int i = 0; i < 1800 && footprint.GroundAnchor.y > sea.Height && !actor.Destruction.HasValue; i++)
                support.Step(.001f);
            Assert.That(footprint.GroundAnchor.y, Is.LessThanOrEqualTo(sea.Height));
            Assert.That(marker.transform.position.y, Is.GreaterThan(sea.Height));
            Assert.IsFalse(actor.Destruction.HasValue, "Base enters water before the platform top");

            for (int i = 0; i < 600 && !actor.Destruction.HasValue; i++) support.Step(.001f);
            Assert.IsTrue(actor.Destruction.HasValue);
            var result = actor.Destruction.Value;
            Assert.AreEqual(DestructionReason.WaterDeath, result.Reason);
            Assert.That((result.Position + result.Rotation * markerOffset).y, Is.EqualTo(sea.Height).Within(.001f));
            Assert.IsFalse(footprint.gameObject.activeSelf);
            Assert.IsFalse(BuildingFootprint.ActiveBuildings.Contains(footprint));
            Assert.IsEmpty(sea.GetComponentsInChildren<CannonProjectile>(), "Water VFX does not spawn a gameplay shell");
            support.Step(.02f);
            Assert.IsFalse(actor.TryDestroy(DestructionReason.WaterDeath));
            Assert.AreEqual(1, notifications);
            Assert.IsEmpty(sea.GetComponentsInChildren<CannonProjectile>());
            if (mineCard)
            {
                Assert.IsFalse(ore.IsOccupied);
                Assert.That(Economy.IncomePerMinute(blue), Is.EqualTo(60f));
                yield return Until(() => ore.IsAvailable && ore.Position.y < sea.Height, "The released deposit still settles under water");
            }
            Assert.IsTrue(Ship(blue).isActiveAndEnabled);
            Assert.IsTrue(Zeppelin(blue).gameObject.activeInHierarchy);
        }

        [UnityTest] public IEnumerator StormbreakerWestFoundationCutDropsItsCannonIntoTheSea()
        {
            ui.launch.LaunchOffline(new BattleLaunchContext(BattleMode.Campaign, 3, 2,
                BattleCards.Starters, BattleCards.Starters, mapId: BattleLaunchContext.CampaignThirdMap, campaignVictory: 2));
            yield return Until(() => ui.launch.IsActive && SceneManager.GetActiveScene().name == BattleLaunchContext.CampaignThirdMap,
                "Stormbreaker is active");
            var blue = TerritoryOwner.Blue;
            AddGroundingTerritory(blue, -5).Configure(blue, 4f);
            yield return BuyAndPlace(blue, Key.Digit3, 45, nodes => NearX(nodes.Where(node => node.x < -5).ToArray(), -6));
            var footprint = BuildingFootprint.ActiveBuildings.Single(building =>
                building.Owner == blue && building.GetComponent<CannonTower>());
            var actor = footprint.GetComponent<BuildingActor>();
            var support = footprint.GetComponent<BuildingSupport>();
            var field = support.SourceTerrain;
            var sea = Object.FindFirstObjectByType<SeaLevel>();
            Assert.AreEqual(31, field.TerrainId);
            yield return Until(() => footprint.GetComponent<BuildingConstruction>().Completed, "West cannon completed");

            var unaffected = Object.FindObjectsByType<DestructibleTerrain>(FindObjectsSortMode.None)
                .Single(terrain => terrain.TerrainId == 34);
            uint checksum = unaffected.Mask.Checksum();
            BuildingDestruction? destruction = null;
            actor.Destroyed += result => destruction = result;
            Vector2 anchor = footprint.GroundAnchor;
            int radius = Mathf.CeilToInt((anchor.y - sea.Height + .24f) * field.Mask.Resolution);
            int removed = 0;
            for (int i = -2; i <= 2; i++) removed += CutAt(field, anchor + Vector2.right * (.20f * i), radius);
            Assert.Positive(removed);
            Assert.AreEqual(checksum, unaffected.Mask.Checksum());
            Assert.AreEqual(BuildingPhase.Falling, support.Phase);
            yield return Until(() => destruction.HasValue, "West cannon reaches its water death point");
            Assert.AreEqual(DestructionReason.WaterDeath, destruction.Value.Reason);
            Assert.IsFalse(footprint && footprint.gameObject.activeSelf);
        }

        [UnityTest] public IEnumerator CampaignWaterlineRejectsGroundAndOreWhileAirNodesRemainUsable()
        {
            yield return Launch(BattleMode.Campaign);
            var blue = TerritoryOwner.Blue;
            var sea = Object.FindFirstObjectByType<SeaLevel>();
            Vector3 original = sea.transform.position;
            var placement = Placement(blue);
            AddGroundingTerritory(blue, -5).Configure(blue, 4f);
            IEnumerator RejectAtWaterline(BuildingPlacementController controller, Vector2 node)
            {
                Move(Zeppelin(blue), node + Vector2.up * 1.1f);
                yield return Until(() => controller.Captured, "A dry ground candidate can be captured");
                var pose = Read<BuildingGroundPose?>(placement, "capturedGroundPose").Value;
                sea.transform.position = new Vector3(original.x, pose.Surface.Contact.y, original.z);
                Assert.IsFalse(controller.TryPlaceBuilding(), "Final placement rejects the captured surface at the waterline");
                Assert.IsFalse(controller.Captured);
                Assert.IsFalse(Nodes(controller).Any(p => Vector2.Distance(p, node) < .01f));
                Assert.IsTrue(Read<IList>(controller, "nodes").Cast<object>().All(candidate =>
                    ((Vector2)candidate.GetType().GetField("VisualAnchor").GetValue(candidate)).y > sea.Height),
                    "Even invalid ground markers stay off the submerged surface");
                sea.transform.position = original;
                yield return Until(() => controller.Captured, "The dry candidate returns on the next refresh");
            }
            yield return BuyAndPlace(blue, Key.Digit3, 45, nodes => NearX(nodes, -6f), RejectAtWaterline);
            Assert.AreEqual(1, CannonTower.ActiveTowers.Count);

            var ore = Resource(1);
            yield return BuyMineToCarry(blue);
            var gold = NearX(Nodes(placement), ore.Position.x);
            sea.transform.position = new Vector3(original.x, ore.Position.y + .01f, original.z);
            Move(Zeppelin(blue), gold + Vector2.up * 1.1f);
            Assert.IsFalse(placement.TryPlaceBuilding());
            Assert.IsFalse(placement.Captured);
            Assert.IsFalse(Nodes(placement).Any(p => Mathf.Abs(p.x - gold.x) < .12f));
            Assert.IsTrue(ore.IsAvailable);
            yield return KeyPress(Key.X);
            sea.transform.position = new Vector3(original.x, -1.9f, original.z);
            yield return CampaignBalloon(blue, new Vector2(-6.75f, -2.25f));
        }

        IEnumerator CampaignBalloon(TerritoryOwner team, Vector2 point)
        {
            yield return BuyAndPlace(team, team == TerritoryOwner.Blue ? Key.Digit1 : Key.Numpad1, 20,
                nodes =>
                {
                    var selected = nodes.OrderBy(node => (node - point).sqrMagnitude).First();
                    Assert.That(Vector2.Distance(selected, point), Is.LessThanOrEqualTo(TerritorySystem.PlacementNodeSpacing));
                    point = selected;
                    return selected;
                });
            var building = BuildingFootprint.ActiveBuildings.Single(b => Vector2.Distance(b.Center, point) < .01f);
            yield return Until(() => building.GetComponent<BuildingConstruction>().Completed, "Balloon extends territory");
        }

        static bool HasDepositGlow(GoldDeposit ore)
        {
            var glow = ore.transform.Find("Visual/Gold Deposit Glow").GetComponent<SpriteRenderer>();
            return glow.enabled && glow.gameObject.activeInHierarchy;
        }

        [UnityTest] public IEnumerator RealBalloonAboveGroundNodeAllowsCannonPurchaseCaptureAndBuild()
        {
            yield return Launch(BattleMode.LocalPvP, true);
            var team = TerritoryOwner.Blue;
            yield return BuyAndPlace(team, Key.Digit1, 20, nodes => NearX(nodes.Where(p => p.y == -2).ToArray(), -6));
            yield return Until(() => TerritorySource.ActiveSources.Any(s => s.Owner == team && s.Radius == 2.25f),
                "First balloon extends coverage");
            yield return BuyAndPlace(team, Key.Digit1, 20, nodes => nodes.Single(p => p == new Vector2(-5, -1)));
            yield return Until(() => TerritorySource.ActiveSources.Count(s => s.Owner == team && s.Radius == 2.25f) == 2,
                "Balloon directly above the flat ground");
            yield return BuyAndPlace(team, Key.Digit3, 45, nodes => nodes.Single(p => Mathf.Abs(p.x + 5) < .02f));
            var cannon = CannonTower.ActiveTowers.Single();
            Assert.That(cannon.transform.position.x, Is.EqualTo(-5f).Within(.02f));
            var occupied = (Vector2)cannon.transform.position;
            Economy.AddGold(team, 45);
            yield return BuyAndPlace(team, Key.Digit4, 45, nodes =>
            {
                Assert.IsFalse(nodes.Any(p => Vector2.Distance(p, occupied) < .15f), "Cannon still reserves its ground node");
                return NearX(nodes, -4f);
            });
            Assert.IsTrue(ShieldTower.ActiveTowers.Any(t => t.Owner == team));
        }

        [UnityTest] public IEnumerator GroundCargoExtendsAndRetractsAcrossRealPlacementFrames()
        {
            yield return Launch(BattleMode.LocalPvP, true);
            const float carriedScale = .45f;
            AddGroundingTerritory(TerritoryOwner.Blue, -3.25f);
            AddGroundingTerritory(TerritoryOwner.Red, 3.25f);
            yield return BuyAndPlace(TerritoryOwner.Blue, Key.Digit3, 45, nodes => NearX(nodes, -4f), CheckMotion);
            yield return BuyAndPlace(TerritoryOwner.Red, Key.Numpad4, 45, ClosestToCenter, CheckMotion);
            // Use a different Blue ground contact from the Cannon fixture.
            yield return BuyAndPlace(TerritoryOwner.Blue, Key.Digit2, 15, nodes => NearX(nodes, -5f), CheckMotion);
            Assert.IsTrue(CannonTower.ActiveTowers.Any(t => t.Owner == TerritoryOwner.Blue));
            Assert.IsTrue(ShieldTower.ActiveTowers.Any(t => t.Owner == TerritoryOwner.Red));
            Assert.IsTrue(MiningCamp.Active.Any(m => m.Deposit));

            IEnumerator CheckMotion(BuildingPlacementController placement, Vector2 node)
            {
                var tender = Zeppelin(placement.Owner);
                var preview = Read<GameObject>(placement, "preview").transform;
                Vector2 capture = node + Vector2.up * 1.4f;
                Move(tender, capture + Vector2.up * 1.7f);
                Vector3 Suspended() => (Vector3)typeof(BuildingPlacementController).GetMethod("SuspendedPosition", Private)
                    .Invoke(placement, new object[] { carriedScale });
                yield return Until(() => !placement.Captured &&
                    Vector3.Distance(preview.position, Suspended()) < .02f, "Suspended cargo settles");
                Assert.That(preview.localScale.x, Is.EqualTo(carriedScale).Within(.01f));
                Vector3 start = preview.position;

                InputSystem.QueueStateEvent(keyboard,
                    new KeyboardState(placement.Owner == TerritoryOwner.Blue ? Key.S : Key.DownArrow));
                yield return Until(() => placement.Captured, "Movement input enters capture range");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return Until(() => preview.localScale.x >= .52f, "Cargo starts growing");
                Assert.That(preview.localScale.x, Is.InRange(.52f, .94f), "Capture must show a scale in between");
                Assert.That(Vector2.Distance(preview.position, node), Is.GreaterThan(.025f), "No snap to the node");
                Assert.That(Vector3.Distance(start, preview.position), Is.GreaterThan(.01f));
                yield return Until(() => preview.localScale.x >= .995f && Vector2.Distance(preview.position, node) < .01f,
                    "Cargo approaches the final pose");

                if (placement.Owner == TerritoryOwner.Blue && placement.SelectedSlot == 2)
                {
                    Vector2 adjacent = Nodes(placement).Single(p => Mathf.Abs(p.x + 5f) < .02f);
                    Move(tender, adjacent + Vector2.up * 1.4f);
                    yield return Until(() => placement.Captured &&
                        Vector2.Distance(Read<Vector2>(placement, "capturedPosition"), adjacent) < .01f, "Capture switches nodes");
                    Assert.That(Vector2.Distance(preview.position, adjacent), Is.GreaterThan(.025f),
                        "A different node retargets the current preview without a snap");
                }

                Move(tender, capture + Vector2.up * 2.5f);
                yield return Until(() => !placement.Captured, "Release");
                yield return Until(() => preview.localScale.x <= .97f, "Cargo starts shrinking");
                Assert.That(preview.localScale.x, Is.InRange(carriedScale + .01f, .99f), "Release retains intermediate scale");
                Move(tender, capture);
                yield return Until(() => placement.Captured, "Fast recapture");
                Assert.That(preview.localScale.x, Is.LessThan(.995f), "Recapture starts from the current scale");
            }
        }

        [UnityTest] public IEnumerator SettledOreInSingleCannonCraterAcceptsMine(
            [ValueSource(nameof(connectedShellLevels))] int level)
        {
            yield return Launch(BattleMode.LocalPvP);
            var blue = TerritoryOwner.Blue;
            var ore = Resource(2);
            Vector2 before = ore.Position;
            AddGroundingTerritory(blue, 0f);
            yield return BuyAndPlace(blue, Key.Digit3, 45, nodes => NearX(nodes, -2f));
            var cannon = CannonTower.ActiveTowers.Single();
            yield return Until(() => cannon.GetComponent<BuildingConstruction>().Completed, "Cannon complete");
            var terrain = Object.FindObjectsByType<DestructibleTerrain>(FindObjectsSortMode.None).Single(t => t.TerrainId == 1);
            int revision = terrain.Topology.Revision;
            yield return ShootGroundAt(cannon, terrain, before + Vector2.right * .09f, level, .07f);
            Assert.AreEqual(revision + 1, terrain.Topology.Revision);
            yield return Until(() => ore.IsAvailable && ore.Position.y < before.y - .08f, "Ore falls and settles");
            yield return BuyMineToCarry(blue);
            var placement = Placement(blue);
            Assert.IsTrue(ore.HasCurrentSupport(terrain));
            Vector2 restedOre = ore.Position;
            Vector2[] CurrentNodes() => Nodes(placement).Where(p => Mathf.Abs(p.x - ore.Position.x) < .3f).ToArray();
            yield return Until(() => CurrentNodes().Length == 1, "Single shot leaves a usable settled source");
            Vector2 node = CurrentNodes().Single();
            var red = AddGroundingTerritory(TerritoryOwner.Red, 0f);
            red.transform.position = ore.Position;
            red.Configure(TerritoryOwner.Red, .45f);
            Move(Zeppelin(blue), node + Vector2.up * 1.1f);
            yield return KeyPress(Key.Space);
            Assert.IsTrue(placement.IsCarrying, "Contested terrain rejects the real placement action");
            Object.Destroy(red.gameObject);
            yield return Until(() => placement.Captured, "Removing contested coverage permits capture");
            if (level == 2)
            {
                var obstruction = new GameObject("Occupied camp footprint");
                SceneManager.MoveGameObjectToScene(obstruction, placement.gameObject.scene);
                obstruction.transform.position = node;
                obstruction.AddComponent<BuildingFootprint>().Configure(blue, new Vector2(.25f, .25f));
                yield return KeyPress(Key.Space);
                Assert.IsTrue(placement.IsCarrying, "Camp placement still rejects another ground footprint");
                Assert.IsEmpty(MiningCamp.Active);
                Object.Destroy(obstruction);
                yield return Until(() => placement.Captured, "Clearing the ground footprint restores capture");
            }
            var pose = Read<BuildingGroundPose?>(placement, "capturedGroundPose").Value;
            var preview = Read<GameObject>(placement, "preview");
            yield return Until(() => Vector2.Distance(preview.transform.position, pose.Position) < .002f &&
                preview.transform.localScale.x > .999f, "Preview settles at the approved foundation");
            yield return KeyPress(Key.Space);
            var mine = MiningCamp.Active.Single();
            Assert.AreSame(ore, mine.Deposit);
            Assert.That(Vector2.Distance(mine.transform.position, pose.Position), Is.LessThan(.002f));
            Assert.That(Vector2.Distance(ore.Position, restedOre), Is.LessThan(.002f), "Claiming leaves the ore in place");
            Assert.IsTrue(pose.DepositBacked);
            Assert.IsTrue(pose.HasClearance(terrain, mine.GetComponent<BuildingFootprint>().HalfSize, 0f, fullCells: true));
            float link = Vector2.Distance(pose.Anchor, pose.Surface.Contact);
            Assert.That(link, Is.LessThanOrEqualTo(MiningCamp.MaximumFoundationLength));
            if (link > .02f)
                yield return Until(() => mine.transform.Find("Mining Camp foundation").gameObject.activeInHierarchy,
                    "A raised camp visibly connects to the supported ore");
            int paid = 0;
            Economy.MinePaid += (team, amount, _) => { if (team == blue) paid += amount; };
            yield return Until(() => paid == 5, "The constructed camp pays five gold to its owner");
            yield return BuyMineToCarry(blue);
            Assert.IsEmpty(CurrentNodes(), "A claimed deposit cannot offer a second camp");
        }

        static bool AimAtTerrain(CannonTower tower, DestructibleTerrain target, Vector2 point, float tolerance)
        {
            var ballistics = new CannonBallistics();
            var field = typeof(CannonTower).GetField("normalizedAim", Private);
            var apply = typeof(CannonTower).GetMethod("ApplyAim", Private);
            var shell = tower.ProjectilePrefab;
            Vector2 gravity = Physics2D.gravity * shell.GetComponent<Rigidbody2D>().gravityScale;
            float dt = Time.fixedDeltaTime;
            float sign = Mathf.Sign(point.x - tower.transform.position.x);
            Physics2D.SyncTransforms();
            for (int angle = -25; angle <= 75; angle += 2)
            for (int power = 25; power <= 100; power += 3)
            {
                float rad = angle * Mathf.Deg2Rad;
                var aim = new Vector2(sign * Mathf.Cos(rad), Mathf.Sin(rad)) * (power / 100f);
                field.SetValue(tower, aim);
                apply.Invoke(tower, null);
                Vector2 position = tower.Muzzle.position, velocity = aim * tower.MaxProjectileSpeed;
                int level = tower.CurrentLevel;
                for (float time = 0; time < shell.Lifetime; time += dt)
                {
                    if (!ballistics.StepShielded(tower.gameObject.scene, tower.Owner, ref position, ref velocity,
                            gravity, shell.CollisionRadius, dt, ref level, null, out var impact)) continue;
                    if (impact.Terrain == target && Vector2.Distance(impact.Point, point) < tolerance)
                        return true;
                    break;
                }
            }
            return false;
        }

        static readonly Key[] damagedGroundCards = { Key.Digit3, Key.Digit4 };
        static readonly Key[] fallingGroundCards = { Key.Digit3, Key.Digit4, Key.Digit2 };
        static readonly int[] connectedShellLevels = { 1, 2, 3 };

        [UnityTest] public IEnumerator RealShellsExposeBuildableGroundAtItsOriginalGridColumn(
            [ValueSource(nameof(damagedGroundCards))] Key card)
        {
            yield return Launch(BattleMode.LocalPvP, true);
            var terrain = Object.FindObjectsByType<DestructibleTerrain>(FindObjectsSortMode.None).Single(t => t.TerrainId == 1);
            var ore = Resource(2);
            float oldY = ore.Position.y;
            AddGroundingTerritory(TerritoryOwner.Blue, 0f);
            yield return BuyAndPlace(TerritoryOwner.Blue, Key.Digit3, 45, nodes => NearX(nodes, -2f));
            var shooter = CannonTower.ActiveTowers.Single();
            yield return Until(() => shooter.GetComponent<BuildingConstruction>().Completed, "Shooter is ready");
            yield return ShootGroundAt(shooter, terrain, new Vector2(.09f, oldY), 3, .07f);
            yield return Until(() => ore.IsAvailable && ore.Position.y < oldY - .08f, "The crater floor lies below the old ground");
            Physics2D.SyncTransforms();
            var floor = DynamicSurfaceSolver.FindBelow(terrain, new SurfaceQuery(new Vector2(0f, oldY + .1f), 0f, 2f));
            Assert.IsTrue(floor.Found);
            var ray = Physics2D.RaycastAll(new Vector2(0f, oldY + .1f), Vector2.down, 2f)
                .First(h => h.collider.GetComponentInParent<DestructibleTerrain>() == terrain);
            Assert.That(ray.point.y, Is.EqualTo(floor.Contact.y).Within(terrain.Mask.CellSize * 2f));
            Assert.That(floor.Revision, Is.EqualTo(terrain.Topology.Revision));
            TestContext.WriteLine($"Damaged floor y={floor.Contact.y:F3} collider={ray.point.y:F3} part={floor.ComponentId} rev={floor.Revision}");

            yield return BuyAndPlace(TerritoryOwner.Blue, card, 45, points =>
            {
                var crater = points.Where(p => Mathf.Abs(p.x) < .29f && p.y < oldY + .28f).ToArray();
                Assert.IsNotEmpty(crater, "Current mask and collider expose a buildable contact at the old grid column");
                return NearX(crater, 0f);
            });
            var placed = BuildingFootprint.ActiveBuildings.Single(f => Mathf.Abs(f.GroundAnchor.x) < .015f);
            var support = placed.GetComponent<BuildingSupport>();
            Assert.AreEqual(floor.ComponentId, support.SourceComponent);
            Assert.That(placed.GroundAnchor.y, Is.LessThan(oldY - .08f));
        }

        [UnityTest] public IEnumerator GroundBuildingContactsCurrentTerrainAfterARealShell(
            [ValueSource(nameof(fallingGroundCards))] Key card)
            => CheckGroundBuildingAfterShell(card, widen: true, level: 3);

        [UnityTest] public IEnumerator MineRetainsConnectedTerrainContactAtRevisionEleven(
            [ValueSource(nameof(connectedShellLevels))] int level)
            => CheckGroundBuildingAfterShell(Key.Digit2, widen: false, level, preliminaryCuts: 9);

        IEnumerator CheckGroundBuildingAfterShell(Key card, bool widen, int level, int preliminaryCuts = 0)
        {
            yield return Launch(BattleMode.LocalPvP, true);
            var terrain = Object.FindObjectsByType<DestructibleTerrain>(FindObjectsSortMode.None).Single(t => t.TerrainId == 1);
            AddGroundingTerritory(TerritoryOwner.Blue, 0f);
            yield return BuyAndPlace(TerritoryOwner.Blue, Key.Digit3, 45, nodes => NearX(nodes, -2f));
            var shooter = CannonTower.ActiveTowers.Single();
            Economy.AddGold(TerritoryOwner.Blue, 90);
            yield return BuyAndPlace(TerritoryOwner.Blue, card, card == Key.Digit2 ? 15 : 45, nodes => NearX(nodes, 0f));
            var target = BuildingFootprint.ActiveBuildings.Single(f => Mathf.Abs(f.GroundAnchor.x) < .02f);
            var support = target.GetComponent<BuildingSupport>();
            var actor = target.GetComponent<BuildingActor>();
            BuildingDestruction? destruction = null;
            actor.Destroyed += result => destruction = result;
            Vector2 old = target.GroundAnchor;
            yield return Until(() => target.GetComponent<BuildingConstruction>().Completed, "Target stands on intact terrain");
            Assert.That(support.Phase, Is.EqualTo(BuildingPhase.Grounded));
            int source = support.SourceComponent;
            for (int i = 0; i < preliminaryCuts; i++)
                Assert.Positive(terrain.ApplyDestruction(100 + i * 4, 48, 1));
            bool beganFalling = false;
            void RecordFall() => beganFalling |= support.Phase == BuildingPhase.Falling;
            terrain.TerrainChanged += RecordFall;
            GameplayDebugTools.Enabled = true;
            yield return ShootGroundAt(shooter, terrain, old + Vector2.right * .09f, level, .07f);
            terrain.TerrainChanged -= RecordFall;
            Assert.IsTrue(beganFalling, "The real shell removes adequate support");
            if (preliminaryCuts > 0)
            {
                Assert.AreEqual(11, terrain.Topology.Revision);
                Assert.AreEqual(1, terrain.Topology.ComponentCount);
            }
            if (card == Key.Digit2 && widen)
            {
                Assert.That(support.Phase, Is.EqualTo(BuildingPhase.Falling));
                CutMiningBench(terrain, old + Vector2.down * .12f, 48);
            }
            yield return Until(() => destruction.HasValue ||
                support.Phase == BuildingPhase.Grounded,
                "Target finishes its fall");
            var floor = DynamicSurfaceSolver.FindBelow(terrain, new SurfaceQuery(old + Vector2.up * .1f, 0f, 3f));
            Assert.IsTrue(floor.Found);
            TestContext.WriteLine($"type={card} phase={(destruction.HasValue ? BuildingPhase.Destroyed : support.Phase)} " +
                $"reason={destruction?.Reason} root={destruction?.Position ?? target.transform.position} " +
                $"floor={floor.Contact} part={floor.ComponentId} rev={floor.Revision}");
            Assert.IsFalse(destruction.HasValue, $"Landing on the connected fragment must survive, got {destruction?.Reason}");
            Assert.AreSame(terrain, support.SourceTerrain);
            Assert.AreEqual(source, support.SourceComponent);
            Assert.AreEqual(floor.ComponentId, support.SourceComponent);
            if (widen)
                Assert.That(target.GroundAnchor.y, Is.LessThan(old.y - .08f));
            else
            {
                Vector2 landed = target.GroundAnchor;
                Assert.That(landed.y, Is.InRange(floor.Contact.y - .06f, old.y + .003f));
                Assert.Positive(terrain.ApplyDestruction(140, 48, 1));
                yield return null;
                Assert.IsFalse(destruction.HasValue);
                Assert.That(support.Phase, Is.EqualTo(BuildingPhase.Grounded));
                Assert.That(target.GroundAnchor, Is.EqualTo(landed));
            }
            GameplayDebugTools.Enabled = false;
        }

        static readonly bool[] splitGround = { false, true };

        [UnityTest] public IEnumerator Level01FallingCannonDistinguishesVoidFromDetachedFloor(
            [ValueSource(nameof(splitGround))] bool detachedFloor)
        {
            yield return Launch(BattleMode.LocalPvP);
            var terrain = Object.FindObjectsByType<DestructibleTerrain>(FindObjectsSortMode.None).Single(t => t.TerrainId == 1);
            AddGroundingTerritory(TerritoryOwner.Blue, 0f);
            yield return BuyAndPlace(TerritoryOwner.Blue, Key.Digit3, 45, ClosestToCenter);
            var cannon = CannonTower.ActiveTowers.Single();
            var actor = cannon.GetComponent<BuildingActor>();
            var footprint = cannon.GetComponent<BuildingFootprint>();
            var support = cannon.GetComponent<BuildingSupport>();
            Vector2 anchor = footprint.GroundAnchor;
            float halfHeight = footprint.HalfSize.y;
            BuildingDestruction? destruction = null;
            actor.Destroyed += result => destruction = result;
            if (detachedFloor)
            {
                for (int x = 0; x < terrain.Mask.PixelWidth; x += 32)
                    terrain.ApplyDestruction(x, 120, 32);
                Assert.GreaterOrEqual(terrain.Topology.ComponentCount, 2);
                Assert.That(support.Phase, Is.EqualTo(BuildingPhase.Grounded));
            }
            float cutEnd = detachedFloor ? -2f : -4.5f;
            for (float y = anchor.y; y >= cutEnd; y -= .32f)
                CutAt(terrain, new Vector2(anchor.x, y), 42);
            var floor = DynamicSurfaceSolver.FindBelow(terrain, new SurfaceQuery(anchor + Vector2.up * .12f, 0f, 5f));
            Assert.That(floor.Found, Is.EqualTo(detachedFloor));
            if (detachedFloor) Assert.AreNotEqual(support.SourceComponent, floor.ComponentId);
            yield return Until(() => destruction.HasValue, "Cannon reaches the detached surface or world boundary");
            var result = destruction.Value;
            Assert.That(result.Reason, Is.EqualTo(detachedFloor
                ? DestructionReason.DifferentTerrainComponent : DestructionReason.WorldKillBoundary));
            Assert.That(result.TerrainRevision, Is.EqualTo(terrain.Topology.Revision));
            if (detachedFloor) Assert.That(result.Position.y, Is.GreaterThan(TerrainLandingUtility.WorldKillY + 2f));
            else Assert.That(result.Position.y - halfHeight, Is.EqualTo(TerrainLandingUtility.WorldKillY).Within(.01f));
        }

        IEnumerator ShootGroundAt(CannonTower shooter, DestructibleTerrain terrain, Vector2 point,
            int level, float tolerance)
        {
            Time.timeScale = 6f;
            yield return Until(() => shooter.CooldownRemaining <= 0f, "Cannon cools for next terrain shot");
            Time.timeScale = 1f;
            var owner = shooter.Owner;
            Economy.AddGold(owner, 150);
            Move(Zeppelin(owner), shooter.DockPoint.position);
            var action = owner == TerritoryOwner.Blue ? Key.Space : Key.Enter;
            var upgrade = owner == TerritoryOwner.Blue ? Key.LeftShift : Key.RightShift;
            yield return KeyPress(action);
            for (int current = shooter.CurrentLevel; current < level; current++)
                yield return KeyPress(upgrade);
            Assert.AreEqual(level, shooter.CurrentLevel);
            int revision = terrain.Topology.Revision;
            Assert.IsTrue(AimAtTerrain(shooter, terrain, point, tolerance), $"Trajectory reaches {point}");
            yield return KeyPress(action);
            yield return Until(() => terrain.Topology.Revision > revision, "Actual projectile changes the terrain revision");
        }

        [UnityTest] public IEnumerator BalloonAndGroundOccupancyUseIndependentReservations()
        {
            yield return Launch(BattleMode.LocalPvP);
            var placement = Placement(TerritoryOwner.Blue);
            var airSlot = placement.GetSlot(0);
            var groundSlot = placement.GetSlot(2);
            var scene = placement.gameObject.scene;
            var balloon = Object.Instantiate(airSlot.prefab);
            var tower = Object.Instantiate(groundSlot.prefab);
            SceneManager.MoveGameObjectToScene(balloon, scene);
            SceneManager.MoveGameObjectToScene(tower, scene);
            var air = balloon.GetComponent<BuildingFootprint>() ?? balloon.AddComponent<BuildingFootprint>();
            var ground = tower.GetComponent<BuildingFootprint>();
            air.Configure(TerritoryOwner.Blue, airSlot.halfSize, true);
            ground.Configure(TerritoryOwner.Blue, groundSlot.halfSize);
            Move(balloon.transform, new Vector2(-3.4f, -.5f));
            Move(tower.transform, new Vector2(-5f, -.9f));
            Assert.IsFalse(BuildingPlacementController.BlocksPlacement(air, groundSlot,
                air.Center, Quaternion.identity), "Air reservation never claims the ground grid");
            Assert.IsFalse(BuildingPlacementController.BlocksPlacement(ground, airSlot,
                ground.Center, Quaternion.identity), "Ground reservation does not claim the air grid");
            Assert.IsTrue(BuildingPlacementController.BlocksPlacement(ground, groundSlot,
                ground.Center, Quaternion.Euler(0, 0, 20)), "Ground reservation still blocks");
            Assert.IsTrue(BuildingPlacementController.BlocksPlacement(air, airSlot,
                air.Center, Quaternion.identity), "Air reservation still blocks");
        }

        [UnityTest] public IEnumerator TowerEntryRemainsImmediateAndContextFollowsCarryBuildAndInteraction()
        {
            yield return Launch(BattleMode.LocalPvP, true);
            foreach (var team in new[] { TerritoryOwner.Blue, TerritoryOwner.Red })
            {
                bool blue = team == TerritoryOwner.Blue;
                var action = blue ? Key.Space : Key.Enter;
                var cancel = blue ? Key.X : Key.Backspace;
                var tender = Zeppelin(team);
                var controller = tender.GetComponent<ZeppelinTowerController>();
                AddGroundingTerritory(team, blue ? -3.25f : 3.25f);
                yield return BuyAndPlace(team, blue ? Key.Digit3 : Key.Numpad4, 45, ClosestToCenter,
                    (placement, _) => CheckFreeCarryCue(placement, tender));
                var tower = blue ? CannonTower.ActiveTowers.Single().transform : ShieldTower.ActiveTowers.Single().transform;
                var construction = tower.GetComponent<BuildingConstruction>();
                var dock = blue ? tower.GetComponent<CannonTower>().DockPoint : tower.GetComponent<ShieldTower>().DockPoint;
                yield return Until(() => construction.Completed, "Construction complete");

                Vector2 origin = (Vector2)dock.position + Vector2.up * .56f;
                Move(tender, origin);
                yield return Until(() => controller.Focus == tower && controller.HintCount > 0, "Tower focus");
                yield return null;
                AssertCueAtGameplayViewports("DOCK", tower.GetComponent<CombatTarget>().Hitbox.bounds, above: false);
                yield return KeyPress(action);
                Assert.IsTrue(controller.IsDocked, "Interaction enters directly from the approach position");
                Assert.IsTrue(controller.PilotHidden);
                Assert.IsFalse(tender.GetComponent<ZeppelinLocalInput>().enabled);
                Assert.That(Vector2.Distance(tender.position, dock.position), Is.LessThan(.02f));
                yield return KeyPress(cancel);
                Assert.IsFalse(controller.IsDocked || controller.PilotHidden);
                Assert.IsTrue(tender.GetComponent<ZeppelinLocalInput>().enabled);
                Move(tender, new Vector2(0, 4f));
            }
        }

        static IEnumerator CheckFreeCarryCue(BuildingPlacementController placement, Transform tender)
        {
            Move(tender, new Vector2(0, 3.5f));
            yield return new WaitForFixedUpdate();
            yield return null;
            yield return null;
            Assert.IsFalse(placement.Captured);
            AssertCueAtGameplayViewports("CANCEL", placement.CargoBounds(), above: true);
            yield return CheckCapturedCue(placement);
        }

        static IEnumerator CheckCapturedCue(BuildingPlacementController placement)
        {
            var tender = Read<Transform>(placement, "zeppelin");
            Move(tender, ClosestToCenter(Nodes(placement)) + Vector2.up * 1.1f);
            yield return new WaitForFixedUpdate();
            yield return null;
            yield return null;
            Assert.IsTrue(placement.Captured);
            AssertCueAtGameplayViewports("BUILD", placement.PilotBounds(), above: true);
        }

        static void AssertCueAtGameplayViewports(string label, Bounds anchor, bool above)
        {
            var viewport = Camera.main.GetComponent<BattleViewport>();
            var presentation = Object.FindFirstObjectByType<BattlePresentation>();
            try
            {
                foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(1280, 720),
                    new Vector2Int(1024, 768), new Vector2Int(2560, 1080) })
                {
                    viewport.Resize(size.x, size.y);
                    Canvas.ForceUpdateCanvases();
                    typeof(BattlePresentation).GetMethod("LateUpdate", Private).Invoke(presentation, null);
                    AssertCueSide(label, anchor, above);
                }
            }
            finally
            {
                viewport.Resize(Screen.width, Screen.height);
            }
        }

        static void AssertCueSide(string label, Bounds anchor, bool above)
        {
            var canvas = GameObject.Find("Gameplay presentation").GetComponent<RectTransform>();
            var text = canvas.GetComponentsInChildren<TMPro.TMP_Text>().Single(t => t.text == label);
            var context = (RectTransform)text.transform.parent.parent;
            var cue = new Rect(context.anchoredPosition - context.sizeDelta * .5f, context.sizeDelta);
            float WorldY(float y) => canvas.rect.yMin +
                canvas.rect.height * Camera.main.WorldToViewportPoint(new Vector3(0, y)).y;
            if (above) Assert.GreaterOrEqual(cue.yMin, WorldY(anchor.max.y), label);
            else Assert.LessOrEqual(cue.yMax, WorldY(anchor.min.y), label);
            Assert.IsTrue(canvas.rect.Contains(cue.min) && canvas.rect.Contains(cue.max));
        }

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
            yield return Launch(mode);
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
            if (mode == BattleMode.Campaign)
                yield return CampaignBalloon(TerritoryOwner.Blue, new Vector2(-7, -2));
            else yield return ExpandGroundCoverage(TerritoryOwner.Blue);
            yield return BuyAndPlace(TerritoryOwner.Blue, Key.Digit3, 45, ClosestToCenter);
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
            yield return Until(()=>preview.transform.localScale.x>.999f &&
                Vector2.Distance(preview.transform.position,point)<.001f &&
                Quaternion.Angle(preview.transform.rotation, marker.transform.parent.rotation) < .08f,
                "Captured preview settles on gameplay anchor");
            marker=PlacementMarker(placement,point);
            Assert.That(marker.transform.localScale.x,Is.EqualTo(spriteKind=="Air"?1.27f*.476f/.475f:1.27f).Within(.001f));
            if (spriteKind=="Gold")
            {
                var deposit = Read<GoldDeposit>(placement, "capturedDeposit");
                Assert.IsNotNull(deposit);
                Assert.That(marker.transform.position.x, Is.EqualTo(deposit.Position.x).Within(.001f));
                Assert.That(marker.transform.position.y - deposit.Position.y, Is.EqualTo(.30f).Within(.001f));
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
            Assert.IsTrue(HasDepositGlow(center), "Unclaimed falling ore keeps its glow");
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

        [UnityTest] public IEnumerator RelocatedOreOnNewTerrainUsesResourceTerritoryForCamp()
        {
            yield return Launch(BattleMode.LocalPvP);
            var terrains = Object.FindObjectsByType<DestructibleTerrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var original = terrains.Single(t => t.TerrainId == 1);
            var lower = terrains.Single(t => t.TerrainId == 2);
            var ore = Resource(2);
            Vector2 initial = ore.Position;
            var coverage = new Texture2D(TerrainMask.Width, TerrainMask.Height, TextureFormat.RGBA32, false);
            var pixels = new Color32[TerrainMask.Width * TerrainMask.Height];
            lower.transform.position = new Vector3(initial.x - 2f, initial.y - 2f);
            for (int y = 8; y < 64; y++)
            for (int x = 48; x < 208; x++)
                pixels[y * TerrainMask.Width + x] = new Color32(255, 255, 255, 255);
            coverage.SetPixels32(pixels);
            coverage.Apply();
            typeof(DestructibleTerrain).GetField("authoredCoverage", Private).SetValue(lower, coverage);
            lower.gameObject.SetActive(true);
            Object.Destroy(coverage);
            Assert.Positive(CutAt(original, initial, 92));
            Assert.That(ore.Phase, Is.EqualTo(DepositPhase.Falling));
            yield return Until(() => ore.IsAvailable && ore.TerrainId == lower.TerrainId, "Ore lands on the second terrain");
            Assert.IsTrue(ore.HasCurrentSupport(lower));

            var blue = AddGroundingTerritory(TerritoryOwner.Blue, initial.x);
            Vector2 relocated = ore.Position;
            blue.transform.position = relocated - Vector2.up * .08f;
            blue.Configure(TerritoryOwner.Blue, .21f);
            yield return BuyMineToCarry(TerritoryOwner.Blue);
            var placement = Placement(TerritoryOwner.Blue);
            yield return Until(() => Nodes(placement).Any(p => Mathf.Abs(p.x - relocated.x) < .08f), "Camp node on current support");
            var node = NearX(Nodes(placement), relocated.x);
            var territory = Object.FindFirstObjectByType<TerritorySystem>();
            Assert.That(territory.GetCoverage(ore.Position), Is.EqualTo(TerritoryCoverage.Blue));
            Assert.That(territory.GetCoverage(node), Is.EqualTo(TerritoryCoverage.None), "Camp root differs from resource anchor");
            var red = AddGroundingTerritory(TerritoryOwner.Red, initial.x);
            red.transform.position = blue.transform.position;
            red.Configure(TerritoryOwner.Red, .21f);
            yield return Until(() => Nodes(placement).Length == 0, "Contested resource suppresses placement");
            Object.Destroy(red.gameObject);
            yield return Until(() => Nodes(placement).Length == 1, "Node returns after contested coverage clears");
            Move(Zeppelin(TerritoryOwner.Blue), node + Vector2.up * 1.1f);
            yield return KeyPress(Key.Space);
            Assert.AreSame(ore, MiningCamp.Active.Single().Deposit);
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
                var preview = Read<GameObject>(placement, "preview").transform;
                var pose = Read<BuildingGroundPose?>(placement, "capturedGroundPose").Value;
                yield return Until(() => preview.localScale == Vector3.one &&
                    Vector2.Distance(preview.position, pose.Position) < .001f &&
                    Quaternion.Angle(preview.rotation, pose.Rotation) < .01f,
                    "Sloped preview reaches the exact construction pose after growing");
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
            yield return ExpandGroundCoverage(TerritoryOwner.Red);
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
            yield return ExpandGroundCoverage(TerritoryOwner.Blue);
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

            AddGroundingTerritory(TerritoryOwner.Blue, -3.25f);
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

            yield return ExpandGroundCoverage(TerritoryOwner.Red);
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

        IEnumerator ExpandGroundCoverage(TerritoryOwner team)
        {
            yield return BuyAndPlace(team, team == TerritoryOwner.Blue ? Key.Digit1 : Key.Numpad1, 20,
                nodes => ClosestToCenter(nodes.Where(p => p.y > -2.4f).ToArray()));
            yield return Until(() => TerritorySource.ActiveSources.Any(s => s.Owner == team &&
                Mathf.Approximately(s.Radius, 2.25f)), "Constructed balloon extends territory to ground");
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
