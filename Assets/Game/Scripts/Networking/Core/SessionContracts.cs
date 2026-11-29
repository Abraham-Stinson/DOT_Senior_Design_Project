using System;
using System.Collections.Generic;

namespace PirateGame.Networking
{
    public enum SessionRole { None, Host, Client }
    public enum SessionState { Offline, Starting, Connecting, Connected, Stopping, Faulted }
    public enum SessionTransportMode { None, SteamOnline, LocalLoopback }

    // Future gameplay consumes this contract; it never needs Steamworks types.
    public interface INetworkSession
    {
        SessionRole Role { get; }
        SessionState State { get; }
        SessionTransportMode TransportMode { get; }
        bool IsServer { get; }
        bool IsClient { get; }
        bool IsAuthenticated { get; }
        bool HasAuthenticatedRemotePeer { get; }
        string LastError { get; }
        event Action Changed;
        bool StartHost(ulong localPlatformId);
        bool StartClient(ulong hostPlatformId);
        bool StartLocalHost();
        void Stop();
    }

    public interface IActiveOnlineSessionBridge
    {
        INetworkSession Session { get; }
        object NetworkManagerObject { get; }
        bool IsActiveOnlineSession { get; }
        void LeaveAndDestroyForMenuReturn();
    }

    public static class ActiveOnlineSessionRegistry
    {
        public static IActiveOnlineSessionBridge Current { get; private set; }

        public static void Register(IActiveOnlineSessionBridge bridge)
        {
            if (bridge != null) Current = bridge;
        }

        public static void Unregister(IActiveOnlineSessionBridge bridge)
        {
            if (ReferenceEquals(Current, bridge)) Current = null;
        }

        public static void Clear()
        {
            Current = null;
        }
    }

    public readonly struct LobbyMember
    {
        public readonly ulong Id;
        public readonly string Name;
        public LobbyMember(ulong id, string name) { Id = id; Name = name; }
    }

    public readonly struct LobbyReadySnapshot : IEquatable<LobbyReadySnapshot>
    {
        public readonly ulong LobbyId;
        public readonly int HostClientId;
        public readonly int GuestClientId;
        public readonly bool HostReady;
        public readonly bool GuestReady;
        public readonly int HostLoadoutHash;
        public readonly int GuestLoadoutHash;

        public LobbyReadySnapshot(
            ulong lobbyId,
            int hostClientId,
            int guestClientId,
            bool hostReady,
            bool guestReady,
            int hostLoadoutHash,
            int guestLoadoutHash)
        {
            LobbyId = lobbyId;
            HostClientId = hostClientId;
            GuestClientId = guestClientId;
            HostReady = hostReady;
            GuestReady = guestReady;
            HostLoadoutHash = hostLoadoutHash;
            GuestLoadoutHash = guestLoadoutHash;
        }

        public bool HasTwoDistinctSeats =>
            LobbyId != 0
            && HostClientId >= 0
            && GuestClientId >= 0
            && HostClientId != GuestClientId;

        public bool BothReady => HasTwoDistinctSeats && HostReady && GuestReady;

        public bool Equals(LobbyReadySnapshot other)
        {
            return LobbyId == other.LobbyId
                && HostClientId == other.HostClientId
                && GuestClientId == other.GuestClientId
                && HostReady == other.HostReady
                && GuestReady == other.GuestReady
                && HostLoadoutHash == other.HostLoadoutHash
                && GuestLoadoutHash == other.GuestLoadoutHash;
        }

        public override bool Equals(object obj)
        {
            return obj is LobbyReadySnapshot other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(
                LobbyId,
                HostClientId,
                GuestClientId,
                HostReady,
                GuestReady,
                HostLoadoutHash,
                GuestLoadoutHash);
        }

        public static bool operator ==(LobbyReadySnapshot left, LobbyReadySnapshot right) => left.Equals(right);
        public static bool operator !=(LobbyReadySnapshot left, LobbyReadySnapshot right) => !left.Equals(right);
    }

    public static class SessionRules
    {
        public const int PlayerLimit = 2; // Includes the host's local client.
        public const string TransportProtocol = "fishnet-4.7.4-fishysteamworks-4.1.1-m0a1";

        public static bool IsCompatible(string game, string protocol, string transport,
            string expectedGame, int expectedProtocol)
        {
            return game == expectedGame && protocol == expectedProtocol.ToString(System.Globalization.CultureInfo.InvariantCulture)
                && transport == TransportProtocol;
        }

        public static bool CanAdmit(ulong peer, ulong localHost, ulong lobbyOwner,
            IReadOnlyList<LobbyMember> members, int alreadyAccepted, bool duplicateIdentity)
        {
            if (peer == 0 || localHost == 0 || localHost != lobbyOwner || duplicateIdentity
                || alreadyAccepted >= PlayerLimit || members.Count > PlayerLimit)
                return false;
            for (int i = 0; i < members.Count; i++)
                if (members[i].Id == peer) return true;
            return false;
        }

