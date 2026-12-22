using System.Collections.Generic;
using FishNet.Broadcast;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using PirateGame.Gameplay.Buildings;

namespace PirateGame.Gameplay.Terrain
{
    public enum BuildingPhase : byte { Grounded, Falling, Destroyed, Settling }

    public struct BuildingSnapshot : IBroadcast
    {
        public string Match;
        public int Building, Serial, TerrainSequence;
        public Vector3 Position;
        public Quaternion Rotation;
        public BuildingPhase Phase;
        public DestructionReason Reason;
        public int SourceTerrain, SourceRevision;
    }

    // A scene-local replica keeps the most recent complete pose until its terrain exists.
    internal sealed class BuildingReplica
    {
        internal BuildingSnapshot Latest { get; private set; }
        internal bool Offer(BuildingSnapshot value, string match, int id)
        {
            if (value.Match != match || value.Building != id || value.Serial <= Latest.Serial ||
                value.TerrainSequence < Latest.TerrainSequence || Latest.Phase == BuildingPhase.Destroyed)
                return false;
            Latest = value;
            return true;
        }
        internal bool CanPresent(int terrainSequence) => Latest.Serial > 0 && Latest.TerrainSequence <= terrainSequence;
    }

    [DisallowMultipleComponent, RequireComponent(typeof(SpriteRenderer))]
    public sealed class BuildingActor : MonoBehaviour
    {
        public int BuildingId { get; private set; }
        public BuildingPhase Phase { get; private set; }

        public BuildingDestruction? Destruction { get; private set; }
        public event System.Action<BuildingDestruction> Destroyed;
        static readonly Dictionary<(int scene, int id), BuildingActor> active = new();
        // A retired actor stays scene-owned until unload; its ID cannot be reassigned to a live actor.
        static readonly HashSet<(int scene, int id)> retired = new();
        (int scene, int id) key;
        bool registered, listening;
        DestructibleTerrain sourceField;

        internal static bool IsRegistered(int scene, int id) => active.ContainsKey((scene,id));

        bool Register(int id)
        {
            key = (gameObject.scene.handle,id);
            if (id < 1 || retired.Contains(key) || !active.TryAdd(key,this))
            {
                Debug.LogError($"[Building] Invalid or duplicate building ID {id}");
                gameObject.SetActive(false);
                return false;
            }
            BuildingId = id;
            registered = true;
            return true;
        }

        BuildingSupport simulation;
        BattleLaunchService battle;
        NetworkManager manager;
        TerrainSync terrain;
        string match;
        int guestId, serial, sentTerrain;
        BuildingPhase sentPhase;
        Vector3 sentPosition;
        Quaternion sentRotation;
        float nextSample;
        bool online, server, floatingLocal;
        readonly BuildingReplica replica = new();

        // IDs for manually placed local prototype buildings are separate
        // from the low IDs used by the development actors.
        static int nextLocalId = 10000;

        internal bool InitializeFloatingPlacement()
        {
            if (!BattleSessionBootstrap.CanSimulateGameplay(gameObject.scene) || registered || Destruction.HasValue)
                return false;
            if (!Register(nextLocalId++)) return false;
            match = $"scene-{key.scene}";
            floatingLocal = true;
            return true;
        }

        public bool InitializeLocalPlacement(DestructibleTerrain source,
            DestructibleTerrain[] others, float gravity = 9.81f, float killY = -6.5f)
            => InitializeGroundPlacement(source, others, null, gravity, killY);

        internal bool InitializeGroundPlacement(DestructibleTerrain source, DestructibleTerrain[] others,
            BuildingGroundPose? pose, float gravity = 9.81f, float killY = -6.5f)
        {
            if (!BattleSessionBootstrap.CanSimulateGameplay(gameObject.scene) ||
                registered || Destruction.HasValue || simulation ||
                source == null || source.Mask == null || source.Topology == null ||
                source.gameObject.scene != gameObject.scene)
                return false;

            int scene = gameObject.scene.handle;
            while (active.ContainsKey((scene, nextLocalId)) ||
                   retired.Contains((scene, nextLocalId)))
                nextLocalId++;

            Initialize(nextLocalId++, source, others, gravity, killY, null, pose);
            return registered && simulation != null && simulation.Initialized;
        }

