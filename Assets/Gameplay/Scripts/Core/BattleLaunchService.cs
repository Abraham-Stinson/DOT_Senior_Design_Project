using System;
using System.Collections;
using FishNet.Managing.Scened;
using PirateGame.Networking;
using UnityEngine;
using UnityEngine.SceneManagement;
using SceneManager = UnityEngine.SceneManagement.SceneManager;

namespace PirateGame.Gameplay
{
    // Lives in MainMenu beside the existing session. MainMenu remains loaded for the entire match.
    public sealed class BattleLaunchService : MonoBehaviour
    {
        public OnlineSessionCoordinator network;
        public Camera menuCamera;
        public GameObject menuScreens;
        public BattleLaunchContext Context { get; private set; }
        public bool Busy => Context != null;
        public bool IsSceneReady => Busy && !exiting && !leaveRequested && SceneManager.GetSceneByName(Context.MapId).isLoaded
            && (Context.Mode != BattleMode.OnlinePvP || onlineActive);
        public bool IntroductionPending { get; private set; }
        public bool IsActive => IsSceneReady && !IntroductionPending;
        public bool IsAuthority => IsActive && (Context.Mode != BattleMode.OnlinePvP || network.Session.IsServer);
        public string OnlineExitNotice { get; private set; }
        public BattleMatchResult? Result { get; private set; }
        public event Action<BattleMatchResult> MatchFinished;
        public event Action Returned;
        bool prototype;

        internal static void OpenPrototypeResults()
        {
            if (!SceneManager.GetSceneByName("MainMenu").isLoaded)
                SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Additive);
        }

        void Awake()
        {
            // The standalone Editor prototype only adds MainMenu after a real result exists.
            foreach (var match in FindObjectsByType<BattleMatch>(FindObjectsSortMode.None))
            {
                if (!match.IsPrototype || match.gameObject.scene == gameObject.scene || !match.Result.HasValue) continue;
                var result = match.Result.Value;
                prototype = true;
                Begin(new BattleLaunchContext(result.Mode, result.Mode == BattleMode.Campaign ? 1 : 0,
                    0, BattleCards.Starters, BattleCards.Starters, mapId: match.gameObject.scene.name));
                Result = result;
                break;
            }
        }

        internal void PublishResult(BattleMatchResult result)
        {
            if (!IsAuthority || Result.HasValue) return;
            Result = result;
            ShowResult(result);
        }

        internal void AcceptOnlineResult(MatchWinner winner)
        {
            if (!IsActive || Context.Mode != BattleMode.OnlinePvP || network.Session.IsServer || Result.HasValue) return;
            var result = new BattleMatchResult(winner, Context.Mode, Context.LocalTeam, 0, false);
            Result = result;
            ShowResult(result);
        }

        void ShowResult(BattleMatchResult result)
        {
            menuScreens.SetActive(true);
            MatchFinished?.Invoke(result);
        }

        public void Replay()
        {
            if (!Busy || exiting || !Result.HasValue || Context.Mode == BattleMode.OnlinePvP) return;
            if (Context.Mode == BattleMode.LocalPvP && Context.LocalDevices?.Complete != true) return;
            menuScreens.SetActive(false);
            if (prototype)
            {
                // Restore the one-scene Editor setup so its existing gameplay guards remain in force.
                exiting = true;
                SceneManager.LoadSceneAsync(Context.MapId, LoadSceneMode.Single);
            }
            else StartCoroutine(Close(Context, playCampaignIntroduction: Context.Mode == BattleMode.Campaign));
        }

        public void RestartCampaign()
        {
            if (!IsActive || Result.HasValue || Context.Mode != BattleMode.Campaign) return;
            StartCoroutine(Close(Context, playCampaignIntroduction: true));
        }

        public bool RestartSkirmish()
        {
            return !Result.HasValue && StartSkirmishOver();
        }

        public bool RematchSkirmish() => Result.HasValue && !prototype && StartSkirmishOver();

