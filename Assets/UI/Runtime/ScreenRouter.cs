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
        [SerializeField] private bool showTitleOnBoot;
        [SerializeField] private bool multiplayerAvailable;
        [SerializeField] private CampaignIntroduction campaignIntroductionPrefab;
        [SerializeField] private LevelObjectiveOverlay levelObjectivePrefab;
        [SerializeField] private GameObject campaignPausePrefab, confirmationDialogPrefab;
        [SerializeField] private BattleResultOverlay battleResultPrefab;
        [SerializeField] private TutorialHUD tutorialHudPrefab;
        [SerializeField] private TutorialReplayChoice tutorialChoicePrefab;
        [SerializeField] private TextAsset tutorialDefinition;
        [SerializeField] private BattlePreparationView.Artwork preparationArtwork;
        private string skirmishMap;
        private SkirmishMapSelection skirmishSelection;
        private ScreenView skirmishMapView;
        private string skirmishFocus = "local";
        public string SkirmishMap => skirmishMap;
        readonly BattlePreparationView[] preparations = new BattlePreparationView[2];
        BattlePreparationView Preparation => preparations[Current == Page.Local ? 0 : 1];
        bool SkirmishPrep => Current is Page.Local or Page.AI;
        bool presentedSharedKeyboard;
        readonly BattlePreparationView.ReadyPhase[] preparationPhase = new BattlePreparationView.ReadyPhase[2];
        readonly bool[] readyFocus = new bool[2], confirmationArmed = new bool[2];
        float fightAt;
        const float FightPresentationSeconds = .65f;
        public Page Current { get; private set; }
        public ScreenView View => Current == Page.Map && Mode != PreviewMode.Online ? skirmishMapView : screens[(int)Current];
        public PreviewMode Mode { get; private set; }
        public bool QuitOpen { get; private set; }
        private CampaignOpeningStory openingStory;
        private CampaignOpeningCinematic openingCinematic;
        private MenuKitButton replayIntroButton;
        private bool replayIntroFocus, openingFromReplay;
        public bool SecondJoined => localDevices.Device(1) != null;
        LocalPvpDevices localDevices = new();
        bool localDevicesChanged;
        int readingLocalArmy = -1;
        public int SelectedLevel { get; private set; } = 1;
        private CampaignPreviewProgress progress;
        public int UnlockedLevel => progress.AccessibleLevel;
        private BattlePreviewPresenter battlePreview;
        public bool MapVisible => peeking || held;
        public bool ReadyPreview { get; private set; }
        private bool resultContinue, resultMainMenu, peeking, held, titlePressed, focusedField, previouslyFocused;
        private int difficulty, dialogue, shopSlot, switchedFrame;
        private Page settingsBack, pauseBack;
        private SettingsMenuView settings;
        private ulong observedLobby;
        private float refreshAt;
        private Vector2 speechStart, captionStart;
        private IDisposable anyButton;
        private bool previousCursorVisibility;
        private string mainFocus = "campaign";
        private LoadoutPresenter loadouts;
        private LobbyPresenter online;
        private CampaignIntroduction introduction;
        private LevelObjectiveOverlay objective;
        private CampaignPauseMenu campaignPause;
        private CampaignTutorialSession tutorial;
        private CampaignTutorialDefinition tutorialData;
        private TutorialReplayChoice tutorialChoice;
        private bool playTutorial;
        private BattleResultOverlay battleResult;
        private CampaignCardReward cardReward;
        private BattleMatchResult pendingRewardResult;
        private CampaignDialogueLine[] victoryDialogue;
        private bool victoryCliffhanger, victoryCardReward;
        public BattleResultOverlay CampaignResult => Mode == PreviewMode.Campaign ? battleResult : null;
        public BattleResultOverlay SkirmishResult => Mode is PreviewMode.Local or PreviewMode.AI ? battleResult : null;
        readonly bool[] armyReady = new bool[2], editingArmy = new bool[2];
        readonly int[] armyCursor = { 5, 5 };
        readonly System.Collections.Generic.Dictionary<GameObject, TMP_Text> armyConfirmations = new();
        readonly System.Collections.Generic.Dictionary<GameObject, TMP_Text> armyReadyKeys = new();
        readonly System.Collections.Generic.Dictionary<GameObject, TMP_Text> armyBackKeys = new();
        TMP_Text enemyArmy;
        bool OfflinePrep => Current is Page.Local or Page.AI or Page.Mission;
        int CardAccess => (OfflinePrep || Current == Page.Dialogue && Mode == PreviewMode.Campaign) && BattleCards.EditorUnlockEnabled
            ? Mathf.Max(2, progress.LastVictory) : progress.LastVictory;
        int presentedAccess;

        void Awake()
        {
            progress = CampaignPreviewProgress.LoadPlayerProgress();
            openingStory = Resources.Load<CampaignOpeningStory>("CampaignOpeningV2");
            skirmishSelection = screens[(int)Page.Map].GetComponentInChildren<SkirmishMapSelection>(true);
            skirmishMapView = skirmishSelection.GetComponent<ScreenView>();
            var look = GameplayPresentationTheme.Shared;
            if (look)
                foreach (var screen in screens)
                    if (screen.page is Page.Mission or Page.Lobby or Page.Victory or Page.Defeat or Page.Pause)
                        look.StyleMenu(screen.transform);
            network.enabled = multiplayerAvailable;
            online = new LobbyPresenter(network,room);
            launch.Returned += BattleClosed;
            launch.MatchFinished += ShowMatchResult;
            room.Changed += RoomChanged;
            loadouts = new LoadoutPresenter(catalog);
            battlePreview = new BattlePreviewPresenter(catalog, loadouts);
            foreach (var screen in screens)
                if (screen.battleHud) screen.battleHud.Requested += HandleHudIntent;
            speechStart = Rect(Page.Dialogue,"speech").anchoredPosition;
            captionStart = Rect(Page.Dialogue,"caption").anchoredPosition;
            Go(showTitleOnBoot ? Page.Title : Page.MainMenu);
        }
        ulong configuredLobby;
        void RoomChanged()
        {
            if (configuredLobby != room.View.Lobby)
            {
                configuredLobby = room.View.Lobby;
                if (configuredLobby != 0) room.Submit(Hand(0), false, progress.LastVictory);
            }
            bool readyChanged = ReadyPreview != room.LocalReady;
            ReadyPreview = room.LocalReady;
            if (Current == Page.Lobby && !launch.Busy)
            {
                Refresh();
                if (readyChanged) Focus(ReadyPreview ? "edit" : "ready");
            }
        }
        ushort Hand(int player)
        {
            ushort packed = 0;
            for (int i = 0; i < BattleCards.SlotCount; i++)
            {
                int card = loadouts.Equipped(player,i);
                if (loadouts.IsAvailable(card,CardAccess))
                    packed |= BattleCards.EncodeSlot(card,i,true);
            }
            return packed;
        }
        void LaunchField()
        {
            var mode = Mode == PreviewMode.Campaign ? BattleMode.Campaign :
                Mode == PreviewMode.AI ? BattleMode.BattleVsAI : BattleMode.LocalPvP;
            if (mode == BattleMode.LocalPvP && !localDevices.Complete) return;
            bool skirmish = mode is BattleMode.LocalPvP or BattleMode.BattleVsAI;
            if (skirmish && (!campaignIntroductionPrefab || !campaignIntroductionPrefab.VersusReady))
            {
                Debug.LogError("Skirmish Versus is missing the Battle Introduction prefab or its name labels.");
                return;
            }
            if (EventSystem.current) EventSystem.current.sendNavigationEvents = true;
            launch.LaunchOffline(new BattleLaunchContext(mode,mode == BattleMode.Campaign ? SelectedLevel : 0,
                difficulty,Hand(0),Hand(1),mapId:mode == BattleMode.Campaign ? BattleLaunchContext.CampaignScene(SelectedLevel) :
                    skirmishMap,campaignVictory:progress.LastVictory,
                campaignChallenges: mode == BattleMode.Campaign ? ChallengeRules(SelectedLevel) : null,
                localDevices: mode == BattleMode.LocalPvP ? localDevices : null),
                playSkirmishIntroduction: skirmish);
        }
        void BattleClosed()
        {
            campaignPause?.Dispose();
            campaignPause = null;
            ClearTutorial();
            ClearCampaignIntroduction();
            ClearLevelObjective();
            ClearBattleResult();
            observedLobby = 0; ReadyPreview = false;
            if (!string.IsNullOrEmpty(launch.OnlineExitNotice)) online.Lost(launch.OnlineExitNotice);
            if (resultMainMenu)
            {
                resultMainMenu = false;
                Go(Page.MainMenu);
                return;
            }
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
            ClearTutorial();
            Mode = result.Mode switch
            {
                BattleMode.Campaign => PreviewMode.Campaign,
                BattleMode.BattleVsAI => PreviewMode.AI,
                BattleMode.OnlinePvP => PreviewMode.Online,
                _ => PreviewMode.Local
            };
            if (result.CampaignLevel > 0) SelectedLevel = result.CampaignLevel;
            bool showReward = result.Mode == BattleMode.Campaign &&
                progress.RecordResult(result, ChallengeRules(result.CampaignLevel)) && result.CampaignLevel == 2;
            var stage = result.Mode == BattleMode.Campaign && result.Won && result.CampaignLevel > 0 &&
                result.CampaignLevel <= catalog.stages.Length ? catalog.stages[result.CampaignLevel - 1] : null;
            if (stage?.victoryDialogue is { Length: > 0 } lines && campaignIntroductionPrefab && campaignIntroductionPrefab.Ready)
            {
                pendingRewardResult = result;
                victoryCardReward = showReward;
                victoryCliffhanger = stage.showCampaignCliffhanger;
                victoryDialogue = lines;
                campaignSubmitArmed = false;
                dialogue = 0;
                Go(Page.Dialogue, showPage: false);
                introduction = Instantiate(campaignIntroductionPrefab, GetComponentInParent<Canvas>().rootCanvas.transform, false);
                introduction.BeginVictoryDialogue(lines[0]);
                return;
            }
            PresentRewardOrResult(result, showReward);
        }

        void PresentRewardOrResult(BattleMatchResult result, bool showReward)
        {
            if (showReward && preparationArtwork?.card)
            {
                pendingRewardResult = result;
                Go(Page.Victory, showPage: false);
                EventSystem.current?.SetSelectedGameObject(null);
                cardReward = CampaignCardReward.Create(GetComponentInParent<Canvas>().rootCanvas.transform,
                    preparationArtwork, catalog, result.LocalTeam);
                return;
            }
            PresentMatchResult(result);
        }

        void UpdateVictoryDialogue()
        {
            var previous = introduction.CurrentPhase;
            introduction.Tick(Time.unscaledDeltaTime);
            var phase = introduction.CurrentPhase;
            if (phase == CampaignIntroduction.Phase.Complete)
            {
                ClearCampaignIntroduction();
                PresentRewardOrResult(pendingRewardResult, victoryCardReward);
                return;
            }
            var keyboard = Keyboard.current;
            if (ConfirmKeysReleased(keyboard)) campaignSubmitArmed = true;
            if (phase != CampaignIntroduction.Phase.Finale &&
                (phase != CampaignIntroduction.Phase.Dialogue || phase != previous)) return;

            if (phase == CampaignIntroduction.Phase.Dialogue &&
                (keyboard?.leftShiftKey.wasPressedThisFrame == true || keyboard?.rightShiftKey.wasPressedThisFrame == true))
            {
                EndVictoryDialogue(holdLastLine: false);
                return;
            }
            if (!campaignSubmitArmed || !ConfirmPressed(keyboard)) return;
            campaignSubmitArmed = false;
            if (phase == CampaignIntroduction.Phase.Finale)
            {
                ClearCampaignIntroduction();
                PresentRewardOrResult(pendingRewardResult, victoryCardReward);
            }
            else if (!introduction.LineIsComplete) introduction.RevealLine();
            else if (++dialogue < victoryDialogue.Length) introduction.ShowDialogue(victoryDialogue[dialogue]);
            else EndVictoryDialogue(holdLastLine: true);
        }

        void EndVictoryDialogue(bool holdLastLine)
        {
            campaignSubmitArmed = false;
            if (victoryCliffhanger) introduction.BeginCliffhanger(holdLastLine);
            else introduction.Close();
        }

        void PresentMatchResult(BattleMatchResult result)
        {
            var page = result.Winner == MatchWinner.Draw || result.Won || result.Mode == BattleMode.LocalPvP
                ? Page.Victory : Page.Defeat;
            bool campaignOverlay = result.Mode == BattleMode.Campaign && result.Winner != MatchWinner.Draw;
            bool skirmishOverlay = (result.Mode is BattleMode.LocalPvP or BattleMode.BattleVsAI) &&
                result.SkirmishMetrics.HasValue && BattleLaunchContext.IsCompetitiveScene(launch.Context.MapId);
            if (battleResultPrefab && (campaignOverlay || skirmishOverlay))
            {
                if (battleResult) return;
                campaignPause?.Dispose();
                campaignPause = null;
                Go(page, showPage: false);
                battleResult = Instantiate(battleResultPrefab, GetComponentInParent<Canvas>().rootCanvas.transform, false);
                battleResult.name = battleResultPrefab.name;
                if (campaignOverlay)
                    battleResult.Begin(result, ReplayCampaignResult, () => LeaveOfflineBattle(true), () => LeaveOfflineBattle(false));
                else
                    battleResult.BeginSkirmish(result, launch.Context, RematchSkirmishResult,
                        () => LeaveOfflineBattle(true), () => LeaveOfflineBattle(false));
                return;
            }
            Go(page);
        }

        bool ViewingResult => launch.Result.HasValue && Current is Page.Victory or Page.Defeat && View.gameObject.activeInHierarchy;
        void OnDestroy()
        {
            if (openingCinematic != null) Destroy(openingCinematic.Root);
            ClearSettings();
            ClearTutorial();
            ClearCampaignIntroduction();
            campaignPause?.Dispose();
            ClearBattleResult();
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
        void OnEnable()
        {
            previousCursorVisibility = Cursor.visible;
            Cursor.visible = false;
            InputSystem.onDeviceChange += LocalDeviceChanged;
            if (showTitleOnBoot)
                anyButton = InputSystem.onAnyButtonPress.Call(_ => { if (Current == Page.Title) titlePressed = true; });
        }
        void OnDisable()
        {
            Cursor.visible = previousCursorVisibility;
            anyButton?.Dispose();
            InputSystem.onDeviceChange -= LocalDeviceChanged;
            titlePressed = false;
        }
        static bool Prep(Page p) => p == Page.Local || p == Page.AI || p == Page.Mission || p == Page.Lobby;
        bool campaignSubmitArmed;
        bool UseMenuNavigation => Current is not (Page.Campaign or Page.Settings) && !OfflinePrep;
        RectTransform Rect(Page page, string key) => screens[(int)page].Item(key).GetComponent<RectTransform>();
        void Focus(string key)
        {
            if (!EventSystem.current || SkirmishPrep) return;
            var item = View.Item(key);
            if (item && item.activeInHierarchy && item.TryGetComponent<Selectable>(out var selectable) && selectable.IsInteractable())
            {
                selectable.Select();
                return;
            }
            foreach (var candidate in View.GetComponentsInChildren<Selectable>())
                if (candidate.IsInteractable()) { candidate.Select(); return; }
        }
        void Go(Page page, bool showPage = true)
        {
            if (!multiplayerAvailable && page is Page.Multiplayer or Page.Lobby) return;
            if (page != Page.Settings) ClearSettings();
            var selected = EventSystem.current?.currentSelectedGameObject;
            if (Current == Page.MainMenu && page != Page.MainMenu && selected && selected.GetComponent<MenuKitButton>())
                foreach (var entry in View.references)
                    if (entry.target == selected) { mainFocus = entry.key; break; }
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            Current = page;
            replayIntroFocus = false;
            var keyboard = Keyboard.current;
            campaignSubmitArmed = page == Page.Campaign && keyboard?.enterKey.isPressed != true && keyboard?.spaceKey.isPressed != true;
            if (EventSystem.current) EventSystem.current.sendNavigationEvents = showPage && UseMenuNavigation;
            if (OfflinePrep)
            {
                Array.Clear(armyReady, 0, armyReady.Length);
                Array.Clear(editingArmy, 0, editingArmy.Length);
                if (SkirmishPrep)
                {
                    armyCursor[0] = armyCursor[1] = 0;
                    ResetSkirmishReady(0);
                    ResetSkirmishReady(1);
                    readyFocus[0] = loadouts.CanConfirm(0,CardAccess);
                    readyFocus[1] = loadouts.CanConfirm(1,CardAccess);
                }
            }
            switchedFrame = Time.frameCount;
            held = peeking = false;
            foreach (var screen in screens) screen.gameObject.SetActive(showPage && screen.page == page);
            if (!showPage || page == Page.Settings) return;
            Refresh();
            Focus(DefaultFocus());
        }

        string DefaultFocus() => QuitOpen && Current == Page.MainMenu ? "cancel" : Current switch
            {
                Page.MainMenu => mainFocus, Page.Campaign => View.GetComponent<CampaignMapScreen>().CanFight ? "fight" : "back",
                Page.Mission or Page.AI => "fight",
                Page.Skirmish => skirmishFocus, Page.Map or Page.Victory or Page.Defeat => "continue", Page.Lobby => ReadyPreview ? "edit" : "ready",
                Page.Local => SecondJoined ? "localFight" : "joinSecond", Page.Multiplayer => network.Steam.IsReady ? "create" : "retry",
                Page.Dialogue => "advance", Page.Hud => "interact", Page.Shop => "shopslot0", Page.Pause => "resume",
                Page.Settings => "tab0", Page.Credits => "back", _ => "start"
            };
        void Start()
        {
            if (EventSystem.current && !EventSystem.current.currentSelectedGameObject) Focus(DefaultFocus());
        }
        void Update()
        {
            if (launch.Busy || openingCinematic != null) return;
            var field = screens[(int)Page.Multiplayer].Item("id").GetComponent<TMP_InputField>();
            // TMP can consume Escape before our Update. Keep the focus from the previous frame as well.
            bool editing = Current == Page.Multiplayer && field.isFocused;
            focusedField = editing || previouslyFocused;
            previouslyFocused = editing;
            if (EventSystem.current) EventSystem.current.sendNavigationEvents = UseMenuNavigation && !focusedField;
            ulong id = online.LobbyId;
            if (multiplayerAvailable && id != observedLobby && Current != Page.Title)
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
                online.Render(View,BattleCards.ReadyOnline(Hand(0),progress.LastVictory));
                var selected = EventSystem.current?.currentSelectedGameObject;
                if (!selected || !selected.activeInHierarchy ||
                    selected.TryGetComponent<Selectable>(out var control) && !control.IsInteractable())
                    Focus(Current == Page.Lobby ? "copy" : network.Steam.IsReady ? "create" : "retry");
            }
        }
        void LateUpdate()
        {
            if (openingCinematic != null)
            {
                TickOpeningCinematic(Time.unscaledDeltaTime);
                return;
            }
            if (!launch.IsActive) ClearTutorial();
            if (!launch.IsActive || launch.Result.HasValue || campaignPause is { IsBound: false })
            {
                campaignPause?.Dispose();
                campaignPause = null;
            }
            if (launch.IntroductionPending)
            {
                if (launch.Context.Mode == BattleMode.Campaign) UpdateCampaignIntroduction();
                else UpdateSkirmishIntroduction();
                return;
            }
            if (victoryDialogue != null)
            {
                UpdateVictoryDialogue();
                return;
            }
            if (cardReward)
            {
                if (cardReward.Tick(Time.unscaledDeltaTime, Keyboard.current))
                {
                    cardReward.gameObject.SetActive(false);
                    Destroy(cardReward.gameObject);
                    cardReward = null;
                    PresentMatchResult(pendingRewardResult);
                }
                return;
            }
            if (battleResult)
            {
                if (CampaignResult) battleResult.ReadKeyboard(Keyboard.current);
                else battleResult.ReadSkirmishInput();
                return;
            }
            if (launch.IsActive && !launch.Result.HasValue && launch.Context.Mode != BattleMode.OnlinePvP)
            {
                if (campaignPause == null && campaignPausePrefab && confirmationDialogPrefab &&
                    FindFirstObjectByType<BattleFieldHud>() is { Ready: true } hud && hud)
                {
                    bool campaign = launch.Context.Mode == BattleMode.Campaign;
                    campaignPause = new CampaignPauseMenu(hud, campaignPausePrefab, confirmationDialogPrefab,
                        OpenPausedSettings, campaign ? RestartPausedCampaign : RestartPausedSkirmish,
                        () => LeaveOfflineBattle(true), () => LeaveOfflineBattle(false), campaign ? null : launch.Context);
                }
                if (launch.Context.Mode == BattleMode.Campaign)
                {
                    campaignPause?.Tick(Keyboard.current);
                    tutorial?.Tick();
                }
                else
                {
                    campaignPause?.TickSkirmish(TickSettings);
                    return;
                }
            }
            if (settings != null) { TickSettings(SettingsMenuView.ReadKeyboard(Keyboard.current)); return; }
            if (launch.Busy && !ViewingResult && !InBattleSettings) return;
            if (Current == Page.Title && titlePressed) { titlePressed = false; Execute(Command.Start); return; }
            if (switchedFrame == Time.frameCount || focusedField) return;
            var k = Keyboard.current;
            if (k?.escapeKey.wasPressedThisFrame == true) { Back(); return; }
            if (Current == Page.Campaign) { ReadCampaignNavigation(k); return; }
            if (Current == Page.Map && Mode != PreviewMode.Online) skirmishSelection.ReadDirection(k);
            if (SkirmishPrep)
            {
                ReadSkirmishPreparation(k);
                return;
            }
            if (Prep(Current))
            {
                bool down = k?.zKey.isPressed == true;
                if (held != down) { held = down; SetPanelsVisible(); Focus("peek"); }
            }
            if (OfflinePrep && !MapVisible)
            {
                if (presentedAccess != CardAccess)
                {
                    Array.Clear(armyReady, 0, armyReady.Length);
                    Refresh();
                }
                foreach (var label in armyReadyKeys.Values)
                    if (label.isActiveAndEnabled) label.alpha = .79f + .21f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2 * GameplayPresentationTheme.Shared.readyPulseHz);
                ReadArmies(k);
                return;
            }
            if (Current == Page.Shop && k?.xKey.wasPressedThisFrame == true) { Go(Page.Hud); return; }
            var selected = EventSystem.current?.currentSelectedGameObject;
            if (!selected || !selected.activeInHierarchy || !selected.transform.IsChildOf(View.transform) ||
                selected.TryGetComponent<Selectable>(out var control) && !control.IsInteractable())
                Focus(DefaultFocus());
            if (!OfflinePrep || !MapVisible || k == null ||
                !(k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) return;
            if (selected && selected.activeInHierarchy && selected.transform.IsChildOf(View.transform))
                ExecuteEvents.Execute(selected, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
        }

        private bool InBattleSettings => Current == Page.Settings && campaignPause?.IsSettings == true;

        private void OpenSettings()
        {
            if (settings != null) return;
            settingsBack = Current;
            bool paused = campaignPause?.IsSettings == true;
            Sprite backdrop = null;
            Color? dim = null;
            if (paused) dim = campaignPausePrefab.transform.Find("BackgroundDimmer").GetComponent<Image>().color;
            else
                foreach (var image in screens[(int)Page.MainMenu].GetComponentsInChildren<Image>(true))
                    if (image.name == "Main Menu Background") { backdrop = image.sprite; break; }
            Go(Page.Settings);
            foreach (Transform legacy in View.transform) legacy.gameObject.SetActive(false);
            if (EventSystem.current) EventSystem.current.sendNavigationEvents = false;
            settings = new SettingsMenuView(View.transform,confirmationDialogPrefab,
                new SettingsState(SettingsStartup.Platform,SettingsStartup.Store),
                backdrop,dim,preparationArtwork.title,preparationArtwork.bold,preparationArtwork.extra,preparationArtwork.button,CloseSettings);
        }

        private void OpenPausedSettings()
        {
            launch.menuScreens.SetActive(true);
            OpenSettings();
        }

        private void TickSettings(SettingsMenuView.Input input) =>
            settings?.Tick(input,Time.realtimeSinceStartupAsDouble);

        private void ClearSettings()
        {
            settings?.Dispose();
            settings = null;
        }

        private void CloseSettings()
        {
            bool paused = InBattleSettings;
            ClearSettings();
            if (paused)
            {
                launch.menuScreens.SetActive(false);
                Current = settingsBack;
                campaignPause.ShowPause();
            }
            else Go(settingsBack);
        }

        private void RestartPausedCampaign()
        {
            ClearTutorial();
            dialogue = 0;
            campaignSubmitArmed = false;
            launch.RestartCampaign();
        }

        private void RestartPausedSkirmish()
        {
            if (!launch.RestartSkirmish()) campaignPause.ShowPause();
        }

        private void ReplayCampaignResult()
        {
            dialogue = 0;
            campaignSubmitArmed = false;
            ClearBattleResult();
            launch.Replay();
        }

        private bool RematchSkirmishResult()
        {
            if (!launch.RematchSkirmish()) return false;
            ClearBattleResult();
            return true;
        }

        private void ClearBattleResult()
        {
            if (cardReward)
            {
                cardReward.gameObject.SetActive(false);
                Destroy(cardReward.gameObject);
                cardReward = null;
            }
            if (!battleResult) return;
            battleResult.gameObject.SetActive(false);
            Destroy(battleResult.gameObject);
            battleResult = null;
        }

        private void LeaveOfflineBattle(bool returnToMode)
        {
            ClearTutorial();
            ClearBattleResult();
            resultContinue = returnToMode;
            resultMainMenu = !returnToMode;
            launch.Leave();
        }

        private void EnsureReplayIntroButton(ScreenView view)
        {
            if (replayIntroButton || !openingStory || !openingStory.Ready || !openingStory.replayButton) return;
            var overlay = view.transform.Find("ScreenOverlay");
            if (!overlay) return;
            replayIntroButton = Instantiate(openingStory.replayButton, overlay, false);
            replayIntroButton.name = "Replay Intro";
            replayIntroButton.SetEmphasized(false);
            var rect = (RectTransform)replayIntroButton.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(165, -110);
            rect.sizeDelta = new Vector2(246, 56);
            var label = replayIntroButton.GetComponentInChildren<TMP_Text>();
            label.text = "Replay Intro";
            label.fontSize = 26;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            replayIntroButton.onClick.AddListener(() => BeginOpeningCinematic(replay: true));

            var hint = CampaignOpeningCinematic.AddKeycap(rect, openingStory, "TAB", new(0, -15), new(54, 27), 18);
            hint.anchorMin = hint.anchorMax = new Vector2(.5f, 0);
        }

        private bool BeginOpeningCinematic(bool replay)
        {
            if (openingCinematic != null || !openingStory || !openingStory.Ready ||
                (replay && (Current != Page.Campaign || View.GetComponent<CampaignMapScreen>().IsEntering))) return false;
            openingFromReplay = replay;
            openingCinematic = new CampaignOpeningCinematic(GetComponentInParent<Canvas>().rootCanvas.transform, openingStory);
            if (EventSystem.current)
            {
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.sendNavigationEvents = false;
            }
            return true;
        }

        private void TickOpeningCinematic(float delta)
        {
            var keyboard = Keyboard.current;
            openingCinematic.Tick(delta, keyboard?.escapeKey.isPressed == true);
            if (openingCinematic.AtMenuTransition && !openingFromReplay)
            {
                CampaignOpeningCinematic.RecordSeen();
                Go(Page.Campaign);
            }
            if (!openingCinematic.Complete || !ConfirmKeysReleased(keyboard) ||
                keyboard?.escapeKey.isPressed == true || keyboard?.tabKey.isPressed == true ||
                keyboard?.wKey.isPressed == true || keyboard?.aKey.isPressed == true ||
                keyboard?.sKey.isPressed == true || keyboard?.dKey.isPressed == true ||
                keyboard?.upArrowKey.isPressed == true || keyboard?.leftArrowKey.isPressed == true ||
                keyboard?.downArrowKey.isPressed == true || keyboard?.rightArrowKey.isPressed == true) return;

            openingCinematic.Root.SetActive(false);
            Destroy(openingCinematic.Root);
            openingCinematic = null;
            switchedFrame = Time.frameCount;
            campaignSubmitArmed = false;
            if (openingFromReplay && replayIntroFocus && replayIntroButton) replayIntroButton.Select();
        }

        void ReadCampaignNavigation(Keyboard keyboard)
        {
            var direction = keyboard == null ? Vector2.zero : new Vector2(
                Axis(keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed, keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed),
                Axis(keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed, keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed));
            var map = View.GetComponent<CampaignMapScreen>();
            if (!map.IsEntering && replayIntroButton && keyboard?.tabKey.wasPressedThisFrame == true)
                replayIntroFocus = !replayIntroFocus;
            if (direction != Vector2.zero) replayIntroFocus = false;
            var level = map.StepNavigation(direction, Time.unscaledDeltaTime);
            if (level != null)
            {
                if (!CanPrepareCampaignLevel(level))
                {
                    Debug.LogError($"Campaign entry failed for {level.id}: preparation or battle scene is unavailable.", this);
                    map.RecoverEntry();
                    return;
                }
                if (!BeginCampaignIntroduction(level)) map.RecoverEntry();
                return;
            }
            if (map.IsEntering) return;

            var events = EventSystem.current;
            var focus = replayIntroFocus && replayIntroButton
                ? replayIntroButton.gameObject : View.Item(map.CanFight ? "fight" : "back");
            if (events && events.currentSelectedGameObject != focus) events.SetSelectedGameObject(focus);

            if (keyboard == null) return;
            if (!keyboard.enterKey.isPressed && !keyboard.spaceKey.isPressed)
                campaignSubmitArmed = true;
            if (campaignSubmitArmed && (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
            {
                campaignSubmitArmed = false;
                if (replayIntroFocus) BeginOpeningCinematic(replay: true);
                else Execute(Command.Prepare);
            }

            static int Axis(bool positive, bool negative) => (positive ? 1 : 0) - (negative ? 1 : 0);
        }

        bool CanPrepareCampaignLevel(CampaignMapGeometry.Level level)
        {
            return level.Playable && level.sequence <= progress.AccessibleLevel &&
                level.gameplay_scene == BattleLaunchContext.CampaignScenePath(level.sequence) &&
                ChallengeRules(level.sequence) != null;
        }

        bool BeginCampaignIntroduction(CampaignMapGeometry.Level level)
        {
            ushort hand = BattleCards.Starters;
            bool stormbreaker = level.sequence == 3;
            bool ownsShield = loadouts.IsAvailable(BattleCards.Shield, progress.LastVictory);
            if (stormbreaker && ownsShield)
                hand |= BattleCards.EncodeSlot(BattleCards.Shield, 3, true);
            var challengeRules = ChallengeRules(level.sequence);
            var lines = DialogueFor(level.sequence);
            if (!Application.CanStreamedLevelBeLoaded(level.gameplay_scene))
            {
                Debug.LogError($"Campaign scene {level.gameplay_scene} is unavailable in the active build scene list.", this);
                return false;
            }
            if (!CanPrepareCampaignLevel(level) || !campaignIntroductionPrefab || !campaignIntroductionPrefab.Ready ||
                !levelObjectivePrefab ||
                !levelObjectivePrefab.Ready || challengeRules == null ||
                lines == null || lines.Length == 0 ||
                Array.Exists(lines, line => line == null || string.IsNullOrWhiteSpace(line.text)) ||
                !BattleCards.ValidOffline(hand, ownsShield) ||
                !loadouts.IsAvailable(BattleCards.Card(hand, 0), progress.LastVictory) ||
                !loadouts.IsAvailable(BattleCards.Card(hand, 1), progress.LastVictory) ||
                !loadouts.IsAvailable(BattleCards.Card(hand, 2), progress.LastVictory))
            {
                Debug.LogError($"Campaign entry failed for {level.id}: introduction, dialogue or starter loadout is unavailable.", this);
                return false;
            }
            SelectedLevel = level.sequence;
            dialogue = 0;
            launch.LaunchOffline(new BattleLaunchContext(BattleMode.Campaign, SelectedLevel, SelectedLevel - 1, hand, hand,
                mapId: BattleLaunchContext.CampaignScene(SelectedLevel), campaignVictory: progress.LastVictory,
                campaignChallenges: challengeRules), playCampaignIntroduction: true);
            return launch.IntroductionPending;
        }

        void UpdateSkirmishIntroduction()
        {
            if (!launch.IsSceneReady) return;
            if (!introduction)
            {
                introduction = Instantiate(campaignIntroductionPrefab, GetComponentInParent<Canvas>().rootCanvas.transform, false);
                introduction.BeginVersus("Player 1", launch.Context.Mode == BattleMode.LocalPvP ? "Player 2" : "AI");
            }
            introduction.Tick(Time.unscaledDeltaTime);
            if (introduction.CurrentPhase == CampaignIntroduction.Phase.Complete && launch.CompleteSkirmishIntroduction())
                ClearCampaignIntroduction();
        }

        void UpdateCampaignIntroduction()
        {
            if (!launch.IsSceneReady) return;
            if (objective) { UpdateLevelObjective(); return; }
            if (!introduction)
            {
                introduction = Instantiate(campaignIntroductionPrefab, GetComponentInParent<Canvas>().rootCanvas.transform, false);
                introduction.Begin();
            }
            var previous = introduction.CurrentPhase;
            introduction.Tick(Time.unscaledDeltaTime);
            switch (introduction.CurrentPhase)
            {
                case CampaignIntroduction.Phase.Dialogue:
                    if (previous != CampaignIntroduction.Phase.Dialogue)
                    {
                        Current = Page.Dialogue;
                        campaignSubmitArmed = false;
                        introduction.ShowDialogue(DialogueFor(SelectedLevel)[dialogue]);
                        return;
                    }
                    var keyboard = Keyboard.current;
                    if (keyboard == null) return;
                    if (keyboard.leftShiftKey.wasPressedThisFrame || keyboard.rightShiftKey.wasPressedThisFrame)
                    {
                        CompleteCampaignDialogue();
                        return;
                    }
                    if (ConfirmKeysReleased(keyboard)) campaignSubmitArmed = true;
                    if (campaignSubmitArmed && ConfirmPressed(keyboard))
                        Execute(Command.Advance);
                    break;
                case CampaignIntroduction.Phase.Complete:
                    OnCampaignLetterboxClosed();
                    break;
            }
        }

        void CompleteCampaignDialogue()
        {
            campaignSubmitArmed = false;
            introduction.Close();
        }

        CampaignChallengeRules ChallengeRules(int level) =>
            level > 0 && level <= catalog.stages.Length ? catalog.stages[level - 1]?.challenges : null;

        CampaignDialogueLine[] DialogueFor(int level) =>
            level == 1 ? catalog.dialogue :
            level > 1 && level <= catalog.stages.Length ? catalog.stages[level - 1]?.dialogue : null;

        static bool ConfirmKeysReleased(Keyboard keyboard) =>
            keyboard == null || !keyboard.spaceKey.isPressed && !keyboard.enterKey.isPressed;

        static bool ConfirmPressed(Keyboard keyboard) =>
            keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame);

        void OnCampaignLetterboxClosed()
        {
            ClearCampaignIntroduction();
            campaignSubmitArmed = false;
            var match = FindFirstObjectByType<BattleMatch>();
            var ship = match ? match.EnemyHeadquarters : null;
            var art = ship ? ship.GetComponent<ClassicPirateArt>() : null;
            var camera = Camera.main;
            if (!art || !camera)
                Debug.LogWarning("Campaign objective is missing its battlefield spotlight target or camera.", this);
            objective = Instantiate(levelObjectivePrefab, GetComponentInParent<Canvas>().rootCanvas.transform, false);
            objective.Begin(art, camera, ChallengeRules(SelectedLevel), progress.ChallengesFor(SelectedLevel));
            playTutorial = SelectedLevel == 1 && tutorialDefinition && tutorialHudPrefab && !progress.TutorialCompleted(SelectedLevel);
            if (!playTutorial && SelectedLevel == 1 && tutorialDefinition && tutorialChoicePrefab && progress.TutorialCompleted(SelectedLevel))
            {
                var content = objective.transform.Find("ReferenceFrame/Content");
                content.Find("ContinueHint").gameObject.SetActive(false);
                tutorialChoice = Instantiate(tutorialChoicePrefab, content, false);
                tutorialChoice.name = tutorialChoicePrefab.name;
                tutorialChoice.gameObject.SetActive(false);
            }
        }

        void UpdateLevelObjective()
        {
            objective.Tick(Time.unscaledDeltaTime);
            var keyboard = Keyboard.current;
            if (objective.IsClosed)
            {
                if (ConfirmKeysReleased(keyboard)) StartCampaignBattle();
                return;
            }
            if (!objective.CanContinue) return;
            if (tutorialChoice)
            {
                if (!tutorialChoice.gameObject.activeSelf)
                {
                    tutorialChoice.gameObject.SetActive(true);
                    tutorialChoice.PresentFocus(false);
                }
                if (keyboard != null)
                {
                    bool play = keyboard.wKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame ||
                        keyboard.upArrowKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame;
                    bool skip = keyboard.sKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame ||
                        keyboard.downArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame;
                    if (play != skip)
                    {
                        playTutorial = play;
                        tutorialChoice.PresentFocus(play);
                    }
                }
            }
            if (ConfirmKeysReleased(keyboard)) campaignSubmitArmed = true;
            if (campaignSubmitArmed && ConfirmPressed(keyboard))
            {
                campaignSubmitArmed = false;
                if (tutorialChoice) tutorialChoice.gameObject.SetActive(false);
                objective.Continue();
            }
        }

        void StartCampaignBattle()
        {
            ClearLevelObjective();
            if (EventSystem.current) EventSystem.current.sendNavigationEvents = true;
            if (launch.CompleteCampaignIntroduction(playTutorial))
            {
                Current = Page.Hud;
                if (playTutorial) StartTutorial();
            }
            else
            {
                Debug.LogError("Campaign introduction ended without an active battle field.", this);
                launch.Leave();
            }
        }

        private void StartTutorial()
        {
            tutorialData ??= JsonUtility.FromJson<CampaignTutorialDefinition>(tutorialDefinition.text);
            var match = FindFirstObjectByType<BattleMatch>();
            var hud = FindFirstObjectByType<BattleFieldHud>();
            int level = SelectedLevel;
            var team = launch.Context.LocalTeam;
            var run = match.GetComponent<BattleSessionBootstrap>().CreateTutorial(match, team,
                tutorialData.movementThreshold, tutorialData.aimThreshold, tutorialData.completionSeconds);
            tutorial = new CampaignTutorialSession(run, hud, tutorialHudPrefab, tutorialData, team,
                () => progress.CompleteTutorial(level));
        }

        private void ClearTutorial()
        {
            tutorial?.Dispose();
            tutorial = null;
        }

        void ClearLevelObjective()
        {
            tutorialChoice = null;
            if (!objective) return;
            objective.gameObject.SetActive(false);
            Destroy(objective.gameObject);
            objective = null;
        }

        void ClearCampaignIntroduction()
        {
            victoryDialogue = null;
            if (!introduction) return;
            introduction.gameObject.SetActive(false);
            Destroy(introduction.gameObject);
            introduction = null;
        }
        public void Inspect(Command command, int arg)
        {
            if (!Prep(Current) || ReadyPreview && Current == Page.Lobby) return;
            int player = arg / 10;
            if (command != Command.Slot && command != Command.Choice) return;
            if (!CanEditLocalArmy(player)) return;
            if (SkirmishPrep)
            {
                if (command != Command.Choice || preparationPhase[player] != BattlePreparationView.ReadyPhase.Selecting) return;
                armyCursor[player] = Mathf.Clamp(arg % 10,0,catalog.cards.Length - 1);
                readyFocus[player] = false;
                Refresh();
                return;
            }
            if (OfflinePrep) armyCursor[player] = command == Command.Slot ? arg % 10 : 4 + arg % 10;
            loadouts.Inspect(player, command == Command.Slot ? loadouts.Equipped(player,arg%10) : arg%10);
            loadouts.Render(View,player,CardAccess,!OfflinePrep || editingArmy[player] || !loadouts.CanConfirm(player,CardAccess));
            if (OfflinePrep) loadouts.Highlight(View,player,armyCursor[player],ArmyEditable(player));
        }

        public void Execute(Command command, int arg = 0)
        {
            if (victoryDialogue != null || openingCinematic != null) return;
            if (launch.IntroductionPending)
            {
                if (command == Command.Advance && campaignSubmitArmed && introduction &&
                    introduction.CurrentPhase == CampaignIntroduction.Phase.Dialogue)
                {
                    campaignSubmitArmed = false;
                    if (!introduction.LineIsComplete) introduction.RevealLine();
                    else if (++dialogue >= DialogueFor(SelectedLevel).Length) CompleteCampaignDialogue();
                    else introduction.ShowDialogue(DialogueFor(SelectedLevel)[dialogue]);
                }
                return;
            }
            if (launch.Busy && !InBattleSettings)
            {
                if (!ViewingResult) return;
                if (command == Command.Replay) launch.Replay();
                else if (command == Command.MainMenu || command == Command.ContinueResult)
                {
                    resultContinue = command == Command.ContinueResult;
                    resultMainMenu = command == Command.MainMenu;
                    launch.Leave();
                }
                return;
            }
            if (InBattleSettings && command is not (Command.Back)) return;
            if (QuitOpen && command != Command.CancelQuit && command != Command.ConfirmQuit && command != Command.Back) return;
            if (SkirmishPrep && MapVisible && command is Command.Slot or Command.Choice or Command.Fight or Command.JoinSecond) return;
            switch (command)
            {
                case Command.Start: if (Current == Page.Title) Go(Page.MainMenu); break;
                case Command.Campaign:
                    Mode = PreviewMode.Campaign;
                    if (Current != Page.MainMenu || CampaignOpeningCinematic.Seen || !BeginOpeningCinematic(replay: false))
                        Go(Page.Campaign);
                    break;
                case Command.Skirmish: skirmishFocus = "local"; Go(Page.Skirmish); break;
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
                case Command.Prepare:
                    if (Current == Page.Campaign) View.GetComponent<CampaignMapScreen>().TryBeginEntry();
                    break;
                case Command.Local:
                    localDevices = new LocalPvpDevices();
                    OpenSkirmishMaps(PreviewMode.Local, "local");
                    break;
                case Command.AI:
                    OpenSkirmishMaps(PreviewMode.AI, "ai");
                    break;
                case Command.ContinueMap:
                    if (Current != Page.Map) break;
                    if (Mode == PreviewMode.Online)
                    {
                        room.SelectMap(BattleLaunchContext.DefaultMap);
                        Go(Page.Lobby);
                    }
                    else if (skirmishSelection.Resolve() is { } scene)
                    {
                        skirmishMap = scene;
                        Go(Mode == PreviewMode.AI ? Page.AI : Page.Local);
                    }
                    break;
                case Command.JoinSecond:
                    if (Current == Page.Local && LocalPvpDevices.AllowSharedKeyboard && Keyboard.current is { } keyboard)
                    {
                        localDevices.TryAssign(0, keyboard);
                        if (localDevices.TryAssign(1, keyboard)) Refresh();
                    }
                    break;
                case Command.Difficulty:
                    if (Current == Page.AI && !MapVisible &&
                        preparationPhase[0] == BattlePreparationView.ReadyPhase.Selecting)
                    {
                        difficulty = (difficulty + 1) % 3;
                        Refresh();
                    }
                    break;
                case Command.Fight:
                    if (Current == Page.Mission) ConfirmArmy(0);
                    break;
                case Command.Peek: peeking = !peeking; SetPanelsVisible(); Focus("peek"); break;
                case Command.Slot:
                    if (SkirmishPrep) break;
                    if (OfflinePrep)
                    {
                        if (armyReady[arg/10] || !CanEditLocalArmy(arg/10)) break;
                        editingArmy[arg/10] = true;
                    }
                    loadouts.Slot(arg/10,arg%10);
                    if (Current == Page.Lobby) room.Submit(Hand(0),false,progress.LastVictory);
                    Refresh();
                    break;
                case Command.Choice:
                    int player = arg / 10;
                    if (SkirmishPrep)
                    {
                        if (CanEditLocalArmy(player) && preparationPhase[player] == BattlePreparationView.ReadyPhase.Selecting)
                            ApplySkirmishChoice(player,arg % 10);
                        break;
                    }
                    if (OfflinePrep && (armyReady[player] || !CanEditLocalArmy(player))) break;
                    if (loadouts.Choice(player, arg % 10, CardAccess, out int slot))
                    {
                        if (OfflinePrep) editingArmy[player] = false;
                        Refresh();
                        if (Current == Page.Lobby) room.Submit(Hand(0),false,progress.LastVictory);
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
                case Command.Ready:
                    if (BattleCards.ReadyOnline(Hand(0),progress.LastVictory)) room.Submit(Hand(0),true,progress.LastVictory);
                    break;
                case Command.Edit: room.Submit(Hand(0),false,progress.LastVictory); break;
                case Command.Advance:
                    if (++dialogue >= DialogueFor(SelectedLevel).Length) LaunchField();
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
                    OpenSettings(); break;
            }
        }
        private void OpenSkirmishMaps(PreviewMode mode, string focus)
        {
            Mode = mode;
            if (mode == PreviewMode.AI) difficulty = 0;
            skirmishFocus = focus;
            skirmishSelection.Begin(mode);
            Go(Page.Map);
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
            if (SkirmishPrep)
            {
                Preparation?.ShowMap(MapVisible);
                return;
            }
            View.Show("panels", !MapVisible);
            if (Current == Page.Lobby) View.Show("onlinePreview", false);
        }
        bool ArmyEditable(int player) => !armyReady[player] && (editingArmy[player] || !loadouts.CanConfirm(player,CardAccess));

        void ReadSkirmishPreparation(Keyboard keys)
        {
            if (Current == Page.Local)
            {
                ClearLocalReadiness(localDevices.RemoveUnavailable());
                if (localDevicesChanged || presentedSharedKeyboard != LocalPvpDevices.AllowSharedKeyboard)
                {
                    localDevicesChanged = false;
                    Refresh();
                }
            }
            bool showMap = Current == Page.AI ? keys?.zKey.isPressed == true :
                IsMapHeld(localDevices.Device(0)) || IsMapHeld(localDevices.Device(1));
            if (held != showMap)
            {
                held = showMap;
                SetPanelsVisible();
                return;
            }
            if (MapVisible) return;
            if (presentedAccess != CardAccess)
            {
                ResetSkirmishReady(0);
                ResetSkirmishReady(1);
                Refresh();
            }
            ReadArmies(keys);
            if (!SkirmishPrep || launch.Busy) return;
            if (CanFightSkirmish && fightAt > 0 && Time.unscaledTime >= fightAt)
            {
                fightAt = 0;
                BeginPreview();
            }
        }

        static bool IsMapHeld(InputDevice device) => device is Keyboard keyboard && keyboard.zKey.isPressed ||
            device is Gamepad pad && pad.leftShoulder.isPressed;

        void ReadArmies(Keyboard keys)
        {
            if (Current == Page.Local) { ReadLocalArmies(keys); return; }
            if (keys == null) return;
            if (Current == Page.AI && (keys.leftShiftKey.wasPressedThisFrame || keys.rightShiftKey.wasPressedThisFrame))
            {
                Execute(Command.Difficulty);
                return;
            }
            ReadArmy(0, keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame,
                keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame,
                keys.wKey.wasPressedThisFrame || keys.upArrowKey.wasPressedThisFrame,
                keys.sKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame,
                keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame, keys.xKey.wasPressedThisFrame,
                keys.spaceKey.isPressed || keys.enterKey.isPressed);
        }

        bool CanEditLocalArmy(int player) => Current != Page.Local || readingLocalArmy == player || localDevices.ArrowKeys(1);

        void LocalDeviceChanged(InputDevice device, InputDeviceChange change)
        {
            if (Current == Page.Local && change is InputDeviceChange.Disconnected or InputDeviceChange.Removed or InputDeviceChange.Disabled)
                ClearLocalReadiness(localDevices.Remove(device));
        }

        void ClearLocalReadiness(int removed)
        {
            if (removed == 0) return;
            for (int i = 0; i < armyReady.Length; i++)
                if ((removed & (1 << i)) != 0) ResetSkirmishReady(i);
            localDevicesChanged = true;
        }

        void ReadLocalArmies(Keyboard keys)
        {
            if (LocalPvpDevices.AllowSharedKeyboard && keys != null && localDevices.Device(0) == null &&
                localDevices.TryAssign(0, keys)) Refresh();

            if (keys?.enterKey.wasPressedThisFrame == true && LocalPvpDevices.AllowSharedKeyboard &&
                localDevices.TryAssign(1, keys)) { Refresh(); return; }
            if (keys?.spaceKey.wasPressedThisFrame == true && localDevices.TryAssign(0, keys))
            {
                Refresh();
                return;
            }
            int firstVacancy = localDevices.Device(0) == null ? 0 : 1;
            foreach (var pad in Gamepad.all)
            {
                if (!pad.buttonSouth.wasPressedThisFrame || !localDevices.TryAssign(firstVacancy, pad)) continue;
                Refresh();
                return;
            }
            for (int player = 0; player < 2 && !launch.Busy; player++)
            {
                readingLocalArmy = player;
                if (localDevices.Device(player) is Gamepad pad)
                    ReadArmy(player, LocalPvpDevices.Left(pad), LocalPvpDevices.Right(pad),
                        LocalPvpDevices.Up(pad), LocalPvpDevices.Down(pad), pad.buttonSouth.wasPressedThisFrame, pad.buttonEast.wasPressedThisFrame, pad.buttonSouth.isPressed);
                else if (localDevices.Device(player) is Keyboard assigned)
                {
                    bool arrows = localDevices.ArrowKeys(player);
                    ReadArmy(player, (arrows ? assigned.leftArrowKey : assigned.aKey).wasPressedThisFrame,
                        (arrows ? assigned.rightArrowKey : assigned.dKey).wasPressedThisFrame,
                        (arrows ? assigned.upArrowKey : assigned.wKey).wasPressedThisFrame,
                        (arrows ? assigned.downArrowKey : assigned.sKey).wasPressedThisFrame,
                        (arrows ? assigned.enterKey : assigned.spaceKey).wasPressedThisFrame,
                        (arrows ? assigned.backspaceKey : assigned.xKey).wasPressedThisFrame,
                        (arrows ? assigned.enterKey : assigned.spaceKey).isPressed);
                }
                readingLocalArmy = -1;
            }
        }

        void ReadArmy(int player, bool left, bool right, bool up, bool down, bool action, bool back, bool confirmHeld)
        {
            if (SkirmishPrep)
            {
                ReadSkirmishSeat(player,left,right,up,down,action,back,confirmHeld);
                return;
            }
            if (back)
            {
                if (armyReady[player] || !editingArmy[player])
                {
                    armyReady[player] = false;
                    editingArmy[player] = true;
                    Refresh();
                }
                else
                {
                    editingArmy[player] = false;
                    Refresh();
                }
                return;
            }

            int position = armyCursor[player];
            if (armyReady[player] || !ArmyEditable(player)) { if (action) ConfirmArmy(player); return; }
            if (up) position = position < 5 ? position : position < 8 ? Mathf.Min(4, position - 5) : position - 3;
            else if (down) position = position < 5 ? 5 + Mathf.Min(position, 2) : Mathf.Min(10, position + 3);
            else if (left) position = Mathf.Max(position < 5 ? 0 : position < 8 ? 5 : 8, position - 1);
            else if (right) position = Mathf.Min(position < 5 ? 4 : position < 8 ? 7 : 10, position + 1);
            if (position != armyCursor[player])
            {
                armyCursor[player] = position;
                Inspect(position < 5 ? Command.Slot : Command.Choice, player * 10 + (position < 5 ? position : position - 4));
                return;
            }
            if (!action) return;
            if (position < 5)
            {
                if (position == 0 && loadouts.CanConfirm(player,CardAccess)) ConfirmArmy(player);
                else Execute(Command.Slot,player * 10 + position);
            }
            else Execute(Command.Choice,player * 10 + position - 4);
        }

        public bool IsArmyReady(int player) => SkirmishPrep
            ? preparationPhase[player] == BattlePreparationView.ReadyPhase.Ready : armyReady[player];

        bool CanFightSkirmish => IsArmyReady(0) && loadouts.CanConfirm(0,CardAccess) &&
            (Current != Page.Local || IsArmyReady(1) && localDevices.Complete && loadouts.CanConfirm(1,CardAccess));

        void ResetSkirmishReady(int player)
        {
            preparationPhase[player] = BattlePreparationView.ReadyPhase.Selecting;
            confirmationArmed[player] = false;
            fightAt = 0;
        }

        void ReadSkirmishSeat(int player, bool left, bool right, bool up, bool down, bool action, bool back, bool confirmHeld)
        {
            var phase = preparationPhase[player];
            bool canReady = loadouts.CanConfirm(player,CardAccess);
            if (phase != BattlePreparationView.ReadyPhase.Selecting)
            {
                if (back)
                {
                    ResetSkirmishReady(player);
                    readyFocus[player] = false;
                    Refresh();
                }
                else if (phase == BattlePreparationView.ReadyPhase.Confirmation)
                {
                    if (!confirmHeld && !action) confirmationArmed[player] = true;
                    if (!action || !confirmationArmed[player] || !canReady) return;
                    preparationPhase[player] = BattlePreparationView.ReadyPhase.Ready;
                    confirmationArmed[player] = false;
                    if (CanFightSkirmish) fightAt = Time.unscaledTime + FightPresentationSeconds;
                    Refresh();
                }
                return;
            }

            if (readyFocus[player] && canReady)
            {
                if (up || back)
                {
                    readyFocus[player] = false;
                    Refresh();
                }
                else if (action)
                {
                    preparationPhase[player] = BattlePreparationView.ReadyPhase.Confirmation;
                    confirmationArmed[player] = false;
                    Refresh();
                }
                return;
            }

            int position = armyCursor[player];
            int columns = BattlePreparationView.ChoiceColumns;
            int last = catalog.cards.Length - 1;
            int rowStart = position - position % columns;
            bool bottomRow = rowStart + columns > last;
            if (canReady && (down && bottomRow || back))
            {
                readyFocus[player] = true;
                Refresh();
                return;
            }
            int target = position;
            if (up && rowStart > 0) target -= columns;
            else if (down && !bottomRow) target = Mathf.Min(last,position + columns);
            else if (left != right) target = Mathf.Clamp(position + (right ? 1 : -1),rowStart,Mathf.Min(last,rowStart + columns - 1));
            if (target != position)
            {
                armyCursor[player] = target;
                Refresh();
                return;
            }
            if (action && !back) ApplySkirmishChoice(player,position);
        }

        BattlePreparationView.ActionHint SkirmishChoiceHint(int player, int choice)
        {
            if (choice == 0) return loadouts.HasRandomChoice(player,CardAccess)
                ? BattlePreparationView.ActionHint.Pick : BattlePreparationView.ActionHint.None;
            if (loadouts.EquippedSlot(player,choice) > 0) return BattlePreparationView.ActionHint.Unpick;
            return loadouts.IsAvailable(choice,CardAccess) && loadouts.HasEmptySlot(player)
                ? BattlePreparationView.ActionHint.Pick : BattlePreparationView.ActionHint.None;
        }

        void ApplySkirmishChoice(int player, int choice)
        {
            switch (SkirmishChoiceHint(player,choice))
            {
                case BattlePreparationView.ActionHint.Unpick:
                    loadouts.Slot(player,loadouts.EquippedSlot(player,choice));
                    break;
                case BattlePreparationView.ActionHint.Pick:
                    if (choice == 0) loadouts.TryRandomChoice(player,CardAccess);
                    else loadouts.Choice(player,choice,CardAccess,out _);
                    break;
                default:
                    return;
            }
            readyFocus[player] = false;
            Refresh();
        }

        void RefreshSkirmishPreparation()
        {
            if (Preparation == null)
            {
                foreach (Transform legacy in View.transform) legacy.gameObject.SetActive(false);
                preparations[Current == Page.Local ? 0 : 1] = new BattlePreparationView(
                    View.transform,preparationArtwork,catalog,loadouts,Current == Page.AI,this);
            }
            Preparation.SetMap(skirmishSelection.FindMap(skirmishMap));
            presentedSharedKeyboard = Current == Page.Local && LocalPvpDevices.AllowSharedKeyboard;
            Preparation.Present(PreparationSeat(0),Current == Page.Local ? PreparationSeat(1) : default,
                CardAccess,presentedSharedKeyboard,CanFightSkirmish,difficulty,
                preparationPhase[0] == BattlePreparationView.ReadyPhase.Selecting);
            Preparation.ShowMap(MapVisible);
        }

        BattlePreparationView.Seat PreparationSeat(int player)
        {
            var device = localDevices.Device(player);
            bool joined = Current == Page.AI || device != null;
            bool gamepad = Current == Page.Local && device is Gamepad;
            bool sharedKeys = Current == Page.Local && localDevices.ArrowKeys(player);
            string back = gamepad ? "B" : sharedKeys ? "BACKSPACE" : "X";
            bool canReady = loadouts.CanConfirm(player,CardAccess);
            var phase = preparationPhase[player];
            int hand = 0;
            for (int slot = 0; slot < BattleCards.SlotCount; slot++)
                hand = hand * (catalog.cards.Length + 1) + loadouts.Equipped(player,slot) + 1;
            return new BattlePreparationView.Seat(armyCursor[player],joined,phase,readyFocus[player] && canReady,canReady,
                gamepad ? "CONTROLLER" : joined ? "KEYBOARD" : "",
                gamepad ? "A" : sharedKeys ? "ENTER" : "SPACE",back,gamepad ? "LB" : joined ? "Z" : "",
                joined ? SkirmishChoiceHint(player,armyCursor[player]) : BattlePreparationView.ActionHint.None,
                loadouts.HasRandomChoice(player,CardAccess),hand);
        }

        void ConfirmArmy(int player)
        {
            if (!loadouts.CanConfirm(player,CardAccess) || Current == Page.Local && localDevices.Device(player) == null) return;
            armyReady[player] = true;
            editingArmy[player] = false;
            if (armyReady[0] && (Current != Page.Local || localDevices.Complete && armyReady[1]))
            {
                BeginPreview();
                return;
            }
            Refresh();
        }

        void RefreshArmyBanner(int player)
        {
            GameObject panel = View.Item($"p{player}panel");
            if (!panel) return;
            if (!armyConfirmations.TryGetValue(panel, out var banner))
            {
                var go = new GameObject("Choose army confirmation", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(panel.transform,false);
                var rect = go.GetComponent<RectTransform>();
                rect.anchorMin = new(.14f,.375f);
                rect.anchorMax = new(.86f,.54f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                var box = go.GetComponent<Image>();
                GameplayPresentationTheme.Shared.Apply(box, GameplayPresentationTheme.Shared.panel, Color.white);
                box.raycastTarget = false;
                banner = new GameObject("Ready prompt",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                banner.transform.SetParent(go.transform,false);
                banner.rectTransform.anchorMin = Vector2.zero;
                banner.rectTransform.anchorMax = Vector2.one;
                banner.rectTransform.offsetMin = new Vector2(200,0);
                banner.rectTransform.offsetMax = new Vector2(-15,0);
                banner.alignment = TextAlignmentOptions.MidlineLeft;
                banner.enableAutoSizing = true;
                banner.fontSizeMin = 14;
                banner.fontSizeMax = 28;
                banner.fontStyle = FontStyles.Bold;
                banner.raycastTarget = false;
                armyConfirmations.Add(panel,banner);
                armyReadyKeys.Add(panel, CreateArmyKey(go.transform, player == 0 ? "SPACE" : "ENTER", 24));
                armyBackKeys.Add(panel, CreateArmyKey(go.transform, player == 0 ? "X" : "BACKSPACE", -24));
            }
            bool pad = Current == Page.Local && localDevices.Device(player) is Gamepad;
            armyReadyKeys[panel].text = pad ? "A" : player == 0 ? "SPACE" : "ENTER";
            armyBackKeys[panel].text = pad ? "B" : player == 0 ? "X" : "BACKSPACE";
            bool confirming = loadouts.CanConfirm(player,CardAccess) && !editingArmy[player];
            bool waitingDevice = Current == Page.Local && localDevices.Device(player) == null;
            banner.transform.parent.gameObject.SetActive(confirming || waitingDevice);
            armyReadyKeys[panel].transform.parent.gameObject.SetActive(!waitingDevice && !armyReady[player]);
            armyBackKeys[panel].transform.parent.gameObject.SetActive(!waitingDevice);
            banner.text = waitingDevice ? "SELECT INPUT\nSPACE / GAMEPAD A" :
                armyReady[player] ? "READY\nWAITING  ·  BACK" : "READY?\nBACK";
            banner.color = GameplayPresentationTheme.Shared.lightInk;
        }

        static TMP_Text CreateArmyKey(Transform panel, string name, float y)
        {
            var look = GameplayPresentationTheme.Shared;
            var image = new GameObject(name + " keycap", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(panel,false);
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0,.5f);
            image.rectTransform.anchoredPosition = new Vector2(117,y);
            image.rectTransform.sizeDelta = new Vector2(124,39);
            image.raycastTarget = false;
            look.Apply(image,look.keycap,Color.white);
            var text = new GameObject("Key",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.transform.SetParent(image.transform,false);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 21;
            text.fontStyle = FontStyles.Bold;
            text.color = look.ink;
            text.text = name;
            text.raycastTarget = false;
            return text;
        }

        void ShowCampaignEnemyArmy()
        {
            if (!enemyArmy)
            {
                var preview = View.Item("stagePreview");
                if (!preview) return;
                enemyArmy = new GameObject("Enemy army", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                enemyArmy.transform.SetParent(preview.transform,false);
                var rect = enemyArmy.rectTransform;
                rect.anchorMin = new Vector2(0,.5f);
                rect.anchorMax = new Vector2(1,.5f);
                rect.anchoredPosition = new Vector2(0,-43);
                rect.sizeDelta = new Vector2(-20,30);
                enemyArmy.fontSize = 19;
                enemyArmy.alignment = TextAlignmentOptions.Center;
                enemyArmy.color = new(.48f,.20f,.22f);
                enemyArmy.raycastTarget = false;
            }

            var names = new System.Collections.Generic.List<string>();
            for (int slot = 0; slot < BattleCards.SlotCount; slot++)
            {
                int card = BattleCards.Card(BattleCards.Starters,slot);
                if (card >= 0) names.Add(catalog.cards[card].shortName);
            }
            enemyArmy.text = "ENEMY ARMY   " + string.Join("  ·  ", names);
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
            if (openingCinematic != null) return;
            if (settings != null) { TickSettings(new SettingsMenuView.Input(0,0,false,true,true)); return; }
            if (Current == Page.Campaign && View.GetComponent<CampaignMapScreen>().IsEntering) return;
            if (launch.Busy)
            {
                if (ViewingResult) launch.Leave();
                return;
            }
            if (QuitOpen) { Execute(Command.CancelQuit); return; }
            if (MapVisible) { peeking=held=false; SetPanelsVisible(); Focus("peek"); return; }
            switch (Current)
            {
                case Page.MainMenu:
                    if (EventSystem.current?.currentSelectedGameObject is GameObject focused &&
                        focused.TryGetComponent<MenuKitButton>(out var button)) button.CancelPendingSubmit();
                    if (showTitleOnBoot) Go(Page.Title);
                    break;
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

                case Page.Victory: case Page.Defeat: ReturnToMode(); break;
            }
        }

        void Refresh()
        {
            var v=View;
            presentedAccess = CardAccess;
            if (SkirmishPrep) { RefreshSkirmishPreparation(); return; }
            if (Prep(Current))
            {
                v.Show("panels",!MapVisible);
                loadouts.Render(v,0,CardAccess,OfflinePrep ? ArmyEditable(0) : !ReadyPreview);
                if (OfflinePrep)
                {
                    loadouts.Highlight(v,0,armyCursor[0],ArmyEditable(0));
                    RefreshArmyBanner(0);
                }
                if (Current == Page.Mission) ShowCampaignEnemyArmy();
            }
            switch (Current)
            {
                case Page.MainMenu:
                    var menu = v.Item("menu").GetComponent<CanvasGroup>();
                    menu.interactable = menu.blocksRaycasts = !QuitOpen;
                    v.Enable("multiplayer", multiplayerAvailable);
                    v.Show("multiplayerStatus", !multiplayerAvailable);
                    v.Show("quitModal",QuitOpen); break;
                case Page.Campaign:
                    v.GetComponent<CampaignMapScreen>().Present(progress, CanPrepareCampaignLevel, catalog.stages);
                    EnsureReplayIntroButton(v);
                    break;
                case Page.Mission:
                    v.Enable("fight",SelectedLevel == 1);
                    var stage = catalog.stages[SelectedLevel - 1];
                    v.Label("level", "LEVEL " + SelectedLevel);
                    v.Label("levelName", stage.title);
                    v.Label("stagePreview", stage.previewCaption);
                    for (int i = 0; i < stage.objectives.Length; i++) v.Label("goal" + i, stage.objectives[i]);
                    break;
                case Page.Lobby:
                    v.Show("onlinePreview", false);
                    v.Item("confirmed").GetComponent<ButtonFeedback>().SetConfirmed(ReadyPreview);
                    v.Show("readyModal",ReadyPreview); v.Show("ready",!ReadyPreview);
                    
                    goto case Page.Multiplayer;
                case Page.Multiplayer: online.Render(v); break;
                case Page.Map:
                    skirmishSelection.Show(Mode != PreviewMode.Online);
                    if (Mode == PreviewMode.Online)
                    {
                        v.Show("hostPreview", true);
                        v.Label("mapName", BattleLaunchContext.DefaultMap.Replace('_', ' ').ToUpperInvariant() + "  •  1 / 1");
                    }
                    break;
                case Page.Dialogue:
                    var line = DialogueFor(SelectedLevel)[dialogue];
                    bool onLeft = line.side == DialogueSide.Left;
                    v.Label("line",line.text);
                    Rect(Current,"speech").anchoredPosition = speechStart + (onLeft ? Vector2.left * 614 : Vector2.zero);
                    v.Label("speaker",line.speakerDisplayName);
                    var caption=Rect(Current,"caption");
                    caption.anchoredPosition = captionStart + (onLeft ? Vector2.left * 556 : Vector2.zero);
                    v.Show("captainName",onLeft);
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
                    var stageRules = ChallengeRules(result.CampaignLevel);
                    var earned = result.EarnedChallenges ?? stageRules?.Evaluate(result) ??
                        (result.Mode == BattleMode.Campaign && result.Won && result.CampaignRewardEligible
                            ? CampaignChallenge.Victory : CampaignChallenge.None);
                    var starRow = v.Item("stars");
                    if (starRow && earned != CampaignChallenge.None)
                    {
                        var stars = starRow.GetComponentsInChildren<Graphic>(true);
                        Array.Sort(stars, (left, right) => left.rectTransform.anchoredPosition.x
                            .CompareTo(right.rectTransform.anchoredPosition.x));
                        for (int i = 0; i < stars.Length; i++) stars[i].enabled = ((int)earned & (1 << i)) != 0;
                    }
                    v.Show("stars", earned != CampaignChallenge.None);
                    v.Show("reward", false);
                    v.Show("replay", result.Mode != BattleMode.OnlinePvP);
                    v.Label("replayCaption", result.Mode == BattleMode.Campaign ? "RETRY" : "REPLAY");
                    v.Label("destination", "CONTINUE");
                    break;

            }
        }
    }
}