        internal bool InitializeOnlinePlacement(int id, DestructibleTerrain source,
            DestructibleTerrain[] others, BattleLaunchService launch, BuildingGroundPose? pose)
        {
            Initialize(id,source,others,9.81f,-6.5f,launch,pose);
            return registered && (!server || floatingLocal || simulation && simulation.Initialized);
        }

        internal void Initialize(int id, DestructibleTerrain source, DestructibleTerrain[] others,
            float gravity, float killY, BattleLaunchService session, BuildingGroundPose? pose = null)
        {
            sourceField = source;
            battle = session;
            online = session && session.Context?.Mode == BattleMode.OnlinePvP;
            if (online)
            {
                manager = session.network.Session.Manager;
                terrain = source ? source.Sync : BattleSessionBootstrap.OnlineFor(gameObject.scene)?.Journal;
                match = session.Context.MatchId;
                guestId = session.Context.RedPlayerId;
                server = manager.IsServerStarted;
                if (!server)
                {
                    InitializeReplica(id, match);
                    if (!registered) return;
                    listening = true;
                    manager.ClientManager.RegisterBroadcast<BuildingSnapshot>(Receive);
                    return;
                }
            }
            if (!Register(id)) return;
            if (!online) match = $"scene-{key.scene}";
            if (!source && online) { floatingLocal = true; return; }
            simulation = gameObject.AddComponent<BuildingSupport>();
            simulation.Initialize(source, others, gravity, killY, pose);
        }

        internal void InitializeReplica(int id, string matchId)
        {
            if (!Register(id)) return;
            match = matchId;
            GetComponent<SpriteRenderer>().enabled = false;
        }

        internal void Receive(BuildingSnapshot snapshot, Channel channel)
        {
            if (!registered || server || simulation) return;
            if (replica.Offer(snapshot, match, BuildingId)) TraceTransition(snapshot);
        }

        void LateUpdate()
        {
            if (!registered || Destruction.HasValue) return;
            if (online && (!battle.IsActive || !terrain || !terrain.Verified)) return;
            if (online && !server)
            {
                PresentReplica(terrain.AppliedSequence);
            }
            else
            {
                if (!floatingLocal && (!simulation || !simulation.Initialized)) return;
                if (simulation) Phase = simulation.Phase;
                if (online) Publish();
            }
        }

        internal void PresentReplica(int sequence)
        {
            if (!registered || !replica.CanPresent(sequence)) return;
            var pose = replica.Latest;
            if (pose.Phase == BuildingPhase.Destroyed)
            {
                Complete(pose);
                return;
            }
            Phase = pose.Phase;
            var pos = pose.Position;
            if (Phase == BuildingPhase.Falling)
                pos.y = Mathf.Lerp(transform.position.y, pos.y, 1f - Mathf.Exp(-24f * Time.deltaTime));
            BuildingGroundPose.Apply(transform, pos, pose.Rotation);
            GetComponent<SpriteRenderer>().enabled = true;
        }

        public bool TryDestroy(DestructionReason reason)
        {
            if (BattleMatch.IsStopped(gameObject.scene) || !registered || Destruction.HasValue ||
                (!floatingLocal && (!simulation || !simulation.Initialized)) ||
                reason == DestructionReason.None || !System.Enum.IsDefined(typeof(DestructionReason),reason) ||
                (battle && !battle.IsAuthority) || (online && (!server || !terrain || !terrain.Verified || !BattleSessionBootstrap.CanSimulateGameplay(gameObject.scene)))) return false;
            var final = new BuildingSnapshot {
                Match = match, Building = BuildingId, Serial = ++serial,
                TerrainSequence = online ? terrain.AppliedSequence : 0,
                SourceTerrain = sourceField ? sourceField.TerrainId : 0, SourceRevision = sourceField ? sourceField.Topology.Revision : 0,
                Phase = BuildingPhase.Destroyed, Reason = reason, Position = transform.position, Rotation = transform.rotation
            };
            if (online)
            {
                if (!manager.ServerManager.Clients.TryGetValue(guestId, out var peer) ||
                    !peer.IsAuthenticated || !peer.IsActive || !peer.Scenes.Contains(gameObject.scene))
                { battle.RequestLeave(); return false; }
                manager.ServerManager.Broadcast(peer, final, true, Channel.Reliable);
            }
            Complete(final);
            return true;
        }

