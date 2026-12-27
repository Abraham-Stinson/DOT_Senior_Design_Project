using PirateGame.Gameplay.Territory;
using System.Linq;
#if UNITY_EDITOR
using PirateGame.Gameplay;
using PirateGame.Gameplay.Buildings;
using System;
using System.Collections;
using NUnit.Framework;
using PirateGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PirateGame.UI.Tests
{
    public sealed class NavigationTests
    {
        ScreenRouter ui;
        Keyboard keyboard;
        float volume;
        bool previousDebugTools;
        InputSettings.BackgroundBehavior originalBackground;
        InputSettings.EditorInputBehaviorInPlayMode originalEditorRouting;
        bool previousSharedKeyboard;
        string previousProgressKey;

        [UnitySetUp] public IEnumerator Open()
        {
            previousProgressKey = CampaignPreviewProgress.EditorTestSaveKey;
            CampaignPreviewProgress.EditorTestSaveKey = string.Empty;
            previousDebugTools = GameplayDebugTools.Enabled;
            GameplayDebugTools.Enabled = false;
            previousSharedKeyboard = LocalPvpDevices.AllowSharedKeyboard;
            LocalPvpDevices.AllowSharedKeyboard = true;
            originalBackground = InputSystem.settings.backgroundBehavior;
            originalEditorRouting = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            ui = Object.FindFirstObjectByType<ScreenRouter>();
            volume = AudioListener.volume;
            keyboard = InputSystem.AddDevice<Keyboard>();
            Assert.That(ui.Current, Is.EqualTo(Page.MainMenu));
            Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None), Has.Length.EqualTo(1));
        }

        [UnityTearDown] public IEnumerator Close()
        {
            CampaignPreviewProgress.EditorTestSaveKey = previousProgressKey;
            GameplayDebugTools.Enabled = previousDebugTools;
            LocalPvpDevices.AllowSharedKeyboard = previousSharedKeyboard;
            AudioListener.volume = volume;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = originalBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = originalEditorRouting;
            if (ui) { ui.network.ShutdownSession(); ui.network.Steam.Shutdown(); }
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/SampleScene.unity", new LoadSceneParameters(LoadSceneMode.Single));
        }

        IEnumerator KeyDown(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
        }
        IEnumerator Release()
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }
        void Click(string key)
        {
            var item=ui.View.Item(key);
            Assert.IsTrue(item && item.activeInHierarchy,key);
            var button=item.GetComponent<Button>();
            Assert.IsTrue(button.IsInteractable(),key);
            button.onClick.Invoke();
        }
        void Action(Command command, int arg=0) => ui.Execute(command,arg);
        void PageIs(Page p) => Assert.That(ui.Current,Is.EqualTo(p));
        void LabelIs(string key,string value) => Assert.That(ui.View.Item(key).GetComponent<TMP_Text>().text,Is.EqualTo(value));
        IEnumerator EnableMultiplayerForNetworkTest()
        {
            var router = new UnityEditor.SerializedObject(ui);
            router.FindProperty("multiplayerAvailable").boolValue = true;
            router.ApplyModifiedPropertiesWithoutUndo();
            ui.network.enabled = true;
            yield return null;
            Action(Command.MainMenu);
        }

        [UnityTest] public IEnumerator MainMenuQuitModalAndSettingsReturn()
        {
            Click("quit"); Assert.IsTrue(ui.QuitOpen);
            Assert.IsFalse(ui.View.Item("campaign").GetComponent<Button>().IsInteractable());
            AssertSelected("cancel");
            Click("cancel"); Assert.IsFalse(ui.QuitOpen);
            AssertSelected("quit");
            Click("quit");
            yield return KeyDown(Key.Escape); Assert.IsFalse(ui.QuitOpen); yield return Release();
            Click("settings"); PageIs(Page.Settings);
            yield return Release();
            Assert.IsTrue(GameObject.Find("Resolution Row"));
            yield return KeyDown(Key.RightArrow); yield return Release();
            Assert.IsTrue(GameObject.Find("VSync Row"));
            yield return KeyDown(Key.D); yield return Release();
            Assert.IsTrue(GameObject.Find("Master Volume Row"));
            yield return KeyDown(Key.Escape); yield return Release();
            Click("credits"); PageIs(Page.Credits); Click("back"); PageIs(Page.MainMenu);
        }

        [UnityTest] public IEnumerator CampaignPreviewUnlockIsFirstWinOnlyAndShopIsContextual()
        {
            Click("campaign");Assert.AreEqual(1,ui.UnlockedLevel);
            Assert.IsTrue(ui.View.GetComponentsInChildren<CampaignLevelNode>().Single(node => node.LevelId == "Campaign_02").Locked);
            Click("fight");
            yield return FinishCampaignIntroduction();
            yield return Field(BattleMode.Campaign);
            Assert.AreEqual(1,ui.launch.Context.CampaignLevelId);
            Assert.AreEqual(1,ui.UnlockedLevel);
            yield return LeaveField();
        }

        [UnityTest] public IEnumerator LocalPlayersHaveIndependentSlotsAndMapHoldRestoresPanels()
        {
            Click("skirmish");Click("local");PageIs(Page.Map);
            yield return KeyDown(Key.RightArrow); yield return Release();
            LabelIs("mapName", "RANDOM MAP");
            Click("continue");PageIs(Page.Local);Assert.IsFalse(ui.SecondJoined);
            Assert.AreEqual(BattleLaunchContext.CompetitiveMap,ui.SkirmishMap);
            yield return KeyDown(Key.Enter); yield return Release();
            Assert.IsTrue(ui.SecondJoined);
            Assert.IsFalse(ui.IsArmyReady(1));
            Assert.IsFalse(ui.View.Item("panels").activeInHierarchy);
            yield return KeyDown(Key.W); yield return Release();
            Assert.AreEqual("Random",PreparationPanel(1).Find("Building details/Building name").GetComponent<TMP_Text>().text);
            yield return KeyDown(Key.Space); yield return Release();
            Assert.IsNull(PreparationPanel(1).Find("Selected tray/Shield Tower"));
            yield return KeyDown(Key.D); yield return Release();
            yield return KeyDown(Key.W); yield return Release();
            var bluePanel = PreparationPanel(1);
            Assert.AreEqual("UNPICK",bluePanel.Find("Choices tray/UNPICK cue/Contextual command").GetComponent<TMP_Text>().text);
            Assert.IsNotNull(bluePanel.Find("Selected tray/Territory Balloon"));
            Assert.IsFalse(bluePanel.Find("Selected tray").GetComponentsInChildren<BuildingCardView>()
                .Any(card => card.transform.Find("Visual/Focus or pressed").GetComponent<Image>().enabled));
            Action(Command.Slot,1);
            Assert.IsNotNull(PreparationPanel(1).Find("Selected tray/Mining Camp"));
            Assert.IsTrue(bluePanel.Find("Selected tray/Mining Camp").GetComponentsInChildren<Image>().Any(image =>
                image.sprite && image.sprite.name.Contains("Blue")));
            Assert.IsTrue(PreparationPanel(2).Find("Selected tray/Mining Camp").GetComponentsInChildren<Image>().Any(image =>
                image.sprite && image.sprite.name.Contains("Red")));
            yield return KeyDown(Key.Space); yield return Release();
            Assert.IsFalse(ui.IsArmyReady(0));
            Assert.IsNull(PreparationPanel(1).Find("Selected tray/Mining Camp"));
            Assert.IsNotNull(PreparationPanel(2).Find("Selected tray/Mining Camp"));
            yield return KeyDown(Key.D); yield return Release();
            yield return KeyDown(Key.D); yield return Release();
            Assert.AreEqual("WIN CAMPAIGN LEVEL 2",PreparationPanel(1).Find("Building details/Unlock condition").GetComponent<TMP_Text>().text);
            yield return KeyDown(Key.Space); yield return Release();
            Assert.IsNull(PreparationPanel(1).Find("Selected tray/Shield Tower"));
            yield return KeyDown(Key.A); yield return Release();
            yield return KeyDown(Key.A); yield return Release();
            yield return KeyDown(Key.Z);
            Assert.IsFalse(PreparationPanel(1).gameObject.activeInHierarchy);
            Assert.IsTrue(ui.MapVisible);
            yield return Release(); yield return null;
            Assert.IsTrue(PreparationPanel(1).gameObject.activeInHierarchy);
            Assert.IsNotNull(PreparationPanel(1).Find("Choices tray/PICK cue"));
            yield return KeyDown(Key.Space); yield return Release();
            Assert.IsFalse(ui.IsArmyReady(0));
            Assert.IsNotNull(PreparationPanel(1).Find("Selected tray/Mining Camp"));
            yield return KeyDown(Key.X); yield return Release();
            yield return KeyDown(Key.Space);
            Assert.IsFalse(ui.IsArmyReady(0));
            Assert.IsNotNull(PreparationPanel(1).Find("Ready confirmation"));
            yield return new WaitForSecondsRealtime(.12f);
            Assert.IsFalse(ui.IsArmyReady(0),"A held confirm does not confirm READY");
            yield return Release();
            yield return KeyDown(Key.UpArrow); yield return Release();
            yield return KeyDown(Key.RightArrow); yield return Release();
            Assert.IsNotNull(PreparationPanel(2).Find("Choices tray/UNPICK cue"));
            yield return KeyDown(Key.X); yield return Release();
            Assert.IsNull(PreparationPanel(1).Find("Ready confirmation"));
            Assert.IsNotNull(PreparationPanel(1).Find("Choices tray/UNPICK cue"));
            yield return KeyDown(Key.X); yield return Release();
            yield return KeyDown(Key.Space); yield return Release();
            yield return KeyDown(Key.Space); yield return Release();
            Assert.IsTrue(ui.IsArmyReady(0));
            Assert.IsFalse(ui.launch.Busy);
            yield return KeyDown(Key.Backspace); yield return Release();
            yield return KeyDown(Key.Enter); yield return Release();
            yield return KeyDown(Key.Enter); yield return Release();
            yield return Field(BattleMode.LocalPvP);
            var field = Object.FindFirstObjectByType<BattleSessionBootstrap>();
            Vector3 blue = field.BluePosition, red = field.RedPosition;
            yield return KeyDown(Key.D);
            yield return new WaitForSecondsRealtime(.12f);
            yield return Release(); yield return new WaitForFixedUpdate();
            Assert.Greater(field.BluePosition.x, blue.x);
            Assert.That(field.RedPosition.x,Is.EqualTo(red.x).Within(.01f));
            blue = field.BluePosition;
            yield return KeyDown(Key.LeftArrow);
            yield return new WaitForSecondsRealtime(.12f);
            yield return Release(); yield return new WaitForFixedUpdate();
            Assert.Less(field.RedPosition.x,red.x);
            Assert.That(field.BluePosition.x,Is.EqualTo(blue.x).Within(.01f));
            Assert.AreEqual(1,BattleCards.Card(ui.launch.Context.BlueLoadout,1));
            Assert.AreEqual(1,BattleCards.Card(ui.launch.Context.RedLoadout,1));
            var terrain = Array.Find(Object.FindObjectsByType<PirateGame.Gameplay.Terrain.DestructibleTerrain>(FindObjectsSortMode.None), field => field.TerrainId == 21);
            int id = terrain.TerrainId;
            uint original = terrain.Mask.Checksum();
            Assert.Positive(terrain.ApplyDestruction(200,100,20));
            Assert.AreNotEqual(original,terrain.Mask.Checksum());
            yield return LeaveField();
            Click("skirmish");Action(Command.AI);
            yield return KeyDown(Key.D); yield return Release();
            LabelIs("mapName", "RANDOM MAP");
            Click("continue");
            Assert.AreEqual("EASY",AiDifficultyLabel().text);
            yield return KeyDown(Key.LeftShift); yield return Release();
            Assert.AreEqual("NORMAL",AiDifficultyLabel().text);
            yield return KeyDown(Key.RightShift); yield return Release();
            Assert.AreEqual("HARD",AiDifficultyLabel().text);
            yield return KeyDown(Key.Space); yield return Release();
            Assert.IsNotNull(PreparationPanel(1).Find("Ready confirmation"));
            yield return KeyDown(Key.LeftShift); yield return Release();
            Assert.AreEqual("HARD",AiDifficultyLabel().text);
            yield return KeyDown(Key.Space); yield return Release();
            yield return Field(BattleMode.BattleVsAI);
            Assert.AreEqual(2,ui.launch.Context.AiDifficulty);
            var fresh = System.Array.Find(Object.FindObjectsByType<PirateGame.Gameplay.Terrain.DestructibleTerrain>(FindObjectsSortMode.None), f => f.TerrainId == id);
            Assert.AreEqual(original, fresh.Mask.Checksum());
            yield return LeaveField();
        }

        Transform PreparationPanel(int player) => ui.View.transform
            .Find($"Battle Preparation/Reference layout/Preparation panels/Seat {player}/Player {player}");

        TMP_Text AiDifficultyLabel() => ui.View.transform
            .Find("Battle Preparation/Reference layout/Preparation panels/AI Seat/Player 2/Difficulty inset/Difficulty card/Difficulty value")
            .GetComponent<TMP_Text>();

        [UnityTest] public IEnumerator RandomBuildingPicksOnlyRealAvailableCardsPerSeat()
        {
            var field = typeof(ScreenRouter).GetField("progress",System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var progress = (CampaignPreviewProgress)field.GetValue(ui);
            Assert.IsTrue(progress.RecordResult(new BattleMatchResult(MatchWinner.Blue,BattleMode.Campaign,TerritoryOwner.Blue,1,true)));
            Assert.IsTrue(progress.RecordResult(new BattleMatchResult(MatchWinner.Blue,BattleMode.Campaign,TerritoryOwner.Blue,2,true)));
            Click("skirmish"); Click("local"); Click("continue");
            yield return KeyDown(Key.Enter); yield return Release();
            Assert.IsNotNull(PreparationPanel(1).Find("Choices tray/PICK cue"));
            Assert.IsNull(PreparationPanel(1).Find("Building details/Catalog cost"));
            yield return KeyDown(Key.Space); yield return Release();
            Assert.IsNotNull(PreparationPanel(1).Find("Selected tray/Shield Tower"));
            Assert.IsNull(PreparationPanel(2).Find("Selected tray/Shield Tower"));
            Assert.IsNull(PreparationPanel(1).Find("Choices tray/PICK cue"));
            yield return KeyDown(Key.Space); yield return Release();
            Assert.AreEqual(1,PreparationPanel(1).Find("Selected tray").GetComponentsInChildren<BuildingCardView>()
                .Count(card => card.name == "Shield Tower"));
            yield return KeyDown(Key.Enter); yield return Release();
            Assert.IsNotNull(PreparationPanel(2).Find("Selected tray/Shield Tower"));
            yield return KeyDown(Key.X); yield return Release();
            yield return KeyDown(Key.Backspace); yield return Release();
            yield return KeyDown(Key.Space); yield return Release();
            yield return KeyDown(Key.Enter); yield return Release();
            Assert.IsFalse(ui.launch.Busy);
            int matchLoads = 0;
            void CountMatchLoad(Scene scene, LoadSceneMode mode)
            {
                if (scene.name == BattleLaunchContext.CompetitiveMap && mode == LoadSceneMode.Additive) matchLoads++;
            }
            SceneManager.sceneLoaded += CountMatchLoad;
            try
            {
                yield return KeyDown(Key.Space); yield return Release();
                yield return KeyDown(Key.Enter); yield return Release();
                yield return KeyDown(Key.Enter); yield return Release();
                yield return Field(BattleMode.LocalPvP);
                Assert.AreEqual(1,matchLoads);
            }
            finally
            {
                SceneManager.sceneLoaded -= CountMatchLoad;
            }
            for (int i = 0; i < 2; i++)
            {
                ushort hand = i == 0 ? ui.launch.Context.BlueLoadout : ui.launch.Context.RedLoadout;
                Assert.AreEqual(BattleCards.Shield,BattleCards.Card(hand,3));
                Assert.AreEqual(-1,BattleCards.Card(hand,4));
            }
            yield return LeaveField();
        }

        IEnumerator Field(BattleMode mode, string map = null)
        {
            map ??= mode == BattleMode.Campaign ? BattleLaunchContext.CampaignMap :
                mode == BattleMode.OnlinePvP ? BattleLaunchContext.DefaultMap : BattleLaunchContext.CompetitiveMap;
            float limit = Time.realtimeSinceStartup + 15;
            while (!SceneManager.GetSceneByName(map).isLoaded && Time.realtimeSinceStartup < limit) yield return null;
            yield return null;
            Assert.AreEqual(mode,Object.FindFirstObjectByType<BattleSessionBootstrap>().CurrentMode);
            Assert.AreEqual(mode,ui.launch.Context.Mode);
            Assert.AreEqual(SceneManager.GetActiveScene().name,ui.launch.Context.MapId);
            Assert.IsTrue(ui.launch.IsActive && ui.launch.IsAuthority);
            Assert.AreEqual(map,SceneManager.GetActiveScene().name);
            Assert.AreEqual(1,Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(1,Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length);
            Assert.AreSame(ui.network.Session.Manager,Object.FindFirstObjectByType<FishNet.Managing.NetworkManager>());
            Assert.AreEqual(1,Object.FindObjectsByType<FishNet.Managing.NetworkManager>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(1,Object.FindObjectsByType<SteamRuntime>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(1,Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length);
            var controls = Object.FindObjectsByType<ZeppelinLocalInput>(FindObjectsSortMode.None);
            Assert.AreEqual(2, controls.Length);
            Assert.IsTrue(Array.TrueForAll(controls, i => !i.enabled &&
                i.GetComponent<ZeppelinTowerController>().IsShipDocked), "Tenders start secured to their berths");
            if (mode == BattleMode.LocalPvP)
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.X, Key.Backspace));
            else
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.X));
            yield return null;
            yield return Release();
            int humanSeats = mode == BattleMode.LocalPvP ? 2 : 1;
            limit = Time.realtimeSinceStartup + 3f;
            while (Array.FindAll(controls, i => i.enabled).Length < humanSeats && Time.realtimeSinceStartup < limit)
                yield return null;
            Assert.AreEqual(humanSeats, Array.FindAll(controls, i => i.enabled).Length);
            if (GameplayDebugTools.Enabled) AssertBuildingPair();
            else Assert.IsNull(Object.FindFirstObjectByType<PirateGame.Gameplay.Terrain.DevelopmentBuildingInput>());
            Assert.IsFalse(ui.View.gameObject.activeInHierarchy);
        }
        static void AssertBuildingPair()
        {
            var actors = Object.FindObjectsByType<PirateGame.Gameplay.Terrain.BuildingActor>(FindObjectsSortMode.None);
            Assert.AreEqual(2,actors.Length);
            Array.Sort(actors,(a,b)=>a.BuildingId.CompareTo(b.BuildingId));
            for (int i=0; i<actors.Length; i++)
            {
                var actor=actors[i];
                Assert.AreEqual(i+1,actor.BuildingId);
                Assert.IsTrue(PirateGame.Gameplay.Terrain.BuildingActor.IsRegistered(actor.gameObject.scene.handle,i+1));
                var support=actor.GetComponent<PirateGame.Gameplay.Terrain.BuildingSupport>();
                Assert.IsTrue(support.Initialized);
                Assert.AreEqual(PirateGame.Gameplay.Terrain.BuildingPhase.Grounded,support.Phase);
                Assert.IsTrue(actor.GetComponent<SpriteRenderer>().enabled);
                Assert.AreEqual(i==0 ? -.65f : .65f,actor.transform.position.x,.001f);
            }
            Assert.Less(actors[0].GetComponent<SpriteRenderer>().bounds.max.x,actors[1].GetComponent<SpriteRenderer>().bounds.min.x);
        }

        [UnityTest] public IEnumerator OptedInLevel01BuildingsHaveIndependentHotkeys()
        {
            GameplayDebugTools.Enabled = true;
            ui.launch.LaunchOffline(new BattleLaunchContext(BattleMode.Campaign, 1, 0,
                BattleCards.Starters, BattleCards.Starters));
            yield return Field(BattleMode.Campaign, BattleLaunchContext.DefaultMap);
            var actors=Object.FindObjectsByType<PirateGame.Gameplay.Terrain.BuildingActor>(FindObjectsSortMode.None);
            var first=Array.Find(actors,a=>a.BuildingId==1);
            var second=Array.Find(actors,a=>a.BuildingId==2);
            int count=0;
            first.Destroyed+=_=>count++;
            second.Destroyed+=_=>count++;
            foreach (var key in new[]{Key.F9,Key.F9,Key.F8,Key.F8})
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftShift,key));
                yield return null; yield return null; yield return Release();
                Assert.IsFalse(first.gameObject.activeSelf);
                Assert.AreEqual(key==Key.F9,second.gameObject.activeSelf);
                Assert.AreEqual(key==Key.F9 ? 1 : 2,count);
            }
            yield return LeaveField();
        }

        [UnityTest] public IEnumerator GameplayDebugPermissionGatesClicksAndLeavesCannonImpactWorking()
        {
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Gameplay/Scenes/Level_01.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var ground = Object.FindFirstObjectByType<PirateGame.Gameplay.Terrain.DestructibleTerrain>();
            var camera = Camera.main;
            Assert.IsNotNull(camera);
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                Vector2 cursor = camera.WorldToScreenPoint(ground.transform.TransformPoint(new Vector3(400f/64,200f/64,0)));
                IEnumerator ClickTerrain()
                {
                    InputSystem.QueueStateEvent(mouse, new MouseState {position=cursor}.WithButton(MouseButton.Left));
                    yield return null;
                    InputSystem.QueueStateEvent(mouse, new MouseState {position=cursor});
                    yield return null;
                }
                uint initial = ground.Mask.Checksum();
                yield return ClickTerrain();
                yield return KeyDown(Key.LeftShift);
                yield return ClickTerrain();
                yield return Release();
                Assert.AreEqual(initial,ground.Mask.Checksum());

                var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Gameplay/Prefabs/Projectiles/CannonProjectile.prefab");
                const int impactColumn=620;
                float x=impactColumn/64f;
                float y=ground.Mask.GetOriginalSurfaceHeight(impactColumn)/64f+.25f;
                var projectile=Object.Instantiate(prefab,ground.transform.TransformPoint(new Vector3(x,y,0)),Quaternion.identity)
                    .GetComponent<PirateGame.Gameplay.Buildings.CannonProjectile>();
                projectile.Launch(PirateGame.Gameplay.Territory.TerritoryOwner.Blue,Vector2.down*4f,1,5,.30f);
                float limit=Time.realtimeSinceStartup+5f;
                while (ground.Mask.Checksum()==initial && Time.realtimeSinceStartup<limit) yield return null;
                Assert.AreNotEqual(initial,ground.Mask.Checksum(),"Real projectile must still remove terrain with debug off.");

                uint afterImpact=ground.Mask.Checksum();
                GameplayDebugTools.Enabled=true;
                yield return ClickTerrain();
                Assert.AreNotEqual(afterImpact,ground.Mask.Checksum(),"Opted-in direct Editor click should cut terrain.");
            }
            finally { InputSystem.RemoveDevice(mouse); }
        }

        [UnityTest] public IEnumerator NormalCampaignLeavesDebugBuildingsAndHotkeysInactive()
        {
            Click("campaign"); Click("fight"); yield return FinishCampaignIntroduction();
            yield return Field(BattleMode.Campaign);
            Assert.IsNull(Object.FindFirstObjectByType<PirateGame.Gameplay.Terrain.BuildingActor>());
            var ground = Object.FindFirstObjectByType<PirateGame.Gameplay.Terrain.DestructibleTerrain>();
            uint initial = ground.Mask.Checksum();
            foreach (var key in new[]{Key.F9,Key.F8})
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftShift,key));
                yield return null;
                yield return Release();
            }
            Assert.IsNull(Object.FindFirstObjectByType<PirateGame.Gameplay.Terrain.BuildingActor>());
            Assert.AreEqual(initial,ground.Mask.Checksum());
            yield return LeaveField();
        }

        IEnumerator LeaveField()
        {
            string map = ui.launch.Context.MapId;
            ui.launch.Leave();
            float limit = Time.realtimeSinceStartup + 15;
            while(ui.launch.Busy && Time.realtimeSinceStartup < limit) yield return null;
            PageIs(Page.MainMenu);
            Assert.IsFalse(SceneManager.GetSceneByName(map).isLoaded);
            Assert.IsNull(Object.FindFirstObjectByType<PirateGame.Gameplay.Terrain.BuildingActor>());
            Assert.IsNull(ui.launch.Context);
            Assert.IsTrue(ui.launch.menuCamera.isActiveAndEnabled);
            Assert.IsTrue(ui.View.gameObject.activeInHierarchy);
        }

        [UnityTest] public IEnumerator SingleHostFishNetSceneMembershipAndOnlineBootstrap()
        {
            GameplayDebugTools.Enabled = true;
            if (!ui.network.Steam.IsReady) Assert.Ignore(ui.network.Steam.LastError);
            yield return EnableMultiplayerForNetworkTest();
            Click("multiplayer"); Click("create");
            var manager = ui.network.Session.Manager;
            float until = Time.realtimeSinceStartup + 35;
            while (ui.room.View.Lobby == 0 && Time.realtimeSinceStartup < until) yield return null;
            Assert.IsTrue(ui.network.Session.IsAuthenticated);
            var lobby = ui.network.Lobby.LobbyId;
            var host = manager.ServerManager.Clients[manager.ClientManager.Connection.ClientId];
            // Isolate scene membership with one actual connection. The absent seat never joins or spawns.
            var fixture = new BattleLaunchContext(BattleMode.OnlinePvP,0,0,1,1,lobby,"scene-membership-test",host.ClientId,host.ClientId+1);
            ui.launch.AcceptOnline(fixture);
            manager.SceneManager.LoadConnectionScenes(host,new FishNet.Managing.Scened.SceneLoadData(BattleLaunchContext.DefaultMap));
            until = Time.realtimeSinceStartup + 30;
            while (!host.Scenes.Contains(SceneManager.GetSceneByName(BattleLaunchContext.DefaultMap)) && Time.realtimeSinceStartup < until) yield return null;
            Assert.IsTrue(host.Scenes.Contains(SceneManager.GetSceneByName(BattleLaunchContext.DefaultMap)));
            Assert.AreEqual(lobby,ui.network.Lobby.LobbyId);
            Assert.IsTrue(ui.network.Session.IsAuthenticated);
            Assert.AreSame(manager,ui.network.Session.Manager);
            Assert.IsTrue(Object.FindFirstObjectByType<BattleSessionBootstrap>().IsOnline);
            Assert.IsEmpty(Object.FindObjectsByType<ZeppelinLocalInput>(FindObjectsSortMode.None));
            Assert.IsEmpty(Object.FindObjectsByType<ZeppelinNetworkInput>(FindObjectsSortMode.None));
            yield return null;
            AssertBuildingPair();
            var building = Object.FindFirstObjectByType<PirateGame.Gameplay.Terrain.BuildingActor>();
            Assert.IsNotNull(building);
            int destructionCount = 0;
            building.Destroyed += _ => destructionCount++;
            Assert.IsFalse(building.TryDestroy(PirateGame.Gameplay.Terrain.DestructionReason.DevelopmentTest));
            // Exercise the installed FishNet serializer and reliable host-local path without creating a second seat.
            var sample = new PirateGame.Gameplay.Terrain.BuildingSnapshot {
                Match = fixture.MatchId, Building = building.BuildingId, Serial = 4, TerrainSequence = 3,
                SourceTerrain = 1, SourceRevision = 4, Position = Vector3.down, Rotation = Quaternion.Euler(0,0,15),
                Phase = PirateGame.Gameplay.Terrain.BuildingPhase.Destroyed,
                Reason = PirateGame.Gameplay.Terrain.DestructionReason.DifferentSurfaceLayer
            };
            bool received = false;
            void Observe(PirateGame.Gameplay.Terrain.BuildingSnapshot msg, FishNet.Transporting.Channel channel)
            {
                received = msg.Building == sample.Building && msg.Serial == sample.Serial &&
                    msg.TerrainSequence == sample.TerrainSequence && msg.SourceTerrain == sample.SourceTerrain &&
                    msg.Phase == sample.Phase && Quaternion.Angle(msg.Rotation,sample.Rotation) < .1f &&
                    msg.Reason == sample.Reason && msg.SourceRevision == sample.SourceRevision &&
                    msg.Match == sample.Match && msg.Position == sample.Position && channel == FishNet.Transporting.Channel.Reliable;
                building.Receive(msg,channel);
            }
            manager.ClientManager.RegisterBroadcast<PirateGame.Gameplay.Terrain.BuildingSnapshot>(Observe);
            try
            {
                manager.ServerManager.Broadcast(host,sample,true,FishNet.Transporting.Channel.Reliable);
                until = Time.realtimeSinceStartup + 5;
                while (!received && Time.realtimeSinceStartup < until) yield return null;
                Assert.IsTrue(received);
                manager.ClientManager.Broadcast(sample,FishNet.Transporting.Channel.Reliable);
            }
            finally { manager.ClientManager.UnregisterBroadcast<PirateGame.Gameplay.Terrain.BuildingSnapshot>(Observe); }
            Assert.AreEqual(1,building.GetComponents<PirateGame.Gameplay.Terrain.BuildingSupport>().Length);
            Assert.IsFalse(ui.launch.IsActive);
            var field = Object.FindFirstObjectByType<BattleSessionBootstrap>();
            Assert.IsNotNull(field.Online);
            Assert.IsFalse(field.Online.Simulating);
            float timeScale = Time.timeScale;
            yield return KeyDown(Key.Escape);
            Assert.IsTrue(field.Online.LocalMenuOpen);
            Assert.AreEqual(timeScale, Time.timeScale);
            yield return Release();
            yield return KeyDown(Key.Escape);
            Assert.IsFalse(field.Online.LocalMenuOpen);
            yield return Release();
            var health = Object.FindObjectsByType<PirateGame.Gameplay.Combat.CombatTarget>(FindObjectsSortMode.None)
                .First(target => target.IsShip).Health;
            int hitPoints = health.CurrentHealth;
            Assert.IsFalse(health.ApplyDamage(1));
            Assert.AreEqual(hitPoints, health.CurrentHealth);
            var gold = Object.FindFirstObjectByType<PirateGame.Gameplay.Economy.GoldEconomy>();
            int balance = gold.GetGold(TerritoryOwner.Blue);
            Assert.IsFalse(gold.TrySpendGold(TerritoryOwner.Blue, 20));
            manager.ClientManager.Broadcast(new BattleInputAction { Match = fixture.MatchId, Sequence = 1, Button = 1 });
            manager.ClientManager.Broadcast(new BattleInputAction { Match = "old-match", Sequence = 1, Button = 1 });
            var ground = Object.FindFirstObjectByType<PirateGame.Gameplay.Terrain.DestructibleTerrain>();
            var checksum = ground.Mask.Checksum();
            Assert.Zero(ground.ApplyDestruction(200,100,12));
            manager.ClientManager.Broadcast(new PirateGame.Gameplay.Terrain.TerrainCut {
                Match = fixture.MatchId, Terrain = ground.TerrainId, Request = 1, X = 200, Y = 100, Radius = 12
            });
            yield return new WaitForSecondsRealtime(.2f);
            Assert.AreEqual(checksum,ground.Mask.Checksum());
            Assert.AreEqual(balance, gold.GetGold(TerritoryOwner.Blue));
            ui.launch.Leave();
            until = Time.realtimeSinceStartup + 30;
            while (ui.launch.Busy && Time.realtimeSinceStartup < until) yield return null;
            PageIs(Page.Multiplayer);
            Assert.IsNull(ui.launch.Context);
            Assert.AreEqual(0,destructionCount);
            Assert.IsFalse(SceneManager.GetSceneByName(BattleLaunchContext.DefaultMap).isLoaded);
        }

        IEnumerator Navigate(Key key, string target)
        {
            yield return KeyDown(key);
            AssertSelected(target);
            yield return Release();
        }

        void AssertSelected(string key)
        {
            Assert.AreSame(ui.View.Item(key), EventSystem.current.currentSelectedGameObject, key);
        }

        [UnityTest] public IEnumerator MainMenuUsesExplicitKeyboardGraphAndIndependentVisualScale()
        {
            PageIs(Page.MainMenu);
            Assert.IsFalse(ui.screens[(int)Page.Title].gameObject.activeSelf);
            Assert.IsFalse(Cursor.visible);
            var campaign = ui.View.Item("campaign");
            var skirmish = ui.View.Item("skirmish");
            var multiplayer = ui.View.Item("multiplayer");
            AssertSelected("campaign");
            Assert.That(campaign.transform.Find("Visual").localScale.x, Is.EqualTo(1.05f));
            Assert.That(skirmish.transform.Find("Visual").localScale.x, Is.EqualTo(1f));
            var origins = new[] { campaign, skirmish, multiplayer };
            var positions = Array.ConvertAll(origins, item => ((RectTransform)item.transform).anchoredPosition);

            yield return Navigate(Key.W, "campaign");
            yield return Navigate(Key.LeftArrow, "campaign");
            yield return KeyDown(Key.S);
            AssertSelected("skirmish");
            yield return new WaitForSecondsRealtime(.58f);
            AssertSelected("skirmish");
            yield return Release();
            yield return Navigate(Key.DownArrow, "multiplayer");
            yield return Navigate(Key.RightArrow, "multiplayer");
            yield return Navigate(Key.S, "credits");
            yield return Navigate(Key.DownArrow, "credits");
            yield return Navigate(Key.A, "settings");
            Assert.IsTrue(ui.View.Item("settings").transform.Find("Visual/Surface").GetComponent<Image>().enabled);
            yield return Navigate(Key.LeftArrow, "settings");
            yield return Navigate(Key.UpArrow, "multiplayer");
            yield return Navigate(Key.DownArrow, "credits");
            yield return Navigate(Key.D, "quit");
            yield return Navigate(Key.RightArrow, "quit");
            yield return Navigate(Key.W, "multiplayer");
            yield return Navigate(Key.UpArrow, "skirmish");
            yield return Navigate(Key.W, "campaign");
            CollectionAssert.AreEqual(positions, Array.ConvertAll(origins, item => ((RectTransform)item.transform).anchoredPosition));
            Assert.That(Array.FindAll(origins, item => item.transform.Find("Visual").localScale.x > 1f), Has.Length.EqualTo(1));

            skirmish.GetComponent<Button>().interactable = false;
            yield return Navigate(Key.DownArrow, "multiplayer");
            skirmish.GetComponent<Button>().interactable = true;
        }

        [UnityTest] public IEnumerator CampaignMapUsesMetadataAndPresentsProgressWithoutWritingPlayerState()
        {
            yield return KeyDown(Key.Enter);
            yield return new WaitForSecondsRealtime(.18f);
            yield return Release();
            PageIs(Page.Campaign);
            AssertSelected("fight");
            var map = ui.View.GetComponent<CampaignMapScreen>();
            var content = ui.View.transform.Find("WorldMapViewport/WorldMapContent");
            var overlay = ui.View.transform.Find("ScreenOverlay");
            var nodes = content.GetComponentsInChildren<CampaignLevelNode>();
            var levels = map.Geometry.Levels;
            Assert.AreEqual(10, nodes.Length);
            Assert.AreEqual(9, nodes.Count(n => n.Locked));
            Assert.IsTrue(nodes.All(n => !n.GetComponent<Selectable>()));
            Assert.AreEqual(new Vector2(5760,2160), ((RectTransform)content).sizeDelta);
            Assert.AreEqual(new Vector2(1920,1080), map.Geometry.ViewportSize);
            Assert.IsFalse(content.parent.GetComponent<Mask>().showMaskGraphic);
            for (int i = 0; i < levels.Length; i++)
            {
                var position = (RectTransform)nodes[i].transform;
                Assert.AreEqual(levels[i].id, nodes[i].LevelId);
                Assert.AreEqual(map.Geometry.ToMapLocal(levels[i].Pixels), position.anchoredPosition);
            }

            var ship = (RectTransform)content.Find("CampaignShip");
            Assert.AreEqual(new Vector2(100,60), ship.sizeDelta);
            Assert.AreEqual(new Vector2(.5f,.5f), ship.pivot);
            Assert.That(Vector2.Distance(map.Geometry.ToMapLocal(map.Geometry.ShipStartPixels), ship.anchoredPosition), Is.LessThan(.01f));
            Assert.Greater(Vector2.Distance(ship.anchoredPosition,map.Geometry.ToMapLocal(levels[0].Pixels)),100f);
            Assert.That(Mathf.DeltaAngle(ship.localEulerAngles.z,map.Geometry.ShipStartAngle), Is.EqualTo(0).Within(.01f));
            var clip = (RectTransform)overlay.Find("CampaignProgress/FillClip");
            var counter = overlay.Find("CampaignProgress/Counter").GetComponent<TMP_Text>();
            var panel = overlay.Find("LevelInformationPanel").GetComponent<CampaignLevelPanel>();
            Assert.AreEqual("Campaign_01",panel.LevelId);
            Assert.AreEqual("FIRST VOYAGE",panel.transform.Find("Level Title").GetComponent<TMP_Text>().text);
            Assert.IsTrue(panel.CanFight);
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                float distance = map.RouteDistance;
                Canvas.ForceUpdateCanvases();
                Vector2 point = RectTransformUtility.WorldToScreenPoint(null,ui.View.Item("fight").transform.position);
                InputSystem.QueueStateEvent(mouse,new MouseState { position=point, scroll=new Vector2(0,120) }.WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse,new MouseState { position=point });
                yield return null;
                PageIs(Page.Campaign);
                AssertSelected("fight");
                Assert.AreEqual(distance, map.RouteDistance);
            }
            finally { InputSystem.RemoveDevice(mouse); }
            Assert.AreEqual("0 / 10",counter.text);
            Assert.IsFalse(clip.gameObject.activeSelf);
            foreach (int n in new[] { 1, 5, 10 })
            {
                map.SetProgress(n);
                Assert.AreEqual($"{n} / 10", counter.text);
                Assert.That(clip.rect.width, Is.EqualTo(n * 24f).Within(.01f));
                Assert.That(((RectTransform)clip.GetChild(0)).rect.width, Is.EqualTo(Mathf.Max(21f,n*24f)).Within(.01f));
            }

            var node = nodes[0];
            var disk = node.transform.Find("Disk").GetComponent<Image>();
            Assert.AreEqual("Campaign_Node_Selected",disk.sprite.name);
            Assert.IsTrue(node.transform.Find("Halo").GetComponent<Image>().enabled);
            node.Present(levels[0],true,false,false,3);
            Assert.IsFalse(node.Completed);
            Assert.AreEqual("Campaign_Node_Available",disk.sprite.name);
            node.Present(levels[0],true,false,true,3);
            Assert.AreEqual("Campaign_Node_Completed",disk.sprite.name);
            Assert.AreEqual(2,node.transform.Find("Badges").GetComponentsInChildren<Image>().Count(icon => icon.sprite.name == "Campaign_Badge_Earned"));
            Assert.AreEqual("Campaign_Node_Locked", nodes[1].transform.Find("Disk").GetComponent<Image>().sprite.name);

            var header = overlay.Find("CampaignHeader").position;
            foreach (int level in new[] { 4, 7, 10 })
            {
                map.SetCameraCenter(map.Geometry.CameraCenter(levels[level-1].id));
                Assert.AreEqual(header,overlay.Find("CampaignHeader").position);
            }
            panel.Present(levels[1],null,0);
            panel.SetPresentation(1f,false);
            Assert.IsFalse(panel.CanFight);
            Action(Command.Prepare);
            PageIs(Page.Campaign);
            Assert.IsFalse(ui.launch.Busy);
            yield return Navigate(Key.Escape,"campaign");
            Click("campaign");
            Assert.AreEqual("0 / 10",counter.text);
            Assert.AreEqual("Campaign_Node_Selected",disk.sprite.name);
            Assert.IsTrue(panel.CanFight);
        }

        static readonly Key[] campaignConfirmKeys = { Key.Enter, Key.Space };

        [UnityTest] public IEnumerator CampaignApproachAnimatesPanelAndHaloAndKeepsBadgesSeparate()
        {
            Click("campaign");
            var map = ui.View.GetComponent<CampaignMapScreen>();
            var panel = map.GetComponentInChildren<CampaignLevelPanel>();
            var panelRect = (RectTransform)panel.transform;
            var group = panel.GetComponent<CanvasGroup>();
            var node = map.GetComponentsInChildren<CampaignLevelNode>()[0];
            var halo = node.transform.Find("Halo").GetComponent<Image>();
            var counter = map.transform.Find("ScreenOverlay/CampaignProgress/Counter").GetComponent<TMP_Text>();
            Assert.AreEqual(0f, group.alpha);
            float below = panelRect.anchoredPosition.y;
            var nodePosition = ((RectTransform)node.transform).anchoredPosition;
            yield return TravelUntil(() => group.alpha > .05f && halo.enabled, .5f);
            Assert.Greater(panelRect.anchoredPosition.y, below);
            yield return TravelUntil(() => group.alpha == 1f, .5f);
            float shown = panelRect.anchoredPosition.y;
            float pulse = halo.color.a;
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(Mathf.Abs(halo.color.a - pulse), Is.GreaterThan(.02f));
            Assert.AreEqual(nodePosition, ((RectTransform)node.transform).anchoredPosition);

            yield return KeyDown(Key.D);
            yield return TravelUntil(() => map.RouteDistance > 112f, 1f);
            Assert.IsFalse(map.CanFight);
            Assert.AreEqual(shown, panelRect.anchoredPosition.y, "Visual retention keeps a stable panel just outside Fight range.");
            yield return TravelUntil(() => !panel.gameObject.activeSelf, 1f);
            Assert.Less(panelRect.anchoredPosition.y, shown);
            Assert.IsFalse(halo.enabled);
            yield return KeyDown(Key.A);
            yield return TravelUntil(() => map.CanFight, 2f);
            yield return TravelUntil(() => group.alpha == 1f, .5f);
            Assert.AreEqual(shown, panelRect.anchoredPosition.y);

            var sampleProgress = new CampaignPreviewProgress();
            Assert.IsTrue(sampleProgress.RecordPreviewWin(1));
            Assert.IsFalse(sampleProgress.RecordPreviewWin(1));
            yield return Release();
            map.Present(sampleProgress, level => level.Playable);
            Assert.AreEqual("1 / 10", counter.text);
            Assert.IsTrue(node.Completed);
            node.Present(map.Geometry.Levels[0], true, false, true, 7);
            Assert.AreEqual("1 / 10", counter.text);
            yield return Navigate(Key.Escape, "campaign");
            Click("campaign");
            Assert.AreEqual("0 / 10", counter.text);
        }

        [UnityTest] public IEnumerator CampaignFailedEntryClearsFadeAndCanBeRetried()
        {
            Click("campaign");
            var map = ui.View.GetComponent<CampaignMapScreen>();
            var level = map.Geometry.Levels[0];
            string original = level.gameplay_scene;
            yield return KeyDown(Key.Enter);
            Assert.IsTrue(map.IsEntering);
            try
            {
                level.gameplay_scene = "MissingCampaignScene";
                LogAssert.Expect(LogType.Error,
                    new System.Text.RegularExpressions.Regex("Campaign entry failed for Campaign_01"));
                yield return TravelUntil(() => !map.IsEntering, 2f);
                PageIs(Page.Campaign);
                var fade = map.GetComponentInParent<Canvas>().rootCanvas.transform.Find("Campaign Entry Fade").GetComponent<Image>();
                Assert.IsFalse(fade.enabled);
            }
            finally { level.gameplay_scene = original; }
            yield return Release();
            Assert.IsTrue(map.CanFight);
            yield return KeyDown(Key.Space);
            yield return TravelUntil(() => ui.launch.IntroductionPending, 2f);
        }

        [UnityTest] public IEnumerator CampaignSceneMetadataInitializesAcrossThreeKeyboardVisits()
        {
            for (int visit = 0; visit < 3; visit++)
            {
                yield return KeyDown(Key.Enter);
                yield return new WaitForSecondsRealtime(.22f);
                yield return Release();
                PageIs(Page.Campaign);
                var map = ui.View.GetComponent<CampaignMapScreen>();
                Assert.AreEqual(new Vector2(5760, 2160), map.Geometry.WorldSize);
                Assert.AreEqual(10, map.Geometry.Levels.Length);
                Assert.AreEqual(map.Geometry.ShipStartArcPixels, map.RouteDistance);
                Assert.IsTrue(map.CanFight);
                yield return KeyDown(Key.D);
                yield return TravelUntil(() => map.RouteDistance > 135f);
                yield return KeyDown(Key.Escape);
                yield return Release();
                PageIs(Page.MainMenu);
                AssertSelected("campaign");
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator CampaignKeyboardTravelsAndOnlyOffersFightNearFirstVoyage()
        {
            yield return KeyDown(Key.Enter);
            yield return new WaitForSecondsRealtime(.25f);
            PageIs(Page.Campaign);
            yield return Release();
            var map = ui.View.GetComponent<CampaignMapScreen>();
            var viewport = map.transform.Find("WorldMapViewport");
            var ship = (RectTransform)viewport.Find("WorldMapContent/CampaignShip");
            var overlay = map.transform.Find("ScreenOverlay");
            var header = overlay.Find("CampaignHeader").position;
            var startingCamera = map.CameraCenterPixels;
            var startingDistance = map.RouteDistance;
            Assert.IsTrue(map.CanFight);

            yield return KeyDown(Key.W);
            yield return TravelUntil(() => map.RouteDistance > startingDistance + 35f);
            Assert.IsFalse(map.CanFight);
            AssertSelected("back");
            yield return QueueCampaignKeys(Key.D, Key.LeftArrow, Key.W, Key.DownArrow);
            yield return new WaitForSecondsRealtime(.24f);
            var coastingDistance = map.RouteDistance;
            var stoppedAngle = ship.localEulerAngles.z;
            yield return new WaitForSecondsRealtime(.13f);
            Assert.AreEqual(coastingDistance, map.RouteDistance);
            Assert.AreEqual(stoppedAngle, ship.localEulerAngles.z);

            var firstLocked = map.Geometry.Levels[1];
            yield return KeyDown(Key.RightArrow);
            yield return TravelUntil(() => map.RouteDistance > firstLocked.arc_distance_px - 20f);
            Assert.IsTrue(map.Geometry.Levels[1].initial_state == "locked");
            yield return QueueCampaignKeys(Key.RightArrow, Key.Space);
            yield return TravelUntil(() => map.RouteDistance > 1600f);
            PageIs(Page.Campaign);
            Assert.IsFalse(map.CanFight);
            Assert.AreEqual(header, overlay.Find("CampaignHeader").position);
            Assert.Greater(map.CameraCenterPixels.x, startingCamera.x);
            Assert.That(map.CameraCenterPixels, Is.EqualTo(map.Geometry.ClampCamera(map.CameraCenterPixels)));
            yield return Release();
            yield return new WaitForSecondsRealtime(.4f);
            Assert.That(Mathf.Abs(map.CameraCenterPixels.y - startingCamera.y), Is.GreaterThan(10f));

            yield return KeyDown(Key.LeftArrow);
            yield return TravelUntil(() => map.RouteDistance < 1200f);
            map.Geometry.Route.Evaluate(map.RouteDistance, out var point, out var tangent);
            Assert.That(Vector2.Distance(map.Geometry.ToMapLocal(point), ship.anchoredPosition), Is.LessThan(.01f));
            var shipForward = (Vector2)(ship.localRotation * Vector3.right);
            Assert.That(Vector2.Dot(shipForward, new Vector2(-tangent.x, tangent.y)), Is.GreaterThan(.95f));

            yield return KeyDown(Key.Escape);
            PageIs(Page.MainMenu);
            AssertSelected("campaign");
            var closedPose = ship.anchoredPosition;
            yield return KeyDown(Key.D);
            Assert.AreEqual(closedPose, ship.anchoredPosition);
            yield return Release();
            yield return KeyDown(Key.Space);
            yield return new WaitForSecondsRealtime(.25f);
            PageIs(Page.Campaign);
            Assert.AreEqual(startingDistance, map.RouteDistance);
            Assert.IsTrue(map.CanFight);
            yield return Release();
            yield return KeyDown(Key.Enter);
            yield return TravelUntil(() => ui.launch.IntroductionPending, 2f);
        }

        IEnumerator FinishCampaignIntroduction()
        {
            yield return Release();
            yield return TravelUntil(() => ui.Current == Page.Dialogue && ui.launch.IntroductionPending, 10f);
            var intro = Object.FindFirstObjectByType<CampaignIntroduction>();
            int level = ui.launch.Context.CampaignLevelId;
            var lines = level == 1 ? ui.catalog.dialogue : ui.catalog.stages[level - 1].dialogue;
            for (int i = 0; i < lines.Length; i++)
            {
                yield return TravelUntil(() => intro.LineIsComplete, 3f);
                yield return KeyDown(Key.Space);
                yield return Release();
            }
            LevelObjectiveOverlay objective = null;
            yield return TravelUntil(() => (objective = Object.FindFirstObjectByType<LevelObjectiveOverlay>()) && objective.CanContinue, 3f);
            yield return KeyDown(Key.Enter);
            yield return Release();
            yield return TravelUntil(() => ui.launch.IsActive, 2f);
        }

        IEnumerator QueueCampaignKeys(params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            yield return null;
        }

        static IEnumerator TravelUntil(Func<bool> reached, float timeout = 12f)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (!reached() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(reached(), "Campaign ship did not reach the expected route distance.");
        }

        [UnityTest] public IEnumerator StormbreakerFightFromLegacySaveKeepsItsShieldLoadoutAndIntro()
        {
            string key = "CampaignStormbreakerTest." + Guid.NewGuid().ToString("N");
            try
            {
                PlayerPrefs.SetInt(key, 0x17);
                CampaignPreviewProgress.EditorTestSaveKey = key;
                yield return SceneManager.LoadSceneAsync("MainMenu");
                ui = Object.FindFirstObjectByType<ScreenRouter>();
                Click("campaign");
                var map = ui.View.GetComponent<CampaignMapScreen>();
                var third = map.Geometry.Levels[2];
                float deadline = Time.realtimeSinceStartup + 20;
                while (map.RouteDistance < third.arc_distance_px - 25 && Time.realtimeSinceStartup < deadline)
                {
                    map.Geometry.Route.Evaluate(map.RouteDistance, out _, out var direction);
                    yield return QueueCampaignKeys(Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
                        ? direction.x > 0 ? Key.D : Key.A
                        : direction.y > 0 ? Key.S : Key.W);
                }
                yield return Release();
                Assert.That(map.RouteDistance, Is.GreaterThanOrEqualTo(third.arc_distance_px - 25));
                Assert.IsTrue(map.CanFight);
                Assert.IsTrue(map.GetComponentsInChildren<CampaignLevelNode>()
                    .Single(node => node.LevelId == "Campaign_04").Locked);
                yield return KeyDown(Key.Enter);
                yield return TravelUntil(() => ui.launch.IsSceneReady, 12);
                var context = ui.launch.Context;
                Assert.AreEqual(BattleLaunchContext.CampaignScenePath(3), SceneManager.GetSceneByName(context.MapId).path);
                Assert.AreEqual(2, context.AiDifficulty);
                Assert.AreEqual(BattleCards.Shield, BattleCards.Card(context.BlueLoadout, 3));
                Assert.AreEqual(BattleCards.Shield, BattleCards.Card(context.RedLoadout, 3));
                Assert.Zero(Object.FindFirstObjectByType<BattleMatch>().ActiveGameplaySeconds);
                yield return FinishCampaignIntroduction();
                Assert.That(Object.FindObjectsByType<Gameplay.Terrain.DestructibleTerrain>(FindObjectsSortMode.None), Has.Length.EqualTo(5));
                Assert.That(Object.FindObjectsByType<Gameplay.Economy.GoldDeposit>(FindObjectsSortMode.None), Has.Length.EqualTo(4));
                var match = Object.FindFirstObjectByType<BattleMatch>();
                Assert.IsTrue(match.PlayerHeadquarters.ApplyDamage(match.PlayerHeadquarters.CurrentHealth));
                yield return TravelUntil(() => ui.Current == Page.Defeat && ui.CampaignResult, 5);
                Assert.IsFalse(GameObject.Find("Campaign Card Reward"));
                Assert.AreEqual(0x17, PlayerPrefs.GetInt(key));
                yield return LeaveField();
            }
            finally
            {
                CampaignPreviewProgress.EditorTestSaveKey = string.Empty;
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        [UnityTest] public IEnumerator CampaignMapFightOpensIntroductionAndPreservesDialogueAndBattle(
            [ValueSource(nameof(campaignConfirmKeys))] Key key)
        {
            Click("campaign");
            var map = ui.View.GetComponent<CampaignMapScreen>();
            var ship = (RectTransform)map.transform.Find("WorldMapViewport/WorldMapContent/CampaignShip");
            float start = map.RouteDistance;
            yield return KeyDown(key);
            Assert.IsTrue(map.IsEntering);
            Assert.IsFalse(map.CanFight);
            yield return QueueCampaignKeys(Key.Enter, Key.Space, Key.D, Key.Escape);
            yield return TravelUntil(() => map.RouteDistance < start - 10f, .7f);
            PageIs(Page.Campaign);
            Assert.That(map.RouteDistance, Is.InRange(0.01f, start - 10f));
            map.Geometry.Route.Evaluate(map.RouteDistance, out var point, out _);
            Assert.That(Vector2.Distance(map.Geometry.ToMapLocal(point), ship.anchoredPosition), Is.LessThan(.02f));
            yield return TravelUntil(() => map.RouteDistance == map.Geometry.Levels[0].arc_distance_px, 1f);
            PageIs(Page.Campaign);
            Assert.That(Vector2.Distance(ship.anchoredPosition, map.Geometry.ToMapLocal(map.Geometry.Levels[0].Pixels)), Is.LessThan(.02f));
            Image fade = null;
            var canvas = map.GetComponentInParent<Canvas>().rootCanvas.transform;
            yield return TravelUntil(() =>
            {
                var overlay = canvas.Find("Campaign Entry Fade");
                return overlay && (fade = overlay.GetComponent<Image>()).enabled && fade.color.a > .1f;
            }, .5f);
            yield return TravelUntil(() => ui.launch.IntroductionPending, 2f);
            Assert.IsFalse(fade.enabled);
            yield return FinishCampaignIntroduction();
            yield return Field(BattleMode.Campaign);
            yield return LeaveField();
        }

        [UnityTest] public IEnumerator MainMenuKeyboardOpensAllRoutesAndReturnsFocusWithoutRepeatedSubmit()
        {
            yield return KeyDown(Key.Enter);
            Assert.That(ui.View.Item("campaign").transform.Find("Visual/Surface").GetComponent<Image>().sprite.name,
                Is.EqualTo("UI_Button_Pressed"));
            yield return new WaitForSecondsRealtime(.22f);
            PageIs(Page.Campaign);
            AssertSelected("fight");
            yield return Release();
            yield return Navigate(Key.Escape, "campaign");

            yield return Navigate(Key.S, "skirmish");
            yield return KeyDown(Key.Space);
            yield return new WaitForSecondsRealtime(.22f);
            PageIs(Page.Skirmish);
            AssertSelected("local");
            yield return Release();
            yield return Navigate(Key.Escape, "skirmish");

            Assert.IsFalse(ui.View.Item("multiplayer").GetComponent<Button>().IsInteractable());
            LabelIs("multiplayerStatus", "Coming Soon");
            Action(Command.Multiplayer);
            PageIs(Page.MainMenu);
            yield return Navigate(Key.DownArrow, "credits");
            yield return KeyDown(Key.Space);
            yield return new WaitForSecondsRealtime(.17f);
            PageIs(Page.Credits);
            yield return Release();
            yield return Navigate(Key.Escape, "credits");

            yield return Navigate(Key.LeftArrow, "settings");
            yield return KeyDown(Key.Enter);
            yield return new WaitForSecondsRealtime(.17f);
            PageIs(Page.Settings);
            yield return Release();
            yield return Navigate(Key.Escape, "settings");

            yield return Navigate(Key.D, "credits");
            yield return Navigate(Key.D, "quit");
            yield return KeyDown(Key.Space);
            yield return new WaitForSecondsRealtime(.22f);
            Assert.IsTrue(ui.QuitOpen);
            AssertSelected("cancel");
            yield return Release();
            yield return Navigate(Key.Escape, "quit");
            Assert.IsFalse(ui.QuitOpen);
            yield return Navigate(Key.Escape, "quit");
            PageIs(Page.MainMenu);
        }

        [UnityTest] public IEnumerator LobbyInputConsumesEscapeBeforePageNavigation()
        {
            yield return EnableMultiplayerForNetworkTest();
            Click("multiplayer");
            var field=ui.View.Item("id").GetComponent<TMP_InputField>();
            field.Select(); field.ActivateInputField();
            yield return null; yield return null;
            Assert.IsTrue(field.isFocused);
            yield return KeyDown(Key.Escape); PageIs(Page.Multiplayer);
            yield return Release();
            Click("back"); PageIs(Page.MainMenu);
        }

        [UnityTest] public IEnumerator SkirmishBattleTypesPreserveKeyboardRoutes()
        {
            var background = ui.View.GetComponentsInChildren<Image>().Single(image => image.name == "Main Menu Background").sprite;
            yield return Navigate(Key.S, "skirmish");
            yield return KeyDown(Key.Space);
            yield return new WaitForSecondsRealtime(.22f);
            yield return Release();
            PageIs(Page.Skirmish);
            AssertSelected("local");

            var screen = ui.View;
            var title = screen.transform.Find("Skirmish Title").GetComponent<TMP_Text>();
            Assert.AreEqual("SKIRMISH", title.text);
            Assert.AreEqual("Pirata One", title.font.faceInfo.familyName);
            Assert.AreEqual(new Color32(25, 56, 76, 255), (Color32)title.color);
            Assert.AreSame(background, screen.transform.Find("Main Menu Background").GetComponent<Image>().sprite);
            Assert.AreEqual(2, screen.GetComponentsInChildren<MenuKitButton>().Length);
            Assert.IsFalse(screen.GetComponentsInChildren<Graphic>().Any(graphic => graphic.raycastTarget));
            Assert.AreEqual("UI_Button_Selected", Surface("local").sprite.name);
            Assert.AreEqual("UI_Button_Normal", Surface("ai").sprite.name);
            yield return Navigate(Key.S, "ai");
            yield return Navigate(Key.W, "local");
            yield return Navigate(Key.DownArrow, "ai");
            yield return Navigate(Key.UpArrow, "local");

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter, Key.Space));
            yield return null;
            yield return null;
            Assert.AreEqual("UI_Button_Pressed", Surface("local").sprite.name);
            yield return new WaitForSecondsRealtime(.32f);
            PageIs(Page.Map);
            Assert.AreEqual(PreviewMode.Local, ui.Mode);
            yield return Release();
            LabelIs("mapName", "COMPETITIVE 01");
            LabelIs("mapCounter", "1 / 2");
            Assert.IsTrue(ui.View.transform.Find("Previous Map").gameObject.activeInHierarchy);
            Assert.IsTrue(ui.View.transform.Find("Next Map").gameObject.activeInHierarchy);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.RightArrow));
            yield return null;
            yield return null;
            yield return Release();
            LabelIs("mapName", "RANDOM MAP");
            LabelIs("mapCounter", "2 / 2");
            Assert.IsTrue(ui.View.transform.Find("Map Preview Frame/Random Map Preview").gameObject.activeInHierarchy);
            yield return KeyDown(Key.A); yield return Release();
            LabelIs("mapName", "COMPETITIVE 01");
            yield return KeyDown(Key.LeftArrow); yield return Release();
            LabelIs("mapName", "RANDOM MAP");
            yield return KeyDown(Key.Enter);
            yield return new WaitForSecondsRealtime(.22f);
            yield return Release();
            PageIs(Page.Local);
            Assert.IsFalse(ui.SecondJoined);

            yield return Navigate(Key.Escape, "continue");
            LabelIs("mapName", "RANDOM MAP");
            yield return Navigate(Key.Escape, "local");
            yield return Navigate(Key.DownArrow, "ai");
            yield return KeyDown(Key.Enter);
            yield return new WaitForSecondsRealtime(.22f);
            yield return Release();
            PageIs(Page.Map);
            Assert.AreEqual(PreviewMode.AI, ui.Mode);
            LabelIs("mapName", "COMPETITIVE 01");
            yield return KeyDown(Key.Space);
            yield return new WaitForSecondsRealtime(.22f);
            yield return Release();
            PageIs(Page.AI);
            Assert.IsTrue(PreparationPanel(1).gameObject.activeInHierarchy);
            Assert.IsNull(PreparationPanel(2));
            Assert.IsFalse(ui.View.GetComponentsInChildren<Graphic>().Any(graphic => graphic.raycastTarget));

            yield return Navigate(Key.Escape, "continue");
            yield return Navigate(Key.Escape, "ai");
            yield return Navigate(Key.Escape, "skirmish");
            PageIs(Page.MainMenu);
            Assert.AreSame(background, ui.View.GetComponentsInChildren<Image>().Single(image => image.name == "Main Menu Background").sprite);
            yield return Navigate(Key.UpArrow, "campaign");
            yield return KeyDown(Key.Space);
            yield return new WaitForSecondsRealtime(.22f);
            yield return Release();
            PageIs(Page.Campaign);

            Image Surface(string key) => screen.Item(key).transform.Find("Visual/Surface").GetComponent<Image>();
        }

        [UnityTest] public IEnumerator MainMenuAndWireframesIgnoreMouseMovementClickAndScroll()
        {
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                IEnumerator TryMouse(GameObject item)
                {
                    Canvas.ForceUpdateCanvases();
                    var rect = (RectTransform)item.transform;
                    Vector2 point = RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=point,scroll=new Vector2(0,120)}.WithButton(MouseButton.Left));
                    yield return null;
                    yield return null;
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=point});
                    yield return null;
                    yield return null;
                }
                yield return TryMouse(ui.View.Item("skirmish"));
                PageIs(Page.MainMenu);
                AssertSelected("campaign");
                Assert.That(ui.View.Item("skirmish").transform.Find("Visual/Surface").GetComponent<Image>().sprite.name,
                    Is.EqualTo("UI_Button_Normal"));

                Click("skirmish");
                yield return TryMouse(ui.View.Item("local"));
                PageIs(Page.Skirmish);
                AssertSelected("local");
                yield return KeyDown(Key.S);
                Assert.AreEqual(Command.AI, EventSystem.current.currentSelectedGameObject.GetComponent<MenuCommand>().command);
                yield return Release();
                yield return KeyDown(Key.Space);
                yield return new WaitForSecondsRealtime(.22f);
                PageIs(Page.Map);
                Assert.AreEqual(PreviewMode.AI,ui.Mode);
            }
            finally { InputSystem.RemoveDevice(mouse); }
        }

        [UnityTest] public IEnumerator StandaloneHudRendersExternalDataAndOnlyEmitsIntent()
        {
            var hud=Object.Instantiate(ui.screens[(int)Page.Hud].battleHud,ui.transform);
            var state=new BattleHudState
            {
                gold=79, goldPerMinute=2.5f, shopOpen=true, selectedSlot=2, purchaseEnabled=true,
                friendlyShip=new ShipVitality{current=3,maximum=10},
                opposingShip=new ShipVitality{current=8,maximum=8},
                interaction=new HudInteraction{primary="Talk",primaryEnabled=true},
                objectives=new[]{new HudObjective{label="Example objective",completed=true}}
            };
            state.cards[2]=new HudCard{occupied=true,name="Test card",price="TBD"};
            int requests=0;
            hud.Requested+=(intent,index)=>{Assert.That(intent,Is.EqualTo(HudIntent.Buy));requests++;};
            try
            {
                hud.Present(state);
                Assert.AreEqual("79",hud.gold.text);
                Assert.AreEqual("+2.5/min",hud.production.text);
                Assert.AreEqual("3 / 10",hud.friendly.amount.text);
                Assert.AreEqual(hud.friendly.fullWidth*.3f,hud.friendly.fill.rectTransform.rect.width,.05f);
                Assert.AreEqual("Test card",hud.slots[2].title.text);
                Assert.IsTrue(hud.slots[2].selection.activeSelf);
                Assert.IsFalse(hud.slots[0].button.interactable);
                hud.buy.onClick.Invoke();
                Assert.AreEqual(1,requests); Assert.AreEqual(79,state.gold);
                Assert.AreEqual("Example objective",hud.objectives[0].label.text);
                state.shopOpen=false;hud.Present(state);
                Assert.IsFalse(hud.shopGroup.activeSelf);Assert.AreEqual("Talk",hud.primaryLabel.text);
                state.outcome=MatchOutcome.Defeat;hud.Present(state);
                Assert.IsTrue(hud.result.gameObject.activeSelf);Assert.AreEqual("DEFEAT",hud.result.text);
                Assert.IsFalse(hud.interactionGroup.activeSelf);
                Assert.IsEmpty(hud.GetComponentsInChildren<MenuCommand>(true));
            }
            finally { Object.Destroy(hud.gameObject); }
            yield return null;
        }

        [UnityTest] public IEnumerator SteamUnavailableKeepsOfflineMenusUsable()
        {
            ui.network.Steam.Shutdown();
            Assert.IsFalse(ui.network.Steam.IsReady);
            Assert.IsFalse(ui.View.Item("multiplayer").GetComponent<Button>().IsInteractable());
            Action(Command.Multiplayer);
            PageIs(Page.MainMenu);
            Click("skirmish"); PageIs(Page.Skirmish);
            Click("ai"); PageIs(Page.Map);
            yield return KeyDown(Key.Escape); yield return Release();
            PageIs(Page.Skirmish);
            yield return KeyDown(Key.Escape); yield return Release();
            PageIs(Page.MainMenu);
            Click("campaign"); Click("fight"); yield return FinishCampaignIntroduction();
            yield return Field(BattleMode.Campaign);
            Assert.IsFalse(ui.network.Steam.IsReady);
            yield return LeaveField();
        }

        [UnityTest] public IEnumerator LostMembershipClosesOnlinePreviewAndPreservesOfflineNavigation()
        {
            if (!ui.network.Steam.IsReady) Assert.Ignore(ui.network.Steam.LastError);
            yield return EnableMultiplayerForNetworkTest();
            Click("multiplayer"); Click("create");
            float until=Time.realtimeSinceStartup+30;
            while(ui.Current!=Page.Lobby && Time.realtimeSinceStartup<until) yield return null;
            PageIs(Page.Lobby); Action(Command.Settings);
            PageIs(Page.Settings);
            ui.network.LeaveLobby();
            yield return null; yield return null;
            PageIs(Page.Multiplayer);
            Assert.That(ui.View.Item("error").GetComponent<TMP_Text>().text,Does.Contain("ended"));
            Click("back"); Click("campaign"); PageIs(Page.Campaign);
        }

        [UnityTest] public IEnumerator RealSteamButtonsValidateIdCreateCopyAndLeave()
        {
            if (!ui.network.Steam.IsReady) Assert.Ignore(ui.network.Steam.LastError);
            yield return EnableMultiplayerForNetworkTest();
            Click("multiplayer");
            var id=ui.View.Item("id").GetComponent<TMP_InputField>();
            id.text="1";Click("join");LabelIs("error","Enter a valid Steam lobby ID.");
            Click("create");
            float until=Time.realtimeSinceStartup+35;
            while(ui.Current!=Page.Lobby && Time.realtimeSinceStartup<until) yield return null;
            PageIs(Page.Lobby);Assert.IsTrue(ui.network.Lobby.IsOwner);
            Assert.IsTrue(ui.View.Item("invite").GetComponent<Button>().IsInteractable());
            Assert.IsFalse(ui.View.Item("startMatch").GetComponent<Button>().IsInteractable());
            Click("invite");
            if (ui.network.Lobby.LastError.Contains("Overlay"))
                LabelIs("lobbyNotice","Enable Steam Overlay and launch through Steam.");
            string oldClipboard=GUIUtility.systemCopyBuffer;
            try { Click("copy");Assert.AreEqual(ui.network.Lobby.LobbyId.ToString(),GUIUtility.systemCopyBuffer); }
            finally { GUIUtility.systemCopyBuffer=oldClipboard; }
            yield return new WaitUntil(()=>ui.room.View.Lobby!=0);
            Click("ready"); yield return new WaitUntil(()=>ui.room.LocalReady);
            Assert.IsFalse(ui.room.CanStart);
            ui.room.Submit(0,true);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.AreEqual(BattleCards.Starters,ui.room.View.BlueCards);
            Assert.IsTrue(ui.room.LocalReady);
            ui.room.Submit(1,true);
            yield return new WaitUntil(()=>ui.room.View.BlueCards == 1);
            Assert.IsFalse(ui.room.LocalReady);
            ui.room.Submit(BattleCards.Starters,false);
            yield return new WaitUntil(()=>ui.room.View.BlueCards == BattleCards.Starters);
            Click("ready"); yield return new WaitUntil(()=>ui.room.LocalReady);
            ui.room.StartMatch(); ui.room.StartMatch(); Assert.IsFalse(ui.launch.Busy);
            ui.Back(); yield return new WaitUntil(()=>!ui.room.LocalReady);
            Click("hostMap"); PageIs(Page.Map); Click("continue"); PageIs(Page.Lobby);
            Click("back");
            PageIs(Page.Multiplayer);Assert.IsFalse(ui.network.Lobby.InLobby);
        }
    }
}

#endif
