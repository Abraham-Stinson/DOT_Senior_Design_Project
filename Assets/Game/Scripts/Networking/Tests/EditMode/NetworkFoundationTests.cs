using System.Reflection;
using FishNet.Transporting;
using NUnit.Framework;
using PirateGame.Networking.Editor;
using Steamworks;

namespace PirateGame.Networking.Tests
{
    public sealed class NetworkFoundationTests
    {
        private readonly LobbyMember[] members = { new(10, "Host"), new(20, "Client") };

        [TestCase(20ul, 10ul, 10ul, 1, false, true)]
        [TestCase(30ul, 10ul, 10ul, 1, false, false)]
        [TestCase(20ul, 10ul, 99ul, 1, false, false)]
        [TestCase(20ul, 10ul, 10ul, 2, false, false)]
        [TestCase(20ul, 10ul, 10ul, 1, true, false)]
        [TestCase(0ul, 10ul, 10ul, 0, false, false)]
        public void AdmissionRejectsUnknownIdentityOwnerChangeDuplicatesAndThirdPlayer(
            ulong peer, ulong host, ulong owner, int accepted, bool duplicate, bool expected)
        {
            Assert.That(SessionRules.CanAdmit(peer, host, owner, members, accepted, duplicate), Is.EqualTo(expected));
        }

        [TestCase("game", "1", true)]
        [TestCase("foreign-game", "1", false)]
        [TestCase("game", "2", false)]
        [TestCase("", "", false)]
        public void SharedApp480LobbiesMustHaveMatchingGameAndProtocol(string game, string protocol, bool expected)
        {
            Assert.That(SessionRules.IsCompatible(game, protocol, SessionRules.TransportProtocol, "game", 1), Is.EqualTo(expected));
            Assert.That(SessionRules.IsCompatible(game, protocol, "old-transport", "game", 1), Is.False);
        }

        [Test]
        public void GameplayLobbyAcceptsProtocolTwoAndRejectsProtocolOne()
        {
            var settings = UnityEditor.AssetDatabase.LoadAssetAtPath<SteamNetworkSettings>(
                "Assets/Game/Networking/Configuration/SteamNetworkSettings.asset");
            Assert.That(settings, Is.Not.Null);
            Assert.That(settings.ProtocolVersion, Is.EqualTo(2));
            Assert.That(SessionRules.IsCompatible(settings.GameKey, "2", SessionRules.TransportProtocol, settings.GameKey, settings.ProtocolVersion), Is.True);
            Assert.That(SessionRules.IsCompatible(settings.GameKey, "1", SessionRules.TransportProtocol, settings.GameKey, settings.ProtocolVersion), Is.False);
        }

        [Test]
        public void ColdStartInviteRequiresExplicitValidArgument()
        {
            Assert.That(SessionRules.TryReadLobbyArgument(new[] { "game.exe", "+connect_lobby", "123" }, out ulong id), Is.True);
            Assert.That(id, Is.EqualTo(123ul));
            Assert.That(SessionRules.TryReadLobbyArgument(new[] { "+connect_lobby", "invalid" }, out _), Is.False);
            Assert.That(SessionRules.TryReadLobbyArgument(new[] { "+connect_lobby" }, out _), Is.False);
            Assert.That(SessionRules.TryReadLobbyArgument(new[] { "+connect_lobby", "0" }, out _), Is.False);
        }