        public static bool TryReadLobbyArgument(string[] args, out ulong lobbyId)
        {
            lobbyId = 0;
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "+connect_lobby")
                    return ulong.TryParse(args[i + 1], out lobbyId) && lobbyId != 0;
            return false;
        }

        public static bool IsLoopbackAddress(string address)
        {
            if (string.IsNullOrWhiteSpace(address)) return false;
            string trimmed = address.Trim();
            return string.Equals(trimmed, "127.0.0.1", StringComparison.Ordinal)
                || string.Equals(trimmed, "::1", StringComparison.Ordinal)
                || string.Equals(trimmed, "localhost", StringComparison.OrdinalIgnoreCase);
        }

        public static bool CanAdmitLocalLoopback(string address, int alreadyAccepted)
        {
            return alreadyAccepted == 0 && IsLoopbackAddress(address);
        }

        public static int ComputeLoadoutHash(IReadOnlyList<ushort> cardIds)
        {
            if (cardIds == null || cardIds.Count == 0)
            {
                return 1;
            }

            unchecked
            {
                uint hash = 2166136261u;
                for (int i = 0; i < cardIds.Count; i++)
                {
                    hash = (hash ^ cardIds[i]) * 16777619u;
                }

                int signed = (int)hash;
                return signed == 0 ? 1 : signed;
            }
        }

        public static LobbyReadySnapshot ApplyLobbyRosterChange(
            LobbyReadySnapshot current,
            ulong activeLobbyId,
            int hostClientId,
            int guestClientId)
        {
            if (activeLobbyId == 0)
            {
                return default;
            }

            if (current.LobbyId != activeLobbyId)
            {
                return new LobbyReadySnapshot(
                    activeLobbyId,
                    hostClientId,
                    guestClientId,
                    hostReady: false,
                    guestReady: false,
                    hostLoadoutHash: 0,
                    guestLoadoutHash: 0);
            }

            if (current.HostClientId == hostClientId && current.GuestClientId == guestClientId)
            {
                return current;
            }

            int nextHostHash = current.HostClientId == hostClientId ? current.HostLoadoutHash : 0;
            int nextGuestHash = current.GuestClientId == guestClientId ? current.GuestLoadoutHash : 0;
            return new LobbyReadySnapshot(
                activeLobbyId,
                hostClientId,
                guestClientId,
                hostReady: false,
                guestReady: false,
                nextHostHash,
                nextGuestHash);
        }

        public static LobbyReadySnapshot ApplyLobbyReadyRequest(
            LobbyReadySnapshot current,
            ulong activeLobbyId,
            int senderClientId,
            ulong requestLobbyId,
            int loadoutHash,
            bool requestedReady,
            bool matchStarting)
        {
            if (activeLobbyId == 0
                || requestLobbyId != activeLobbyId
                || matchStarting
                || senderClientId < 0
                || current.LobbyId != activeLobbyId)
            {
                return current;
            }

            if (senderClientId == current.HostClientId)
            {
                bool loadoutChanged = current.HostLoadoutHash != 0 && loadoutHash != 0 && loadoutHash != current.HostLoadoutHash;
                int nextHash = loadoutHash != 0 ? loadoutHash : current.HostLoadoutHash;
                bool nextReady = requestedReady && !loadoutChanged;
                return new LobbyReadySnapshot(
                    current.LobbyId,
                    current.HostClientId,
                    current.GuestClientId,
                    nextReady,
                    current.GuestReady,
                    nextHash,
                    current.GuestLoadoutHash);
            }

            if (senderClientId == current.GuestClientId)
            {
                bool loadoutChanged = current.GuestLoadoutHash != 0 && loadoutHash != 0 && loadoutHash != current.GuestLoadoutHash;
                int nextHash = loadoutHash != 0 ? loadoutHash : current.GuestLoadoutHash;
                bool nextReady = requestedReady && !loadoutChanged;
                return new LobbyReadySnapshot(
                    current.LobbyId,
                    current.HostClientId,
                    current.GuestClientId,
                    current.HostReady,
                    nextReady,
                    current.HostLoadoutHash,
                    nextHash);
            }

            return current;
        }

        public static bool CanStartOnlineMatch(
            bool isHost,
            bool inLobby,
            bool isAuthenticated,
            int lobbyMemberCount,
            int connectedServerClients,
            bool hostReady,
            bool guestReady)
        {
            return isHost
                && inLobby
                && isAuthenticated
                && lobbyMemberCount >= PlayerLimit
                && connectedServerClients >= PlayerLimit
                && hostReady
                && guestReady;
        }
    }
}