        private bool StartSkirmishOver()
        {
            if (!IsActive || Context.Mode is not (BattleMode.LocalPvP or BattleMode.BattleVsAI) ||
                (Context.Mode == BattleMode.LocalPvP && Context.LocalDevices?.Complete != true)) return false;
            menuScreens.SetActive(false);
            StartCoroutine(Close(Context, playSkirmishIntroduction: true));
            return true;
        }
        bool onlineActive;
        internal void ActivateOnline(string matchId)
        {
            if (Busy && Context.Mode == BattleMode.OnlinePvP && Context.MatchId == matchId) onlineActive = true;
        }
        bool exiting, leaveRequested, sceneOperation;
        float loadDeadline;
        AsyncOperation offlineLoad;
        void Start()
        {
            var scenes = network.Session.Manager.SceneManager;
            scenes.OnLoadStart += LoadStarted;
            scenes.OnLoadEnd += LoadEnded;
            scenes.OnUnloadStart += UnloadStarted;
            scenes.OnUnloadEnd += UnloadEnded;
            if (prototype && Result.HasValue) ShowResult(Result.Value);
        }
        // FishNet clears its queue on server stop without necessarily raising OnQueueEnd.
        void LoadStarted(SceneLoadStartEventArgs args) => sceneOperation = true;
        void LoadEnded(SceneLoadEndEventArgs args) => sceneOperation = false;
        void UnloadStarted(SceneUnloadStartEventArgs args) => sceneOperation = true;
        void UnloadEnded(SceneUnloadEndEventArgs args) => sceneOperation = false;
        void OnDestroy()
        {
            if (!network || !network.Session || !network.Session.Manager) return;
            var scenes = network.Session.Manager.SceneManager;
            scenes.OnLoadStart -= LoadStarted;
            scenes.OnLoadEnd -= LoadEnded;
            scenes.OnUnloadStart -= UnloadStarted;
            scenes.OnUnloadEnd -= UnloadEnded;
        }
        public void LaunchOffline(BattleLaunchContext context, bool playCampaignIntroduction = false,
            bool playSkirmishIntroduction = false)
        {
            if (Busy || context.Mode == BattleMode.OnlinePvP ||
                context.Mode == BattleMode.LocalPvP && context.LocalDevices?.Complete != true) return;
            IntroductionPending = (playCampaignIntroduction && context.Mode == BattleMode.Campaign &&
                context.MapId == BattleLaunchContext.CampaignScene(context.CampaignLevelId)) ||
                (playSkirmishIntroduction && context.Mode is (BattleMode.LocalPvP or BattleMode.BattleVsAI));
            string scenePath = context.Mode == BattleMode.Campaign &&
                context.MapId == BattleLaunchContext.CampaignScene(context.CampaignLevelId)
                ? BattleLaunchContext.CampaignScenePath(context.CampaignLevelId)
                : context.MapId;
            Begin(context);
            try
            {
                offlineLoad = SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
                offlineLoad.completed += OfflineLoaded;
            }
            catch (Exception ex) { Debug.LogError(ex.Message); Leave(); }
        }

        public bool CompleteCampaignIntroduction(bool tutorial = false)
        {
            return Context?.Mode == BattleMode.Campaign && CompleteOfflineIntroduction(tutorial);
        }

        public bool CompleteSkirmishIntroduction() =>
            Context?.Mode is (BattleMode.LocalPvP or BattleMode.BattleVsAI) && CompleteOfflineIntroduction(false);

        private bool CompleteOfflineIntroduction(bool tutorial)
        {
            if (!IntroductionPending || !IsSceneReady ||
                !BattleSessionBootstrap.TryGetField(SceneManager.GetSceneByName(Context.MapId), out var field)) return false;
            IntroductionPending = false;
            if (field.TryGetComponent<BattleMatch>(out var match))
            {
                if (Context.Mode == BattleMode.Campaign) match.BeginCampaignPlay(tutorial);
                else match.MarkGameplayStarted();
            }
            field.SetOfflinePaused(false);
            return true;
        }
        void OfflineLoaded(AsyncOperation operation)
        {
            operation.completed -= OfflineLoaded;
            if (!Busy || exiting) return;
            var level = SceneManager.GetSceneByName(Context.MapId);
            if (level.isLoaded) SceneManager.SetActiveScene(level);
        }
        public void AcceptOnline(BattleLaunchContext context)
        {
            if (!Busy && context.Mode == BattleMode.OnlinePvP) Begin(context);
        }
        void Begin(BattleLaunchContext context)
        {
            Context = context;
            OnlineExitNotice = null;
            Result = null;
            loadDeadline = Time.unscaledTime + 50;
            menuScreens.SetActive(false);
            menuCamera.gameObject.SetActive(false);
        }
        void Update()
        {
            if (!Busy || exiting) return;
            bool online = Context.Mode == BattleMode.OnlinePvP;
            if (online && (!network.Session.IsAuthenticated || network.Lobby?.LobbyId != Context.LobbyId))
                RequestLeave("The Steam battle connection was lost. Create or join another lobby.");
            if (Time.unscaledTime > loadDeadline && !SceneManager.GetSceneByName(Context.MapId).isLoaded)
                RequestLeave(online ? "The battle scene did not load. Create or join another lobby." : null);
            if (leaveRequested) Leave();
        }

        public void RequestLeave(string notice = null)
        {
            if (!Busy || exiting) return;
            OnlineExitNotice ??= notice;
            leaveRequested = true;
        }
        public void Leave()
        {
            if (Busy && !exiting) StartCoroutine(Close());
        }
        IEnumerator Close(BattleLaunchContext replay = null, bool playCampaignIntroduction = false,
            bool playSkirmishIntroduction = false)
        {
            exiting = true;
            if (Context.Mode == BattleMode.OnlinePvP) network.LeaveLobby();
            if (offlineLoad != null) yield return offlineLoad;
            yield return null;
            while (sceneOperation) yield return null;
            var level = SceneManager.GetSceneByName(Context.MapId);
            if (level.isLoaded)
            {
                SceneManager.SetActiveScene(gameObject.scene);
                var unload = SceneManager.UnloadSceneAsync(level);
                if (unload != null) yield return unload;
            }
            Context = null; Result = null; prototype = false; IntroductionPending = false;
            onlineActive = false; offlineLoad = null; exiting = leaveRequested = false;
            if (replay != null && (replay.Mode != BattleMode.LocalPvP || replay.LocalDevices?.Complete == true))
            {
                LaunchOffline(replay, playCampaignIntroduction, playSkirmishIntroduction);
                yield break;
            }
            menuCamera.gameObject.SetActive(true);
            menuScreens.SetActive(true);
            Returned?.Invoke();
        }
    }
}
