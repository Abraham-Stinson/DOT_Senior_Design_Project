using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UI;
using PirateGame.Networking;
using PirateGame.Gameplay;

namespace PirateGame.UI
{
    public sealed class ScreenRouter : MonoBehaviour
    {
        public BattleLaunchService launch;
        public BattleRoom room;
        public ScreenView[] screens;
        public PreviewCatalog catalog;
        public ButtonTheme theme;
        public OnlineSessionCoordinator network;
        public Page Current { get; private set; }
        public ScreenView View => screens[(int)Current];
        public PreviewMode Mode { get; private set; }
        public bool QuitOpen { get; private set; }
        public bool SecondJoined { get; private set; }
        public int SelectedLevel { get; private set; } = 1;
        private readonly CampaignPreviewProgress progress = new();
        public int UnlockedLevel => progress.AccessibleLevel;
        private BattlePreviewPresenter battlePreview;
        public bool MapVisible => peeking || held;
        public bool ReadyPreview { get; private set; }
        private bool resultContinue, showReward, peeking, held, titlePressed, focusedField, previouslyFocused, stagedFullscreen;
        private int difficulty, dialogue, shopSlot, tab, switchedFrame;
        private Page settingsBack, pauseBack;
        private ulong observedLobby;
        private float refreshAt;
        private Vector2 markerStart, speechStart, captionStart;
        private IDisposable anyButton;
        private LoadoutPresenter loadouts;
        private LobbyPresenter online;

