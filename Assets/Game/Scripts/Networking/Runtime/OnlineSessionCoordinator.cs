using System;
using FishNet.Broadcast;
using FishNet.Connection;
using FishNet.Managing.Scened;
using FishNet.Transporting;
using Steamworks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PirateGame.Networking
{
    public struct LobbyReadyRequestBroadcast : IBroadcast
    {
        public ulong LobbyId;
        public int LoadoutHash;
        public bool Ready;
    }

    public struct LobbyReadyStateBroadcast : IBroadcast
    {
        public ulong LobbyId;
        public int HostClientId;
        public int GuestClientId;
        public bool HostReady;
        public bool GuestReady;
        public int HostLoadoutHash;
        public int GuestLoadoutHash;
    }

    [DisallowMultipleComponent]
    public sealed class OnlineSessionCoordinator : MonoBehaviour, IActiveOnlineSessionBridge
    {
        public const string DefaultArenaSceneName = "CannonBrawlArena";

        [SerializeField] private SteamRuntime steam;
        [SerializeField] private FishNetSession session;
        private ulong observedLobby;
        private ulong originalOwner;
        private float lobbyDeadline;
        private bool tearingDown;
        private bool launchInviteHandled;
        private bool promotedToDontDestroy;
        private bool sceneEventsSubscribed;
        private bool readyEventsSubscribed;
        private LobbyReadySnapshot authorityReadyState;

        public SteamRuntime Steam => steam;
        public FishNetSession Session => session;
        public SteamLobbyService Lobby { get; private set; }
        public string LastError { get; private set; } = "";
        public bool IsInMatchScene { get; private set; }
        public bool IsStartingMatch { get; private set; }
        public bool IsSceneOperationInProgress { get; private set; }
        public LobbyReadySnapshot LobbyReadyState { get; private set; }
        public event Action LobbyReadyChanged;

        public bool IsLocalPlayerReady =>
            Lobby != null
            && Lobby.LobbyId != 0
            && LobbyReadyState.LobbyId == Lobby.LobbyId
            && session != null
            && (session.IsServer ? LobbyReadyState.HostReady : LobbyReadyState.GuestReady);

        public bool IsRemotePlayerReady =>
            Lobby != null
            && Lobby.LobbyId != 0
            && LobbyReadyState.LobbyId == Lobby.LobbyId
            && session != null
            && (session.IsServer ? LobbyReadyState.GuestReady : LobbyReadyState.HostReady);

        public bool CanSubmitReady =>
            !tearingDown
            && !IsStartingMatch
            && !IsSceneOperationInProgress
            && Lobby != null
            && Lobby.InLobby
            && Lobby.LobbyId != 0
            && session != null
            && session.IsAuthenticated
            && LobbyReadyState.LobbyId == Lobby.LobbyId;

        public bool CanStartMatch =>
            !tearingDown
            && !IsStartingMatch
            && !IsSceneOperationInProgress
            && Lobby != null
            && session != null
            && LobbyReadyState.LobbyId == Lobby.LobbyId
            && SessionRules.CanStartOnlineMatch(
                Lobby.IsOwner,
                Lobby.InLobby,
                session.IsAuthenticated,
                Lobby.Members.Count,
                session.ConnectedClients,
                LobbyReadyState.HostReady,
                LobbyReadyState.GuestReady);

        INetworkSession IActiveOnlineSessionBridge.Session => session;
        object IActiveOnlineSessionBridge.NetworkManagerObject => session != null ? session.Manager : null;
        bool IActiveOnlineSessionBridge.IsActiveOnlineSession =>
            !tearingDown
            && session != null
            && session.Manager != null
            && (IsInMatchScene || IsStartingMatch || session.IsAuthenticated);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnlineSessionStatics()
        {
            ActiveOnlineSessionRegistry.Clear();
        }

        private void Start()
        {
            steam.Changed += OnSteamChanged;
            steam.BeforeShutdown += ShutdownSession;
            SubscribeSceneEvents();
            SubscribeReadyEvents();
            OnSteamChanged();
        }

        private void OnSteamChanged()
        {
            SubscribeSceneEvents();
            SubscribeReadyEvents();
            if (!steam.IsReady || Lobby != null) return;
            Lobby = new SteamLobbyService(steam, steam.Settings);
            Lobby.JoinRequested += JoinLobby;
            session.ConfigureAdmission(IsAllowedMember, steam.Settings.ConnectionTimeoutSeconds);
            if (!launchInviteHandled)
            {
                launchInviteHandled = true;
                if (SessionRules.TryReadLobbyArgument(Environment.GetCommandLineArgs(), out ulong id)) JoinLobby(id);
            }
        }

        private bool IsAllowedMember(ulong id, int accepted, bool duplicate)
        {
            // Query native membership at authentication time, not a client-supplied claim.
            return !tearingDown && steam.IsReady && Lobby != null && Lobby.IsOwner
                && Lobby.OwnerId == originalOwner && Lobby.ContainsMember(id)
                && SessionRules.CanAdmit(id, steam.UserId, Lobby.OwnerId, Lobby.Members, accepted, duplicate);
        }

        private void Update()
        {
            if (Lobby == null || !steam.IsReady || tearingDown) return;
            Lobby.Tick();
            if (!Lobby.InLobby)
            {
                ResetReadyStateIfNeeded();
                return;
            }
            if (Lobby.LobbyId != observedLobby)
            {
                observedLobby = Lobby.LobbyId;
                originalOwner = Lobby.OwnerId;
                lobbyDeadline = Time.unscaledTime + steam.Settings.ConnectionTimeoutSeconds;
            }

            if (originalOwner == 0 || Lobby.OwnerId != originalOwner)
            { EndWithError("Lobby owner ayrıldı veya değişti. Host migration bu milestone'da desteklenmiyor; yeni lobby oluşturun."); return; }
            if (!Lobby.ContainsMember(steam.UserId))
            { EndWithError("Steam lobby üyeliğiniz sonlandı."); return; }
            if (Lobby.HostId != originalOwner || !Lobby.MetadataCompatible())
            { EndWithError("Lobby owner/host kimliği veya ağ protokolü uyuşmuyor."); return; }
            if (session.State == SessionState.Faulted && session.Role == SessionRole.None)
            { EndWithError(session.LastError); return; }

            if (session.Role == SessionRole.None)
            {
                if (Lobby.IsOwner) session.StartHost(steam.UserId);
                else if (Lobby.HostReady) session.StartClient(Lobby.HostId);
                else if (Time.unscaledTime >= lobbyDeadline)
                    EndWithError("Lobby'ye girildi ancak FishNet host hazır olmadı; bağlantı zaman aşımına uğradı.");
            }
            if (Lobby != null && Lobby.IsOwner && session.State == SessionState.Connected
                && session.IsServer && session.IsClient && session.IsAuthenticated && !Lobby.HostReady)
            {
                if (!Lobby.PublishHostReady(true)) EndWithError(Lobby.LastError);
            }

            if (session != null && session.IsAuthenticated && session.IsServer)
            {
                RefreshAuthorityRoster();
            }
            else if (session == null || !session.IsAuthenticated)
            {
                ResetReadyStateIfNeeded();
            }
        }

        public void SubmitLobbyReady(int loadoutHash, bool ready)
        {
            if (tearingDown
                || IsStartingMatch
                || IsSceneOperationInProgress
                || Lobby == null
                || !Lobby.InLobby
                || Lobby.LobbyId == 0
                || session == null
                || !session.IsAuthenticated
                || session.Manager == null
                || !session.Manager.Initialized)
            {
                return;
            }

            SubscribeReadyEvents();
            session.Manager.ClientManager.Broadcast(new LobbyReadyRequestBroadcast
            {
                LobbyId = Lobby.LobbyId,
                LoadoutHash = loadoutHash,
                Ready = ready
            });
        }

        public void NotifyLobbyLoadoutChanged(int loadoutHash)
        {
            SubmitLobbyReady(loadoutHash, false);
        }

        public void CreateLobby()
        {
            if (Lobby == null) { LastError = "Önce Steam'e giriş yapın."; return; }
            LastError = "";
            if (!Lobby.InLobby && !Lobby.IsBusy) session.ClearFailure();
            Lobby.CreateLobby();
        }

        public void JoinLobby(ulong id)
        {
            if (Lobby == null || !steam.IsReady) { LastError = "Önce Steam'e giriş yapın."; return; }
            if (!new CSteamID(id).IsLobby()) { LastError = "Geçerli bir Steam Lobby ID girin."; return; }
            if (Lobby.LobbyId == id) return;
            LeaveLobby();
            LastError = "";
            session.ClearFailure();
            Lobby.JoinLobby(id);
        }

        public bool TryStartOnlineMatch(string arenaSceneName = DefaultArenaSceneName)
        {
            if (string.IsNullOrWhiteSpace(arenaSceneName))
            {
                LastError = "Geçersiz arena sahnesi adı.";
                return false;
            }

            if (!CanStartMatch)
            {
                LastError = "Maçı başlatmak için host olmanız, 2/2 oyuncunun bağlı olması ve iki oyuncunun da hazır olması gerekir.";
                return false;
            }

            if (session == null || session.Manager == null || !session.Manager.Initialized || session.Manager.SceneManager == null)
            {
                LastError = "FishNet SceneManager hazır değil.";
                return false;
            }

            if (!Application.CanStreamedLevelBeLoaded(arenaSceneName))
            {
                LastError = $"Sahne Build Settings içinde bulunamadı: {arenaSceneName}.";
                return false;
            }

            SubscribeSceneEvents();
            LastError = "";
            IsStartingMatch = true;

            if (Lobby != null && Lobby.InLobby && Lobby.IsOwner && steam != null && steam.IsReady)
            {
                SteamMatchmaking.SetLobbyJoinable(new CSteamID(Lobby.LobbyId), false);
            }

            PromoteToPersistentMatchSession();

            var sld = new SceneLoadData(arenaSceneName)
            {
                ReplaceScenes = ReplaceOption.All
            };
            session.Manager.SceneManager.LoadGlobalScenes(sld);
            return true;
        }

        public void LeaveAndDestroyForMenuReturn()
        {
            ActiveOnlineSessionRegistry.Unregister(this);
            IsInMatchScene = false;
            IsStartingMatch = false;
            IsSceneOperationInProgress = false;
            ShutdownSession();
            if (steam != null)
            {
                steam.Shutdown();
            }
            Destroy(gameObject);
        }

        public void LeaveLobby()
        {
            if (tearingDown) return;
            tearingDown = true;
            try
            {
                IsStartingMatch = false;
                IsSceneOperationInProgress = false;
                if (!IsInMatchScene)
                {
                    ActiveOnlineSessionRegistry.Unregister(this);
                }
                if (Lobby != null && Lobby.IsOwner)
                {
                    Lobby.PublishHostReady(false);
                    SteamMatchmaking.SetLobbyJoinable(new CSteamID(Lobby.LobbyId), false);
                }
                session.Stop();
                Lobby?.LeaveLobby();
                observedLobby = originalOwner = 0;
                ResetReadyStateIfNeeded();
            }
            finally { tearingDown = false; }
        }

        private void ResetReadyStateIfNeeded()
        {
            authorityReadyState = default;
            if (LobbyReadyState.LobbyId != 0)
            {
                LobbyReadyState = default;
                LobbyReadyChanged?.Invoke();
            }
        }

        private void SubscribeReadyEvents()
        {
            if (readyEventsSubscribed
                || session == null
                || session.Manager == null
                || !session.Manager.Initialized
                || session.Manager.ServerManager == null
                || session.Manager.ClientManager == null)
            {
                return;
            }

            session.Manager.ServerManager.RegisterBroadcast<LobbyReadyRequestBroadcast>(HandleLobbyReadyRequest, true);
            session.Manager.ClientManager.RegisterBroadcast<LobbyReadyStateBroadcast>(HandleLobbyReadyState);
            session.Manager.ServerManager.OnRemoteConnectionState += HandleRemoteConnectionState;
            readyEventsSubscribed = true;
        }

        private void UnsubscribeReadyEvents()
        {
            if (!readyEventsSubscribed
                || session == null
                || session.Manager == null
                || session.Manager.ServerManager == null
                || session.Manager.ClientManager == null)
            {
                readyEventsSubscribed = false;
                return;
            }

            session.Manager.ServerManager.UnregisterBroadcast<LobbyReadyRequestBroadcast>(HandleLobbyReadyRequest);
            session.Manager.ClientManager.UnregisterBroadcast<LobbyReadyStateBroadcast>(HandleLobbyReadyState);
            session.Manager.ServerManager.OnRemoteConnectionState -= HandleRemoteConnectionState;
            readyEventsSubscribed = false;
        }

        private static bool IsConnectionAuthenticated(NetworkConnection conn)
        {
            return conn != null && conn.IsActive && conn.IsAuthenticated;
        }

        private void ResolveAuthorityConnections(out NetworkConnection hostConn, out NetworkConnection guestConn)
        {
            hostConn = null;
            guestConn = null;
            if (session == null
                || !session.IsServer
                || session.Manager == null
                || !session.Manager.Initialized
                || session.Manager.ServerManager == null
                || session.Manager.ClientManager == null)
            {
                return;
            }

            NetworkConnection localClientConn = session.Manager.ClientManager.Connection;
            if (localClientConn != null
                && session.Manager.ServerManager.Clients.TryGetValue(localClientConn.ClientId, out NetworkConnection serverLocal)
                && IsConnectionAuthenticated(serverLocal))
            {
                hostConn = serverLocal;
            }

            int hostId = hostConn != null ? hostConn.ClientId : -1;
            foreach (NetworkConnection candidate in session.Manager.ServerManager.Clients.Values)
            {
                if (IsConnectionAuthenticated(candidate) && candidate.ClientId != hostId)
                {
                    guestConn = candidate;
                    break;
                }
            }
        }

        private void RefreshAuthorityRoster(bool forcePublish = false)
        {
            if (tearingDown
                || session == null
                || !session.IsServer
                || !session.IsAuthenticated
                || Lobby == null
                || !Lobby.InLobby
                || Lobby.LobbyId == 0)
            {
                return;
            }

            ResolveAuthorityConnections(out NetworkConnection hostConn, out NetworkConnection guestConn);
            int hostId = hostConn != null ? hostConn.ClientId : -1;
            int guestId = guestConn != null ? guestConn.ClientId : -1;

            LobbyReadySnapshot next = SessionRules.ApplyLobbyRosterChange(
                authorityReadyState,
                Lobby.LobbyId,
                hostId,
                guestId);

            if (forcePublish || !next.Equals(authorityReadyState))
            {
                authorityReadyState = next;
                PublishAuthorityReadyState(hostConn, guestConn);
            }
        }

        private void PublishAuthorityReadyState(NetworkConnection hostConn, NetworkConnection guestConn)
        {
            if (session == null || session.Manager == null || !session.Manager.Initialized || session.Manager.ServerManager == null)
            {
                return;
            }

            var msg = new LobbyReadyStateBroadcast
            {
                LobbyId = authorityReadyState.LobbyId,
                HostClientId = authorityReadyState.HostClientId,
                GuestClientId = authorityReadyState.GuestClientId,
                HostReady = authorityReadyState.HostReady,
                GuestReady = authorityReadyState.GuestReady,
                HostLoadoutHash = authorityReadyState.HostLoadoutHash,
                GuestLoadoutHash = authorityReadyState.GuestLoadoutHash
            };

            if (IsConnectionAuthenticated(hostConn))
            {
                session.Manager.ServerManager.Broadcast(hostConn, msg);
            }

            if (IsConnectionAuthenticated(guestConn))
            {
                session.Manager.ServerManager.Broadcast(guestConn, msg);
            }

            if (!LobbyReadyState.Equals(authorityReadyState))
            {
                LobbyReadyState = authorityReadyState;
                LobbyReadyChanged?.Invoke();
            }
        }

        private void HandleRemoteConnectionState(NetworkConnection conn, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState != RemoteConnectionState.Stopped || IsInMatchScene || IsStartingMatch)
            {
                return;
            }

            RefreshAuthorityRoster();
        }

        private void HandleLobbyReadyRequest(NetworkConnection sender, LobbyReadyRequestBroadcast req, Channel channel)
        {
            if (!IsConnectionAuthenticated(sender)
                || session == null
                || !session.IsServer
                || Lobby == null
                || !Lobby.InLobby
                || Lobby.LobbyId == 0)
            {
                return;
            }

            RefreshAuthorityRoster();

            LobbyReadySnapshot next = SessionRules.ApplyLobbyReadyRequest(
                authorityReadyState,
                Lobby.LobbyId,
                sender.ClientId,
                req.LobbyId,
                req.LoadoutHash,
                req.Ready,
                IsStartingMatch || IsInMatchScene);

            if (!next.Equals(authorityReadyState))
            {
                authorityReadyState = next;
                ResolveAuthorityConnections(out NetworkConnection hostConn, out NetworkConnection guestConn);
                PublishAuthorityReadyState(hostConn, guestConn);
            }
        }

        private void HandleLobbyReadyState(LobbyReadyStateBroadcast msg, Channel channel)
        {
            if (Lobby == null || !Lobby.InLobby || msg.LobbyId == 0 || msg.LobbyId != Lobby.LobbyId)
            {
                return;
            }

            var next = new LobbyReadySnapshot(
                msg.LobbyId,
                msg.HostClientId,
                msg.GuestClientId,
                msg.HostReady,
                msg.GuestReady,
                msg.HostLoadoutHash,
                msg.GuestLoadoutHash);

            if (!next.Equals(LobbyReadyState))
            {
                LobbyReadyState = next;
                LobbyReadyChanged?.Invoke();
            }
        }

        private void EndWithError(string error)
        {
            LastError = error;
            LeaveLobby();
            Debug.LogWarning("[M0-A] " + error);
        }

        public void ShutdownSession()
        {
            LeaveLobby();
            if (Lobby == null) return;
            Lobby.JoinRequested -= JoinLobby;
            Lobby.Dispose();
            Lobby = null;
        }

        private void PromoteToPersistentMatchSession()
        {
            if (!promotedToDontDestroy)
            {
                if (transform.parent != null)
                {
                    transform.SetParent(null);
                }
                DontDestroyOnLoad(gameObject);
                promotedToDontDestroy = true;
            }

            IsInMatchScene = true;
            ActiveOnlineSessionRegistry.Register(this);
        }

        private void SubscribeSceneEvents()
        {
            if (sceneEventsSubscribed || session == null || session.Manager == null || !session.Manager.Initialized || session.Manager.SceneManager == null)
            {
                return;
            }

            session.Manager.SceneManager.OnLoadStart += HandleSceneLoadStart;
            session.Manager.SceneManager.OnLoadEnd += HandleSceneLoadEnd;
            session.Manager.SceneManager.OnUnloadStart += HandleSceneUnloadStart;
            session.Manager.SceneManager.OnUnloadEnd += HandleSceneUnloadEnd;
            sceneEventsSubscribed = true;
        }

        private void UnsubscribeSceneEvents()
        {
            if (!sceneEventsSubscribed || session == null || session.Manager == null || session.Manager.SceneManager == null)
            {
                sceneEventsSubscribed = false;
                return;
            }

            session.Manager.SceneManager.OnLoadStart -= HandleSceneLoadStart;
            session.Manager.SceneManager.OnLoadEnd -= HandleSceneLoadEnd;
            session.Manager.SceneManager.OnUnloadStart -= HandleSceneUnloadStart;
            session.Manager.SceneManager.OnUnloadEnd -= HandleSceneUnloadEnd;
            sceneEventsSubscribed = false;
        }

        private void HandleSceneLoadStart(SceneLoadStartEventArgs args)
        {
            IsSceneOperationInProgress = true;
            SceneLookupData[] lookups = args.QueueData?.SceneLoadData?.SceneLookupDatas;
            if (lookups == null || lookups.Length == 0)
            {
                return;
            }

            for (int i = 0; i < lookups.Length; i++)
            {
                SceneLookupData lookup = lookups[i];
                string rawName = lookup != null && !string.IsNullOrWhiteSpace(lookup.FullNameOnly)
                    ? lookup.FullNameOnly
                    : lookup?.FullName;
                if (IsMatchSceneName(rawName))
                {
                    PromoteToPersistentMatchSession();
                    return;
                }
            }
        }

        private void HandleSceneLoadEnd(SceneLoadEndEventArgs args)
        {
            IsSceneOperationInProgress = false;
            IsStartingMatch = false;
            string activeName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (string.Equals(activeName, "NetworkTest", StringComparison.OrdinalIgnoreCase)
                || string.Equals(activeName, "MainMenu", StringComparison.OrdinalIgnoreCase))
            {
                IsInMatchScene = false;
                ActiveOnlineSessionRegistry.Unregister(this);
            }
        }

        private void HandleSceneUnloadStart(SceneUnloadStartEventArgs args)
        {
            IsSceneOperationInProgress = true;
        }

        private void HandleSceneUnloadEnd(SceneUnloadEndEventArgs args)
        {
            IsSceneOperationInProgress = false;
        }

        private static bool IsMatchSceneName(string rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName))
            {
                return false;
            }

            return !rawName.EndsWith("NetworkTest", StringComparison.OrdinalIgnoreCase)
                && !rawName.EndsWith("NetworkTest.unity", StringComparison.OrdinalIgnoreCase)
                && !rawName.EndsWith("MainMenu", StringComparison.OrdinalIgnoreCase)
                && !rawName.EndsWith("MainMenu.unity", StringComparison.OrdinalIgnoreCase);
        }

        private void OnDestroy()
        {
            ActiveOnlineSessionRegistry.Unregister(this);
            UnsubscribeReadyEvents();
            UnsubscribeSceneEvents();
            ShutdownSession();
            if (steam == null) return;
            steam.Changed -= OnSteamChanged;
            steam.BeforeShutdown -= ShutdownSession;
        }
    }
}
