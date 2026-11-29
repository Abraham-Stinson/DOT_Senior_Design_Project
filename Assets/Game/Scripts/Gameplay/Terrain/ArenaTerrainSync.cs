using System;
using System.Collections.Generic;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using Game.Core;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// Server-authoritative FishNet coordinator replicating deterministic <see cref="DestructibleTerrain"/>
    /// crater cuts across Host and Clients with initial and per-cut checksum verification.
    /// </summary>
    public sealed class ArenaTerrainSync : NetworkBehaviour
    {
        private readonly SyncVar<uint> _initialChecksum = new();
        private readonly SortedDictionary<int, DestructibleTerrain> _fields = new();

        private bool _explicitFieldsBound;
        private int _sequence;
        private int _lastRequest;

        public static Func<ArenaTerrainSync, DestructibleTerrain[]> TestFieldResolver;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTestHooks()
        {
            TestFieldResolver = null;
        }

        public uint InitialChecksum => _initialChecksum.Value;
        public int AppliedSequence => _sequence;
        public bool IsChecksumVerified { get; private set; }
        public bool HasDesyncError { get; private set; }

        public event Action<TerrainCommitRecord> CutApplied;

        private void Awake()
        {
            _initialChecksum.OnChange += HandleInitialChecksumChanged;
        }

        private void OnDestroy()
        {
            _initialChecksum.OnChange -= HandleInitialChecksumChanged;
        }

        public void BindFieldsForTest(params DestructibleTerrain[] fields)
        {
            _fields.Clear();
            _explicitFieldsBound = true;
            if (fields == null)
            {
                return;
            }

            for (int i = 0; i < fields.Length; i++)
            {
                RegisterField(fields[i]);
            }
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            EnsureFieldsBound();
            _sequence = 0;
            _lastRequest = 0;
            HasDesyncError = false;
            _initialChecksum.Value = ComputeCompositeChecksum();
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            EnsureFieldsBound();
            VerifyInitialChecksum();
            ActiveArenaBootstrapRegistry.FindFor(NetworkManager)?.RegisterReplicatedTerrainSync(this);
        }

        public override void OnStopClient()
        {
            ActiveArenaBootstrapRegistry.FindFor(NetworkManager)?.UnregisterReplicatedTerrainSync(this);
            base.OnStopClient();
        }

        public int CarveCircleWorldServer(Vector2 worldCenter, float worldRadius)
        {
            if (!IsServerInitialized || HasDesyncError || worldRadius <= 0f)
            {
                return 0;
            }

            EnsureFieldsBound();

            int totalRemoved = 0;
            var terrainIds = new List<int>(_fields.Keys);
            for (int i = 0; i < terrainIds.Count; i++)
            {
                if (!_fields.TryGetValue(terrainIds[i], out DestructibleTerrain field) || field == null || !field.isActiveAndEnabled)
                {
                    continue;
                }

                field.EnsureInitialized();
                Bounds bounds = field.WorldBounds;
                float clampedX = Mathf.Clamp(worldCenter.x, bounds.min.x, bounds.max.x);
                float clampedY = Mathf.Clamp(worldCenter.y, bounds.min.y, bounds.max.y);
                float distSq = ((worldCenter.x - clampedX) * (worldCenter.x - clampedX))
                             + ((worldCenter.y - clampedY) * (worldCenter.y - clampedY));
                if (distSq > worldRadius * worldRadius)
                {
                    continue;
                }

                Vector2 origin = field.transform.position;
                int ppu = field.Mask.PixelsPerUnit;
                int centerX = Mathf.Clamp(Mathf.RoundToInt((worldCenter.x - origin.x) * ppu), 0, field.Mask.Width - 1);
                int centerY = Mathf.Clamp(Mathf.RoundToInt((worldCenter.y - origin.y) * ppu), 0, field.Mask.Height - 1);
                int radiusPixels = Mathf.Max(1, Mathf.RoundToInt(worldRadius * ppu));

                totalRemoved += CarveCirclePixelsServer(field.TerrainId, centerX, centerY, radiusPixels);
            }

            return totalRemoved;
        }

        public int CarveCirclePixelsServer(int terrainId, int centerX, int centerY, int radiusPixels)
        {
            if (!IsServerInitialized || HasDesyncError)
            {
                return 0;
            }

            EnsureFieldsBound();
            if (!_fields.TryGetValue(terrainId, out DestructibleTerrain field) || field == null)
            {
                return 0;
            }

            field.EnsureInitialized();
            var request = new TerrainCutRequest
            {
                TerrainId = terrainId,
                X = centerX,
                Y = centerY,
                Radius = radiusPixels,
                RequestId = _lastRequest + 1
            };

            int removed = TerrainJournal.Commit(
                field.TerrainId,
                field.Mask,
                field.Topology,
                request,
                field.ApplyCutInternal,
                ref _lastRequest,
                ref _sequence,
                out TerrainCommitRecord record);

            if (removed <= 0)
            {
                return 0;
            }

            CutApplied?.Invoke(record);
            ApplyCommittedCutObserversRpc(
                record.Cut.TerrainId,
                record.Cut.X,
                record.Cut.Y,
                record.Cut.Radius,
                record.Sequence,
                record.Revision,
                record.Checksum);
            return removed;
        }

        [ObserversRpc]
        private void ApplyCommittedCutObserversRpc(
            int terrainId,
            int centerX,
            int centerY,
            int radiusPixels,
            int sequence,
            int revision,
            uint checksum)
        {
            if (IsServerInitialized || HasDesyncError)
            {
                return;
            }

            EnsureFieldsBound();
            if (!_fields.TryGetValue(terrainId, out DestructibleTerrain field) || field == null)
            {
                HasDesyncError = true;
                IsChecksumVerified = false;
                Debug.LogWarning($"[TerrainSync] Missing terrain field {terrainId} while replaying seq={sequence}.");
                return;
            }

            field.EnsureInitialized();
            var record = new TerrainCommitRecord
            {
                Cut = new TerrainCutRequest
                {
                    TerrainId = terrainId,
                    X = centerX,
                    Y = centerY,
                    Radius = radiusPixels,
                    RequestId = sequence
                },
                Sequence = sequence,
                Revision = revision,
                Checksum = checksum
            };

            if (!TerrainJournal.Replay(
                field.TerrainId,
                field.Mask,
                field.Topology,
                record,
                field.ApplyCutInternal,
                ref _sequence))
            {
                HasDesyncError = true;
                IsChecksumVerified = false;
                Debug.LogWarning($"[TerrainSync] Checksum or revision mismatch at seq={sequence} (expected=0x{checksum:X8}, actual=0x{field.Mask.Checksum():X8}).");
                return;
            }

            CutApplied?.Invoke(record);
        }

        private void HandleInitialChecksumChanged(uint prev, uint next, bool asServer)
        {
            if (asServer)
            {
                return;
            }

            VerifyInitialChecksum();
        }

        private void VerifyInitialChecksum()
        {
            if (_fields.Count == 0 || _initialChecksum.Value == 0)
            {
                IsChecksumVerified = false;
                return;
            }

            uint localChecksum = ComputeCompositeChecksum();
            IsChecksumVerified = !HasDesyncError && localChecksum == _initialChecksum.Value;
            if (!IsChecksumVerified && !HasDesyncError)
            {
                HasDesyncError = true;
                Debug.LogWarning($"[TerrainSync] Initial terrain checksum mismatch (server=0x{_initialChecksum.Value:X8}, local=0x{localChecksum:X8}).");
            }
        }

        private void EnsureFieldsBound()
        {
            if (_explicitFieldsBound)
            {
                return;
            }

            if (TestFieldResolver != null)
            {
                DestructibleTerrain[] resolved = TestFieldResolver.Invoke(this);
                if (resolved != null && resolved.Length > 0)
                {
                    _fields.Clear();
                    for (int i = 0; i < resolved.Length; i++)
                    {
                        RegisterField(resolved[i]);
                    }
                    return;
                }
            }

            _fields.Clear();
            GameObject[] roots = gameObject.scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                DestructibleTerrain[] found = roots[r].GetComponentsInChildren<DestructibleTerrain>(true);
                for (int i = 0; i < found.Length; i++)
                {
                    RegisterField(found[i]);
                }
            }

            if (_fields.Count == 0)
            {
                for (int i = 0; i < DestructibleTerrain.ActiveTerrains.Count; i++)
                {
                    RegisterField(DestructibleTerrain.ActiveTerrains[i]);
                }
            }
        }

        private void RegisterField(DestructibleTerrain field)
        {
            if (field == null || !field.isActiveAndEnabled)
            {
                return;
            }

            field.EnsureInitialized();
            if (!_fields.TryAdd(field.TerrainId, field))
            {
                Debug.LogWarning($"[TerrainSync] Duplicate TerrainId {field.TerrainId} skipped.");
            }
        }

        private uint ComputeCompositeChecksum()
        {
            if (_fields.Count == 0)
            {
                return 0u;
            }

            uint hash = 2166136261u;
            foreach (KeyValuePair<int, DestructibleTerrain> pair in _fields)
            {
                DestructibleTerrain field = pair.Value;
                if (field == null)
                {
                    continue;
                }

                field.EnsureInitialized();
                hash = Mix(hash, (uint)pair.Key);
                hash = Mix(hash, field.Mask.Checksum());
                hash = Mix(hash, (uint)field.Topology.Revision);
                hash = Mix(hash, (uint)field.MinimumComponentPixels);
            }

            return hash == 0u ? 1u : hash;
        }

        private static uint Mix(uint hash, uint value) => unchecked((hash ^ value) * 16777619u);
    }
}