        void Awake()
        {
            online = new LobbyPresenter(network,room);
            launch.Returned += BattleClosed;
            launch.MatchFinished += ShowMatchResult;
            room.Changed += RoomChanged;
            loadouts = new LoadoutPresenter(catalog);
            battlePreview = new BattlePreviewPresenter(catalog, loadouts);
            foreach (var screen in screens)
                if (screen.battleHud) screen.battleHud.Requested += HandleHudIntent;
            markerStart = Rect(Page.Campaign,"marker").anchoredPosition;
            speechStart = Rect(Page.Dialogue,"speech").anchoredPosition;
            captionStart = Rect(Page.Dialogue,"caption").anchoredPosition;
            Go(Page.Title);
        }
        ulong configuredLobby;
        void RoomChanged()
        {
            if (configuredLobby != room.View.Lobby)
            {
                configuredLobby = room.View.Lobby;
                if (configuredLobby != 0) room.Submit(Hand(0), false);
            }
            bool readyChanged = ReadyPreview != room.LocalReady;
            ReadyPreview = room.LocalReady;
            if (Current == Page.Lobby && !launch.Busy)
            {
                Refresh();
                if (readyChanged) Focus(ReadyPreview ? "edit" : "ready");
            }
        }
        ushort Hand(int player, bool offline = false)
        {
            ushort packed = 0;
            for (int i = 0; i < BattleCards.SlotCount; i++)
                packed |= BattleCards.EncodeSlot(loadouts.Equipped(player,i),i,offline);
            return packed;
        }
        void LaunchField()
        {
            var mode = Mode == PreviewMode.Campaign ? BattleMode.Campaign :
                Mode == PreviewMode.AI ? BattleMode.BattleVsAI : BattleMode.LocalPvP;
            launch.LaunchOffline(new BattleLaunchContext(mode,mode == BattleMode.Campaign ? SelectedLevel : 0,
                difficulty,Hand(0,true),Hand(1,true),campaignVictory:progress.LastVictory));
        }
        void BattleClosed()
        {
            observedLobby = 0; ReadyPreview = false;
            if (resultContinue)
            {
                resultContinue = false;
                ReturnToMode();
                return;
            }
            Go(Mode == PreviewMode.Online ? Page.Multiplayer : Page.MainMenu);
        }
        void ShowMatchResult(BattleMatchResult result)
        {
            Mode = result.Mode switch
            {
                BattleMode.Campaign => PreviewMode.Campaign,
                BattleMode.BattleVsAI => PreviewMode.AI,
                _ => PreviewMode.Local
            };
            if (result.CampaignLevel > 0) SelectedLevel = result.CampaignLevel;
            showReward = progress.RecordResult(result) && result.CampaignLevel == 2;
            Go(result.Winner == MatchWinner.Draw || result.Won || result.Mode == BattleMode.LocalPvP
                ? Page.Victory : Page.Defeat);
        }
        bool ViewingResult => launch.Result.HasValue && (Current == Page.Victory || Current == Page.Defeat);
        void OnDestroy()
        {
            launch.Returned -= BattleClosed;
            launch.MatchFinished -= ShowMatchResult;
            room.Changed -= RoomChanged;
            foreach (var screen in screens)
                if (screen && screen.battleHud) screen.battleHud.Requested -= HandleHudIntent;
        }
        void HandleHudIntent(HudIntent intent, int slot)
        {
            switch (intent)
            {
                case HudIntent.Interact: Execute(Command.Interact); break;
                case HudIntent.SelectCard: Execute(Command.Pick, slot); Focus("buy"); break;
                case HudIntent.Buy: Execute(Command.Buy); break;
                case HudIntent.LeaveShop: Execute(Command.CloseShop); break;
                case HudIntent.Pause: Execute(Command.Pause); break;
            }
        }
        void OnEnable() => anyButton = InputSystem.onAnyButtonPress.Call(_ => { if (Current == Page.Title) titlePressed = true; });
        void OnDisable() { anyButton?.Dispose(); titlePressed = false; }
        static bool Prep(Page p) => p == Page.Local || p == Page.AI || p == Page.Mission || p == Page.Lobby;
        RectTransform Rect(Page page, string key) => screens[(int)page].Item(key).GetComponent<RectTransform>();
        void Focus(string key)
        {
            var item = View.Item(key);
            if (item && item.activeInHierarchy && item.TryGetComponent<Selectable>(out var selectable) && selectable.IsInteractable())
            {
                selectable.Select();
                return;
            }
            foreach (var candidate in View.GetComponentsInChildren<Selectable>())
                if (candidate.IsInteractable()) { candidate.Select(); return; }
        }
        void Go(Page page)
        {
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            Current = page;
            switchedFrame = Time.frameCount;
            held = peeking = false;
            foreach (var screen in screens) screen.gameObject.SetActive(screen.page == page);
            Refresh();
            var first = page switch
            {
                Page.MainMenu => "campaign", Page.Campaign or Page.Mission or Page.AI => "fight",
                Page.Skirmish => "local", Page.Map or Page.Victory or Page.Defeat => "continue", Page.Lobby => ReadyPreview ? "edit" : "ready",
                Page.Local => SecondJoined ? "localFight" : "joinSecond", Page.Multiplayer => network.Steam.IsReady ? "create" : "retry",
                Page.Dialogue => "advance", Page.Hud => "interact", Page.Shop => "shopslot0", Page.Pause => "resume",
                Page.Settings => "tab0", Page.Credits => "back", _ => "start"
            };
            Focus(first);
        }
        void Start()
        {
            if (Current == Page.Title && EventSystem.current && !EventSystem.current.currentSelectedGameObject) Focus("start");
        }
        void Update()
        {
            if (launch.Busy) return;
            var field = screens[(int)Page.Multiplayer].Item("id").GetComponent<TMP_InputField>();
            // TMP can consume Escape before our Update. Keep the focus from the previous frame as well.
            bool editing = Current == Page.Multiplayer && field.isFocused;
            focusedField = editing || previouslyFocused;
            previouslyFocused = editing;
            ulong id = online.LobbyId;
            if (id != observedLobby && Current != Page.Title)
            {
                bool lost = observedLobby != 0 && id == 0;
                observedLobby = id;
                if (id != 0) { QuitOpen = false; Mode = PreviewMode.Online; ReadyPreview = false; Go(Page.Lobby); }
                else if (lost && Mode == PreviewMode.Online)
                { ReadyPreview = false; online.Lost(); Go(Page.Multiplayer); }
            }
            if ((Current == Page.Lobby || Current == Page.Multiplayer) && Time.unscaledTime >= refreshAt)
            {
                refreshAt = Time.unscaledTime + .2f;
                online.Render(View);
                var selected = EventSystem.current?.currentSelectedGameObject;
                if (!selected || !selected.activeInHierarchy ||
                    selected.TryGetComponent<Selectable>(out var control) && !control.IsInteractable())
                    Focus(Current == Page.Lobby ? "copy" : network.Steam.IsReady ? "create" : "retry");
            }
        }
        void LateUpdate()
        {
            if (launch.Busy && !ViewingResult) return;
            if (Current == Page.Title && titlePressed) { titlePressed = false; Execute(Command.Start); return; }
            if (switchedFrame == Time.frameCount || focusedField) return;
            var k = Keyboard.current; var pad = Gamepad.current;
            if (k?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true) { Back(); return; }
            if (Prep(Current))
            {
                bool down = k?.zKey.isPressed == true;
                if (held != down) { held = down; SetPanelsVisible(); Focus("peek"); }
            }
            if (Current == Page.Campaign && k != null)
            {
                if (k.leftArrowKey.wasPressedThisFrame) SelectLevel(SelectedLevel-1);
                if (k.rightArrowKey.wasPressedThisFrame) SelectLevel(SelectedLevel+1);
            }
            if (Current == Page.Shop && k?.xKey.wasPressedThisFrame == true) { Go(Page.Hud); return; }
            if (k?.spaceKey.wasPressedThisFrame != true) return;
            var selected = EventSystem.current?.currentSelectedGameObject;
            if (selected && selected.activeInHierarchy && selected.transform.IsChildOf(View.transform))
                ExecuteEvents.Execute(selected, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
        }
        public void Inspect(Command command, int arg)
        {
            if (!Prep(Current) || ReadyPreview && Current == Page.Lobby) return;
            int player = arg / 10;
            if (command != Command.Slot && command != Command.Choice) return;
            loadouts.Inspect(player, command == Command.Slot ? loadouts.Equipped(player,arg%10) : arg%10);
            loadouts.Render(View,player,progress.LastVictory,true);
        }

        public void Execute(Command command, int arg = 0)
        {
            if (launch.Busy)
            {
                if (!ViewingResult) return;
                if (command == Command.Replay) launch.Replay();
                else if (command == Command.MainMenu || command == Command.ContinueResult)
                {
                    resultContinue = command == Command.ContinueResult;
                    launch.Leave();
                }
                return;
            }
            if (QuitOpen && command != Command.CancelQuit && command != Command.ConfirmQuit && command != Command.Back) return;
            switch (command)
            {
                case Command.Start: if (Current == Page.Title) Go(Page.MainMenu); break;
                case Command.Campaign: Mode = PreviewMode.Campaign; Go(Page.Campaign); break;
                case Command.Skirmish: Go(Page.Skirmish); break;
                case Command.Multiplayer: Go(online.LobbyId == 0 ? Page.Multiplayer : Page.Lobby); break;
                case Command.Credits: Go(Page.Credits); break;
                case Command.Quit: QuitOpen = true; Refresh(); Focus("cancel"); break;
                case Command.CancelQuit: QuitOpen = false; Refresh(); Focus("quit"); break;
                case Command.ConfirmQuit:
                    if (!QuitOpen) return;
                    network.ShutdownSession(); Application.Quit();
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#endif
                    break;
                case Command.Back: Back(); break;
                case Command.Node: if (Current == Page.Campaign) SelectLevel(arg+1); break;
                case Command.Prepare: Go(Page.Mission); break;
                case Command.Local: Mode = PreviewMode.Local; SecondJoined = false; Go(Page.Map); break;
                case Command.AI: Mode = PreviewMode.AI; Go(Page.Map); break;
                case Command.ContinueMap: if (Mode == PreviewMode.Online) room.SelectMap(BattleLaunchContext.DefaultMap); Go(Mode == PreviewMode.Online ? Page.Lobby : Mode == PreviewMode.AI ? Page.AI : Page.Local); break;
                case Command.JoinSecond: SecondJoined = true; Refresh(); Focus("localFight"); break;
                case Command.Difficulty: difficulty = (difficulty+1)%3; Refresh(); break;
                case Command.Fight: if (Mode != PreviewMode.Online && (Mode != PreviewMode.Local || SecondJoined)) BeginPreview(); break;
                case Command.Peek: peeking = !peeking; SetPanelsVisible(); Focus("peek"); break;
                case Command.Slot: loadouts.Slot(arg/10,arg%10); if (Current == Page.Lobby) room.Submit(Hand(0),false); Refresh(); break;
                case Command.Choice:
                    int player = arg / 10;
                    if (loadouts.Choice(player, arg % 10, progress.LastVictory, out int slot))
                    {
                        Refresh();
                        if (Current == Page.Lobby) room.Submit(Hand(0),false);
                        Focus("p" + player + "slot" + slot);
                    }
                    break;
                case Command.Create: online.Create(); Refresh(); break;
                case Command.Join: online.Join(View.Item("id").GetComponent<TMP_InputField>().text); Refresh(); break;
                case Command.LeaveLobby: ExitLobby(); break;
                case Command.Copy: online.Copy(); Refresh(); break;
                case Command.Invite: online.Invite(); Refresh(); break;
                case Command.RetrySteam: online.Retry(); Refresh(); break;
                case Command.HostMap: if (online.Host) Go(Page.Map); break;
                case Command.Ready: room.Submit(Hand(0),true); break;
                case Command.Edit: room.Submit(Hand(0),false); break;
                case Command.Advance:
                    if (++dialogue >= catalog.dialogue.Length) LaunchField();
                    else { Refresh(); Focus("advance"); }
                    break;
                case Command.Interact: shopSlot=0; Go(Page.Shop); break;
                case Command.Pick: shopSlot=arg; Refresh(); break;
                case Command.Buy: View.Label("shopNotice",loadouts.Equipped(0,shopSlot)<0 ? "Empty slot" : "Purchase preview only • no gold spent"); break;
                case Command.CloseShop: Go(Page.Hud); break;
                case Command.Pause: pauseBack=Current; Go(Page.Pause); break;
                case Command.Resume: Go(pauseBack); break;
                case Command.LeaveMatch: case Command.ContinueResult: ReturnToMode(); break;
                case Command.StartMatch: if (Current == Page.Lobby) room.StartMatch(); break;
                case Command.OnlinePreview:
                    // The old preview is available as a prefab in the Editor.
                    break;
                case Command.MainMenu:
                    if (online.LobbyId != 0) { observedLobby = 0; online.Leave(); }
                    ReadyPreview = false;
                    Go(Page.MainMenu); break;
                case Command.Settings:
                    settingsBack=Current; tab=0; stagedFullscreen=Screen.fullScreen;
                    screens[(int)Page.Settings].Item("master").GetComponent<Slider>().SetValueWithoutNotify(AudioListener.volume);
                    Go(Page.Settings); break;
                case Command.Tab: tab=arg; Refresh(); Focus("tab" + arg); break;
                case Command.Fullscreen: stagedFullscreen=!stagedFullscreen; Refresh(); break;
                case Command.ResetSettings:
                    if (tab == 0) View.Item("master").GetComponent<Slider>().value=1;
                    if (tab == 1) stagedFullscreen=false;
                    Refresh(); View.Label("settingsNotice", "Default value selected"); break;
                case Command.ApplySettings:
                    if (tab==0) AudioListener.volume=View.Item("master").GetComponent<Slider>().value;
                    if (tab==1 && !Application.isEditor) Screen.fullScreen=stagedFullscreen;
                    View.Label("settingsNotice", tab == 0 ? "Master volume applied" : "Display mode applied");
                    break;
            }
        }
        void ExitLobby()
        {
            observedLobby = 0;
            ReadyPreview = false;
            online.Leave();
            Go(Page.Multiplayer);
        }
        void SetPanelsVisible()
        {
            View.Show("panels", !MapVisible);
            if (Current == Page.Lobby) View.Show("onlinePreview", false);
        }
        void SelectLevel(int value)
        {
            if (value < 1 || value > UnlockedLevel) { Focus("fight"); return; }
            SelectedLevel=value; Refresh(); Focus("fight");
        }
        void BeginPreview()
        {
            dialogue = 0;
            if (Mode == PreviewMode.Campaign)
            {
                if (SelectedLevel == 1) Go(Page.Dialogue);
            }
            else LaunchField();
        }
        void ReturnToMode()
        {
            if (Mode == PreviewMode.Online) Go(online.LobbyId != 0 ? Page.Lobby : Page.Multiplayer);
            else Go(Mode == PreviewMode.Campaign ? Page.Campaign : Page.Skirmish);
        }
        public void Back()
        {
            if (launch.Busy)
            {
                if (ViewingResult) launch.Leave();
                return;
            }
            if (QuitOpen) { Execute(Command.CancelQuit); return; }
            if (MapVisible) { peeking=held=false; SetPanelsVisible(); Focus("peek"); return; }
            switch (Current)
            {
                case Page.MainMenu: Go(Page.Title); break;
                case Page.Campaign: case Page.Skirmish: case Page.Credits: Go(Page.MainMenu); break;
                case Page.Multiplayer: online.Leave(); Go(Page.MainMenu); break;
                case Page.Map: Go(Mode == PreviewMode.Online ? Page.Lobby : Page.Skirmish); break;
                case Page.Local: case Page.AI: Go(Page.Map); break;
                case Page.Mission: Go(Page.Campaign); break;
                case Page.Lobby:
                    if (ReadyPreview) { Execute(Command.Edit); break; }
                    ExitLobby(); break;
                case Page.Dialogue: Go(Page.Mission); break;
                case Page.Hud: Execute(Command.Pause); break;
                case Page.Shop: Go(Page.Hud); break;
                case Page.Pause: Go(pauseBack); break;
                case Page.Settings: Go(settingsBack); break;
                case Page.Victory: case Page.Defeat: ReturnToMode(); break;
            }
        }

        void Refresh()
        {
            var v=View;
            if (Prep(Current))
            {
                v.Show("panels",!MapVisible);
                loadouts.Render(v,0,progress.LastVictory,Current != Page.Lobby || !ReadyPreview);
                if (Current == Page.Local)
                {
                    v.Show("right",!SecondJoined); v.Show("p1panel",SecondJoined); v.Show("localFight",SecondJoined);
                    if (SecondJoined) loadouts.Render(v,1,progress.LastVictory,true);
                }
            }
            switch (Current)
            {
                case Page.MainMenu:
                    var menu = v.Item("menu").GetComponent<CanvasGroup>();
                    menu.interactable = menu.blocksRaycasts = !QuitOpen;
                    v.Show("quitModal",QuitOpen); break;
                case Page.Campaign:
                    for (int i=0;i<10;i++) v.Enable("node"+i,i<UnlockedLevel);
                    Rect(Current,"marker").anchoredPosition=markerStart+Rect(Current,"node"+(SelectedLevel-1)).anchoredPosition-Rect(Current,"node0").anchoredPosition;
                    int stars = progress.Stars;
                    v.Label("stars",$"{stars} / {catalog.plannedStars}");
                    Rect(Current,"progress").SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,Mathf.Max(4,912f*stars/catalog.plannedStars));
                    PaintRating(v.Item("rating"), progress.StarsFor(SelectedLevel));
                    for (int i = 0; i < 10; i++)
                    {
                        var node = v.Item("node" + i);
                        bool selected = SelectedLevel == i + 1;
                        node.GetComponentInChildren<WireframeShape>().color = selected ? theme.activeFace : theme.inactiveFace;
                        node.GetComponentInChildren<TMP_Text>().color = selected ? theme.activeText : theme.inactiveText;
                    }
                    goto case Page.Mission;
                case Page.Mission:
                    v.Enable("fight",SelectedLevel == 1);
                    var stage = catalog.stages[SelectedLevel - 1];
                    v.Label("level", "LEVEL " + SelectedLevel);
                    v.Label("levelName", stage.title);
                    v.Label("stagePreview", stage.previewCaption);
                    for (int i = 0; i < stage.objectives.Length; i++) v.Label("goal" + i, stage.objectives[i]);
                    break;
                case Page.AI: v.Label("difficulty","AI — "+new[]{"EASY","NORMAL","HARD"}[difficulty]); break;
                case Page.Lobby:
                    v.Show("onlinePreview", false);
                    v.Item("confirmed").GetComponent<ButtonFeedback>().SetConfirmed(ReadyPreview);
                    v.Show("readyModal",ReadyPreview); v.Show("ready",!ReadyPreview);
                    
                    goto case Page.Multiplayer;
                case Page.Multiplayer: online.Render(v); break;
                case Page.Map: v.Show("hostPreview",Mode == PreviewMode.Online); break;
                case Page.Dialogue:
                    v.Label("line",catalog.dialogue[dialogue]);
                    Rect(Current,"speech").anchoredPosition=speechStart+new Vector2(dialogue%2==0?0:-307,0)*2;
                    v.Label("speaker",dialogue%2==0?"PIRATE CAPTAIN":"PRINCE");
                    var caption=Rect(Current,"caption");
                    caption.anchoredPosition = captionStart + (dialogue%2==0 ? Vector2.zero : Vector2.left*556);
                    v.Show("captainName",dialogue%2!=0);
                    break;
                case Page.Shop: case Page.Hud:
                    v.Show("previewResults", false);
                    battlePreview.Display(v.battleHud, Current == Page.Shop, shopSlot, Mode == PreviewMode.Campaign ? SelectedLevel : 0);
                    v.Label("shopNotice","SHIP INTERACTION PREVIEW");
                    break;
                case Page.Pause:
                    v.Label("pauseNote", Mode == PreviewMode.Online ? "Online session continues • local menu" : "Offline preview paused");
                    v.Label("leaveCaption", Mode == PreviewMode.Online ? "RETURN TO LOBBY" : "LEAVE MATCH");
                    break;
                case Page.Victory: case Page.Defeat:
                    if (!launch.Result.HasValue) break;
                    var result = launch.Result.Value;
                    v.Label("resultTitle", result.Winner == MatchWinner.Draw ? "DRAW" :
                        result.Mode == BattleMode.LocalPvP ? (result.Winner == MatchWinner.Blue ? "BLUE VICTORY" : "RED VICTORY") :
                        result.Won ? "VICTORY" : "DEFEAT");
                    v.Label("resultBanner", "MATCH RESULT");
                    v.Label("resultLevel", result.CampaignLevel > 0 ?
                        $"LEVEL {result.CampaignLevel} — {catalog.stages[result.CampaignLevel-1].title}" :
                        result.Mode == BattleMode.LocalPvP ? "LOCAL PVP" : "SKIRMISH");
                    v.Show("stars", Mode == PreviewMode.Campaign && result.Won && result.CampaignRewardEligible);
                    v.Show("reward", showReward);
                    v.Show("replay", result.Mode != BattleMode.OnlinePvP);
                    v.Label("replayCaption", result.Mode == BattleMode.Campaign ? "RETRY" : "REPLAY");
                    v.Label("destination", "CONTINUE");
                    break;
                case Page.Settings:
                    v.Show("audio",tab==0); v.Show("display",tab==1); v.Show("controls",tab==2);
                    v.Enable("reset",tab!=2); v.Enable("apply",tab==0 || tab==1 && !Application.isEditor);
                    v.Label("settingsNotice", tab == 1 && Application.isEditor ? "Apply display changes in the Windows player" : "");
                    for (int i=0;i<3;i++)
                    {
                        v.Item("tabFace"+i).GetComponent<Image>().color=i==tab ? theme.activeFace : theme.inactiveFace;
                        v.Item("tabText"+i).GetComponent<TMP_Text>().color=i==tab ? theme.activeText : theme.inactiveText;
                    }
                    v.Label("mode",stagedFullscreen?"Fullscreen":"Windowed"); break;
            }
        }
        static void PaintRating(GameObject row,int count)
        {
            int i=0;
            foreach (var star in row.GetComponentsInChildren<WireframeShape>()) star.color=i++<count ? Color.gray : Color.clear;
        }
    }
}
