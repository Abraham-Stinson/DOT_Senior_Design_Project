using System.Collections.Generic;
using System.Linq;
using FishNet.Broadcast;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;

namespace PirateGame.Gameplay.Terrain
{
    public struct TerrainHello : IBroadcast
    {
        public string Match;
        public uint Initial;
    }

    public struct TerrainCut : IBroadcast
    {
        public string Match;
        public int Terrain, X, Y, Radius, Request;
    }

    public struct TerrainCommit : IBroadcast
    {
        public TerrainCut Cut;
        public int Sequence, Revision;
        public uint Checksum;
    }

    // One instance per online battle scene. Only the remote seat receives replicated cuts.
    public sealed class TerrainSync : MonoBehaviour
    {
        BattleLaunchService launch;
        NetworkManager manager;
        BattleLaunchContext context;
        readonly SortedDictionary<int, DestructibleTerrain> fields = new();
        bool ready, sentHello, closed;
        float deadline;
        uint initial;
        int sequence, localRequest, hostRequest;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        int guestRequest;
#endif

        internal int AppliedSequence => sequence;
        internal bool Verified => ready && !closed;

        internal void Bind(BattleLaunchService service)
        {
            launch = service;
            context = service.Context;
            manager = service.network.Session.Manager;
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var field in root.GetComponentsInChildren<DestructibleTerrain>(true))
                {
                    field.Sync = this;
                    if (!field.isActiveAndEnabled) continue;
                    if (field.TerrainId <= 0 || !fields.TryAdd(field.TerrainId, field)) Abort();
                }
            manager.ServerManager.RegisterBroadcast<TerrainHello>(Hello);
            manager.ServerManager.RegisterBroadcast<TerrainCut>(Receive);
            manager.ClientManager.RegisterBroadcast<TerrainHello>(Open);
            manager.ClientManager.RegisterBroadcast<TerrainCommit>(Replay);
        }

        void Start()
        {
            if (fields.Count == 0) { Abort(); return; }
            initial = 2166136261u;
            foreach (var pair in fields)
            {
                initial = Mix(initial, (uint)pair.Key);
                initial = Mix(initial, pair.Value.Mask.Checksum());
                initial = Mix(initial, (uint)pair.Value.Topology.Revision);
                initial = Mix(initial, (uint)pair.Value.MinimumComponentPixels);
            }
            deadline = Time.unscaledTime + 45f;
        }

        static uint Mix(uint hash, uint value) => unchecked((hash ^ value) * 16777619u);

        void Update()
        {
            if (closed || ready || !launch.IsActive) return;
            if (Time.unscaledTime > deadline) { Abort(); return; }
            if (manager.IsServerStarted || sentHello) return;
            sentHello = true;
            manager.ClientManager.Broadcast(new TerrainHello { Match = context.MatchId, Initial = initial }, Channel.Reliable);
        }

        internal bool Member(NetworkConnection peer, int seat) =>
            peer != null && peer.IsActive && peer.IsAuthenticated && peer.ClientId == seat &&
            peer.Scenes.Contains(gameObject.scene) && manager.ServerManager.Clients.TryGetValue(seat, out var current) &&
            ReferenceEquals(peer, current);

        void Hello(NetworkConnection peer, TerrainHello hello, Channel channel)
        {
            if (closed || ready || hello.Match != context.MatchId || !Member(peer, context.RedPlayerId)) return;
            if (hello.Initial != initial) { Abort(); return; }
            ready = true;
            manager.ServerManager.Broadcast(peer, hello, true, Channel.Reliable);
            Debug.Log($"[Terrain E1] Ready {context.MatchId} checksum={initial:X8}");
        }

        void Open(TerrainHello hello, Channel channel)
        {
            if (manager.IsServerStarted || closed || hello.Match != context.MatchId) return;
            if (!sentHello || hello.Initial != initial) { Abort(); return; }
            ready = true;
            Debug.Log($"[Terrain E1] Ready {context.MatchId} checksum={initial:X8}");
        }

        internal int Submit(int terrain, int x, int y, int radius)
        {
            if (!ready || closed || !launch.IsActive) return 0;
            var cut = new TerrainCut { Match = context.MatchId, Terrain = terrain, X = x, Y = y, Radius = radius, Request = ++localRequest };
            if (manager.IsServerStarted)
            {
                if (manager.ServerManager.Clients.TryGetValue(context.BluePlayerId, out var host) && Member(host, context.BluePlayerId))
                    return Accept(cut, ref hostRequest);
                return 0;
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (GameplayDebugTools.Enabled) manager.ClientManager.Broadcast(cut, Channel.Reliable);
#endif
            return 0;
        }

        void Receive(NetworkConnection peer, TerrainCut cut, Channel channel)
        {
            // E1 only has development input. Future gameplay must authorize its own action.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (GameplayDebugTools.Enabled && Member(peer, context.RedPlayerId)) Accept(cut, ref guestRequest);
#endif
        }

        int Accept(TerrainCut cut, ref int lastRequest)
        {
            if (closed || !ready || !launch.IsAuthority || !BattleSessionBootstrap.CanSimulateGameplay(gameObject.scene) || cut.Match != context.MatchId ||
                cut.Request <= lastRequest || !Valid(cut, out var field)) return 0;
            if (!manager.ServerManager.Clients.TryGetValue(context.RedPlayerId, out var remote) || !Member(remote, context.RedPlayerId)) return 0;
            int removed = TerrainJournal.Commit(field, cut, ref lastRequest, ref sequence, out var message);
            if (removed == 0) return 0;
            manager.ServerManager.Broadcast(remote, message, true, Channel.Reliable);
            Trace(message);
            return removed;
        }

        bool Valid(TerrainCut cut, out DestructibleTerrain field) =>
            fields.TryGetValue(cut.Terrain, out field) && TerrainJournal.Valid(field, cut);

        void Replay(TerrainCommit message, Channel channel)
        {
            var cut = message.Cut;
            if (closed || cut.Match != context.MatchId || manager.IsServerStarted || message.Sequence <= sequence) return;
            if (!ready || !Valid(cut, out var field) || !TerrainJournal.Replay(field, message, ref sequence))
            { Abort(); return; }
            Trace(message);
        }

        static void Trace(TerrainCommit m) => Debug.Log($"[Terrain E1] match={m.Cut.Match} seq={m.Sequence} terrain={m.Cut.Terrain} revision={m.Revision} checksum={m.Checksum:X8}");

        void Abort()
        {
            closed = true;
            Debug.LogWarning("[Terrain E1] Terrain verification failed. Leaving match.");
            launch.RequestLeave("Terrain synchronization failed. Create or join another lobby.");
        }

        void OnDestroy()
        {
            if (!manager) return;
            manager.ServerManager.UnregisterBroadcast<TerrainHello>(Hello);
            manager.ServerManager.UnregisterBroadcast<TerrainCut>(Receive);
            manager.ClientManager.UnregisterBroadcast<TerrainHello>(Open);
            manager.ClientManager.UnregisterBroadcast<TerrainCommit>(Replay);
        }
    }
}