        [Test]
        public void UnrelatedNativeClientCallbackCannotStartSocket()
        {
            var socket = new FishySteamworks.Client.ClientSocket();
            var callback = new SteamNetConnectionStatusChangedCallback_t
            {
                m_hConn = new HSteamNetConnection(42),
                m_info = new SteamNetConnectionInfo_t { m_eState = ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected }
            };
            typeof(FishySteamworks.Client.ClientSocket).GetMethod("OnLocalConnectionState", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(socket, new object[] { callback });
            var state = typeof(FishySteamworks.CommonSocket).GetMethod("GetLocalConnectionState", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(socket, null);
            Assert.That(state, Is.EqualTo(LocalConnectionState.Stopped));
        }

        [Test]
        public void SerializedFoundationHasExplicitSteamTransportAndAuthenticator()
        {
            Assert.DoesNotThrow(NetworkFoundationEditor.Validate);
        }

        [TestCase(true, true, true, 2, 2, true, true, true)]
        [TestCase(false, true, true, 2, 2, true, true, false)]
        [TestCase(true, false, true, 2, 2, true, true, false)]
        [TestCase(true, true, false, 2, 2, true, true, false)]
        [TestCase(true, true, true, 1, 2, true, true, false)]
        [TestCase(true, true, true, 2, 1, true, true, false)]
        [TestCase(true, true, true, 2, 2, false, true, false)]
        [TestCase(true, true, true, 2, 2, true, false, false)]
        public void CanStartOnlineMatchRequiresHostLobbyAuthTwoClientsAndBothReady(
            bool isHost, bool inLobby, bool isAuthenticated, int lobbyMembers, int connectedClients,
            bool hostReady, bool guestReady, bool expected)
        {
            Assert.That(
                SessionRules.CanStartOnlineMatch(
                    isHost,
                    inLobby,
                    isAuthenticated,
                    lobbyMembers,
                    connectedClients,
                    hostReady,
                    guestReady),
                Is.EqualTo(expected));
        }

        [Test]
        public void ComputeLoadoutHashDistinguishesDifferentDecksAndIsNonZero()
        {
            int hashA = SessionRules.ComputeLoadoutHash(new ushort[] { 1, 10, 11, 12, 20 });
            int hashB = SessionRules.ComputeLoadoutHash(new ushort[] { 1, 20, 11, 12, 10 });
            int hashEmpty = SessionRules.ComputeLoadoutHash(null);

            Assert.That(hashA, Is.Not.Zero);
            Assert.That(hashB, Is.Not.Zero);
            Assert.That(hashEmpty, Is.Not.Zero);
            Assert.That(hashA, Is.Not.EqualTo(hashB));
        }

        [Test]
        public void LobbyReadySyncTracksHostAndGuestIndependentlyAndClearsOnLoadoutEdit()
        {
            const ulong lobbyId = 555ul;
            int hostDeckA = SessionRules.ComputeLoadoutHash(new ushort[] { 1, 10, 11, 12, 20 });
            int hostDeckB = SessionRules.ComputeLoadoutHash(new ushort[] { 1, 20, 11, 12, 10 });
            int guestDeck = SessionRules.ComputeLoadoutHash(new ushort[] { 1, 10, 20, 0, 0 });

            LobbyReadySnapshot state = SessionRules.ApplyLobbyRosterChange(default, lobbyId, hostClientId: 0, guestClientId: 3);
            Assert.That(state.HasTwoDistinctSeats, Is.True);
            Assert.That(state.BothReady, Is.False);

            // Initial loadout registration keeps host not ready, then readies up with same deck.
            state = SessionRules.ApplyLobbyReadyRequest(state, lobbyId, 0, lobbyId, hostDeckA, requestedReady: false, matchStarting: false);
            state = SessionRules.ApplyLobbyReadyRequest(state, lobbyId, 0, lobbyId, hostDeckA, requestedReady: true, matchStarting: false);
            Assert.That(state.HostReady, Is.True);
            Assert.That(state.GuestReady, Is.False);

            // Guest readies up independently; now both seats are ready.
            state = SessionRules.ApplyLobbyReadyRequest(state, lobbyId, 3, lobbyId, guestDeck, requestedReady: true, matchStarting: false);
            Assert.That(state.HostReady, Is.True);
            Assert.That(state.GuestReady, Is.True);
            Assert.That(state.BothReady, Is.True);

            // Changing host deck clears ONLY host ready, keeping guest ready intact.
            state = SessionRules.ApplyLobbyReadyRequest(state, lobbyId, 0, lobbyId, hostDeckB, requestedReady: true, matchStarting: false);
            Assert.That(state.HostReady, Is.False);
            Assert.That(state.GuestReady, Is.True);
            Assert.That(state.BothReady, Is.False);
            Assert.That(state.HostLoadoutHash, Is.EqualTo(hostDeckB));
        }

        [Test]
        public void LobbyReadySyncRejectsInvalidLobbyUnknownSenderAndMatchStarting()
        {
            const ulong lobbyId = 777ul;
            int hostDeck = SessionRules.ComputeLoadoutHash(new ushort[] { 1, 10, 11, 12, 20 });
            LobbyReadySnapshot state = SessionRules.ApplyLobbyRosterChange(default, lobbyId, hostClientId: 0, guestClientId: 2);

            LobbyReadySnapshot wrongLobby = SessionRules.ApplyLobbyReadyRequest(state, lobbyId, 0, lobbyId + 1, hostDeck, true, false);
            Assert.That(wrongLobby, Is.EqualTo(state));

            LobbyReadySnapshot unknownSender = SessionRules.ApplyLobbyReadyRequest(state, lobbyId, 99, lobbyId, hostDeck, true, false);
            Assert.That(unknownSender, Is.EqualTo(state));

            LobbyReadySnapshot whileStarting = SessionRules.ApplyLobbyReadyRequest(state, lobbyId, 0, lobbyId, hostDeck, true, matchStarting: true);
            Assert.That(whileStarting, Is.EqualTo(state));
        }

        [Test]
        public void LobbyRosterChangeClearsBothReadyFlagsAndResetsChangedSeatHash()
        {
            const ulong lobbyId = 888ul;
            int hostDeck = SessionRules.ComputeLoadoutHash(new ushort[] { 1, 10, 11, 12, 20 });
            int guestDeck = SessionRules.ComputeLoadoutHash(new ushort[] { 1, 20, 10, 0, 0 });

            LobbyReadySnapshot state = SessionRules.ApplyLobbyRosterChange(default, lobbyId, 0, 2);
            state = SessionRules.ApplyLobbyReadyRequest(state, lobbyId, 0, lobbyId, hostDeck, true, false);
            state = SessionRules.ApplyLobbyReadyRequest(state, lobbyId, 2, lobbyId, guestDeck, true, false);
            Assert.That(state.BothReady, Is.True);

            // Same roster is a no-op.
            Assert.That(SessionRules.ApplyLobbyRosterChange(state, lobbyId, 0, 2), Is.EqualTo(state));

            // Guest leaves or swaps: both ready flags clear and guest hash resets while host hash stays.
            LobbyReadySnapshot guestLeft = SessionRules.ApplyLobbyRosterChange(state, lobbyId, 0, -1);
            Assert.That(guestLeft.HostReady, Is.False);
            Assert.That(guestLeft.GuestReady, Is.False);
            Assert.That(guestLeft.HostLoadoutHash, Is.EqualTo(hostDeck));
            Assert.That(guestLeft.GuestLoadoutHash, Is.Zero);
        }
    }
}