        void Complete(BuildingSnapshot final)
        {
            if (!registered || Destruction.HasValue || final.Match != match || final.Building != BuildingId) return;
            Phase = BuildingPhase.Destroyed;
            var notification = new BuildingDestruction(final);
            Destruction = notification;
            retired.Add(key);
            transform.SetPositionAndRotation(final.Position,final.Rotation);
            var baseFootprint = GetComponent<BuildingFootprint>();
            if (final.Reason is not (DestructionReason.WaterDeath or DestructionReason.Sold or DestructionReason.DevelopmentTest))
            {
                bool floating = baseFootprint && baseFootprint.IsFloating;
                BattleEffects.Play(gameObject.scene, floating ? BattleEffects.Cue.BalloonBurst : BattleEffects.Cue.Demolition, final.Position);
                if (final.Reason != DestructionReason.WorldKillBoundary)
                    BattleViewport.RequestShake(gameObject.scene, floating ? BattleViewport.Shake.Medium : BattleViewport.Shake.Strong);
            }
            if (final.Reason == DestructionReason.WaterDeath && GetComponentInChildren<WaterDeathPoint>() is { } point &&
                SeaLevel.FindIn(gameObject.scene) is { } sea && baseFootprint)
                sea.ShowImpact(point.transform.position, baseFootprint.HalfSize.x * 2f);
            if (simulation) simulation.StopForDestruction();
            foreach (var collider in GetComponentsInChildren<Collider2D>(true)) collider.enabled = false;
            Release();
            gameObject.SetActive(false);
            Debug.Log($"[Building E3] match={match} id={BuildingId} reason={final.Reason} position={final.Position:F6} terrain={final.TerrainSequence} source={final.SourceTerrain} revision={final.SourceRevision}");
            var listeners = Destroyed;
            Destroyed = null;
            listeners?.Invoke(notification);
            if (TryGetComponent<BuildingConstruction>(out _)) Destroy(gameObject);
        }

        void Publish()
        {
            var pos = transform.position;
            var rotation = transform.rotation;
            int revision = terrain.AppliedSequence;
            if (serial > 0 && Phase == sentPhase && revision == sentTerrain &&
                (pos.Equals(sentPosition) && rotation.Equals(sentRotation) || Time.unscaledTime < nextSample)) return;
            if (!manager.ServerManager.Clients.TryGetValue(guestId, out var guest) ||
                !guest.IsAuthenticated || !guest.IsActive || !guest.Scenes.Contains(gameObject.scene)) return;
            var snapshot = new BuildingSnapshot {
                Match = match, Building = BuildingId, Serial = ++serial, TerrainSequence = revision,
                Position = pos, Rotation = rotation, Phase = Phase,
                SourceTerrain = sourceField ? sourceField.TerrainId : 0,
                SourceRevision = sourceField ? sourceField.Topology.Revision : 0
            };
            TraceTransition(snapshot);
            manager.ServerManager.Broadcast(guest, snapshot, true, Channel.Reliable);
            nextSample = Time.unscaledTime + .05f;
            sentPhase = Phase;
            sentPosition = pos;
            sentRotation = rotation;
            sentTerrain = revision;
        }

        BuildingPhase? loggedPhase;
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD"), System.Diagnostics.Conditional("UNITY_EDITOR")]
        void TraceTransition(BuildingSnapshot value)
        {
            if (loggedPhase == value.Phase) return;
            loggedPhase = value.Phase;
            Debug.Log($"[Building E2] match={value.Match} id={value.Building} serial={value.Serial} terrain={value.TerrainSequence} {value.Phase} position={value.Position:F6} rotation={value.Rotation:F6}");
        }

        void OnDestroy()
        {
            Release();
            if (Destruction.HasValue) retired.Remove(key);
        }

        void Release()
        {
            if (registered) active.Remove(key);
            registered = false;
            if (listening && manager) manager.ClientManager.UnregisterBroadcast<BuildingSnapshot>(Receive);
            listening = false;
        }
    }
}
