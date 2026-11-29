using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using FishNet.Authenticating;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Client;
using FishNet.Managing.Object;
using FishNet.Managing.Server;
using FishNet.Managing.Timing;
using FishNet.Managing.Transporting;
using FishNet.Object;
using FishNet.Transporting;
using FishNet.Transporting.Tugboat;
using Game.Core;
using Game.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests.PlayMode
{
    public sealed class ArenaDestructibleTerrainTests
    {
        private readonly List<Object> _cleanupObjects = new();
        private readonly List<NetworkManager> _activeManagers = new();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            ArenaTerrainSync.TestFieldResolver = null;
            StructureSupportController.TestServerTerrainResolver = null;
            MatchLaunchConfig.Reset();

            for (int i = _activeManagers.Count - 1; i >= 0; i--)
            {
                NetworkManager nm = _activeManagers[i];
                if (nm == null) continue;
                if (nm.IsClientStarted && nm.ClientManager != null) nm.ClientManager.StopConnection();
                if (nm.IsServerStarted && nm.ServerManager != null) nm.ServerManager.StopConnection(true);
            }
            _activeManagers.Clear();

            yield return null;

            for (int i = _cleanupObjects.Count - 1; i >= 0; i--)
            {
                if (_cleanupObjects[i] != null) Object.Destroy(_cleanupObjects[i]);
            }
            _cleanupObjects.Clear();

            Scene active = SceneManager.GetActiveScene();
            if (active.IsValid() && active.isLoaded && active.name == GameSceneNames.CannonBrawlArena)
            {
                Scene teardown = SceneManager.CreateScene("ArenaTerrainTeardown_" + Guid.NewGuid().ToString("N"));
                SceneManager.SetActiveScene(teardown);
                yield return SceneManager.UnloadSceneAsync(active);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator CannonBrawlArenaLoadsWithDestructibleTerrainProtectedBedrockAndSyncedCarving()
        {
            if (!Application.CanStreamedLevelBeLoaded(GameSceneNames.CannonBrawlArena))
            {
                Assert.Ignore("CannonBrawlArena Build Settings içinde bulunamadı.");
            }

            MatchLaunchConfig.Reset();
            MatchLaunchConfig.SelectMode(MatchMode.LocalPvP);
            MatchLaunchConfig.SetPresetLoadout(0, new ushort[] { 1, 10, 11, 12, 20 });
            MatchLaunchConfig.SetPresetLoadout(1, new ushort[] { 1, 10, 11, 12, 20 });

            yield return SceneManager.LoadSceneAsync(GameSceneNames.CannonBrawlArena, LoadSceneMode.Single);
            yield return null;

            ArenaSessionBootstrap bootstrap = Object.FindFirstObjectByType<ArenaSessionBootstrap>();
            Assert.That(bootstrap, Is.Not.Null);

            yield return Until(
                () => bootstrap.IsMatchInitialized
                      && bootstrap.CurrentPhase == MatchPhase.Playing
                      && bootstrap.TerrainSync != null
                      && bootstrap.TerrainSync.IsChecksumVerified,
                10f,
                "CannonBrawlArena did not initialize ArenaTerrainSync with verified checksum.");

            DestructibleTerrain terrain = Object.FindFirstObjectByType<DestructibleTerrain>();
            TerrainColliderBuilder colliderBuilder = terrain != null ? terrain.GetComponent<TerrainColliderBuilder>() : null;
            Assert.That(terrain, Is.Not.Null, "DestructibleTerrain missing in CannonBrawlArena.");
            Assert.That(colliderBuilder, Is.Not.Null, "TerrainColliderBuilder missing on DestructibleTerrain.");
            Assert.That(colliderBuilder.GeneratedShapeCount, Is.GreaterThan(0));
            Assert.That(terrain.gameObject.layer, Is.EqualTo(LayerMask.NameToLayer("Terrain")));

            ITerrainService service = bootstrap.Context.Terrain;
            Assert.That(service, Is.TypeOf<ArenaGroundTerrainService>());
            Assert.That(service, Is.AssignableTo<IDestructibleTerrainService>());

            Assert.That(service.SampleGroundSurfaceY(-12.5f), Is.EqualTo(-0.5f).Within(0.05f));
            Assert.That(service.SampleGroundSurfaceY(-4.5f), Is.EqualTo(-2.0f).Within(0.05f));
            Assert.That(service.SampleGroundSurfaceY(0.0f), Is.EqualTo(-1.25f).Within(0.05f));
            Assert.That(service.SampleGroundSurfaceY(12.5f), Is.EqualTo(-0.5f).Within(0.05f));

            var destructibleService = (IDestructibleTerrainService)service;
            uint checksumBefore = terrain.Mask.Checksum();
            int revisionBefore = terrain.Topology.Revision;

            // Attempt to carve directly beneath Team A HQ (-12.5, -0.7): bedrock must reject removal.
            int removedHq = destructibleService.CarveCircleServer(new Vector2(-12.5f, -0.7f), 0.75f);
            Assert.That(removedHq, Is.Zero, "HQ bedrock foundation must remain indestructible.");
            Assert.That(service.SampleGroundSurfaceY(-12.5f), Is.EqualTo(-0.5f).Within(0.05f));

            // Attempt to carve directly beneath Center-Left Gold Deposit (-2.0, -1.5): bedrock must hold.
            int removedDeposit = destructibleService.CarveCircleServer(new Vector2(-2.0f, -1.5f), 0.6f);
            Assert.That(removedDeposit, Is.Zero, "Gold Deposit bedrock foundation must remain indestructible.");
            Assert.That(terrain.Mask.Checksum(), Is.EqualTo(checksumBefore));

            // Carve open ground between Team A platform and Center Hill (-4.5, -2.0).
            int removedOpen = destructibleService.CarveCircleServer(new Vector2(-4.5f, -2.0f), 0.75f);
            Assert.That(removedOpen, Is.GreaterThan(0));
            Assert.That(bootstrap.TerrainSync.AppliedSequence, Is.EqualTo(1));
            Assert.That(terrain.Topology.Revision, Is.EqualTo(revisionBefore + 1));
            Assert.That(service.IsSolid(new Vector2(-4.5f, -2.05f)), Is.False);
            Assert.That(service.SampleGroundSurfaceY(-4.5f), Is.LessThan(-2.5f));
        }

        [UnityTest]
        public IEnumerator TwoPeerOnlineArenaTerrainSyncReplicatesCutsWithMatchingChecksum()
        {
#if UNITY_EDITOR
            var syncPrefabGo = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/ArenaTerrainSync.prefab");
            if (syncPrefabGo == null)
            {
                Assert.Ignore("ArenaTerrainSync prefab missing. Run SetupAllScenesAndPrefabs.");
            }

            SinglePrefabObjects prefabs = ScriptableObject.CreateInstance<SinglePrefabObjects>();
            _cleanupObjects.Add(prefabs);
            prefabs.AddObject(syncPrefabGo.GetComponent<NetworkObject>(), true, false);

            var hostFieldGo = new GameObject("HostTerrainField");
            hostFieldGo.transform.position = TerrainMask.DefaultArenaOrigin;
            hostFieldGo.AddComponent<SpriteRenderer>();
            hostFieldGo.AddComponent<CustomCollider2D>();
            hostFieldGo.AddComponent<TerrainColliderBuilder>();
            DestructibleTerrain hostTerrain = hostFieldGo.AddComponent<DestructibleTerrain>();
            hostTerrain.ConfigureForSetup(TerrainMapPreset.CannonBrawlArena, 1, 16);
            hostTerrain.EnsureInitialized();
            _cleanupObjects.Add(hostFieldGo);

            var clientFieldGo = new GameObject("ClientTerrainField");
            clientFieldGo.transform.position = TerrainMask.DefaultArenaOrigin;
            clientFieldGo.AddComponent<SpriteRenderer>();
            clientFieldGo.AddComponent<CustomCollider2D>();
            clientFieldGo.AddComponent<TerrainColliderBuilder>();
            DestructibleTerrain clientTerrain = clientFieldGo.AddComponent<DestructibleTerrain>();
            clientTerrain.ConfigureForSetup(TerrainMapPreset.CannonBrawlArena, 1, 16);
            clientTerrain.EnsureInitialized();
            _cleanupObjects.Add(clientFieldGo);

            ArenaTerrainSync.TestFieldResolver = sync => sync.IsServerInitialized
                ? new[] { hostTerrain }
                : new[] { clientTerrain };

            const ushort port = 7791;
            NetworkManager hostNm = CreatePeerManager("TerrainHostNm", prefabs, port, isServer: true);
            NetworkManager clientNm = CreatePeerManager("TerrainClientNm", prefabs, port, isServer: false);
            yield return null;

            hostNm.ServerManager.StartConnection();
            yield return Until(() => hostNm.IsServerStarted, 5f, "Host server failed to start.");
            hostNm.ClientManager.StartConnection("127.0.0.1");
            yield return Until(() => hostNm.IsClientStarted && hostNm.ClientManager.Connection.LoadedStartScenes(true), 6f, "Host local client failed.");

            clientNm.ClientManager.StartConnection("127.0.0.1");
            yield return Until(
                () => clientNm.IsClientStarted
                      && clientNm.ClientManager.Connection != null
                      && clientNm.ClientManager.Connection.LoadedStartScenes(false)
                      && hostNm.ServerManager.Clients.Count == 2,
                8f,
                "Remote client failed to connect.");

            var hostSync = Object.Instantiate(syncPrefabGo).GetComponent<ArenaTerrainSync>();
            _cleanupObjects.Add(hostSync.gameObject);
            hostNm.ServerManager.Spawn(hostSync.NetworkObject, null, SceneManager.GetActiveScene());

            ArenaTerrainSync clientSync = null;
            yield return Until(() =>
            {
                ArenaTerrainSync[] all = Object.FindObjectsByType<ArenaTerrainSync>(FindObjectsSortMode.None);
                for (int i = 0; i < all.Length; i++)
                {
                    if (!ReferenceEquals(all[i], hostSync) && all[i].IsClientInitialized)
                    {
                        clientSync = all[i];
                        return true;
                    }
                }
                return false;
            }, 6f, "Client ArenaTerrainSync replica did not spawn.");
            _cleanupObjects.Add(clientSync.gameObject);

            yield return Until(() => hostSync.IsChecksumVerified && clientSync.IsChecksumVerified, 5f, "Initial checksums not verified.");
            Assert.That(clientSync.InitialChecksum, Is.EqualTo(hostSync.InitialChecksum));

            int openPx = Mathf.RoundToInt((-4.5f - TerrainMask.DefaultArenaOrigin.x) * hostTerrain.Mask.PixelsPerUnit);
            int removed = hostSync.CarveCirclePixelsServer(1, openPx, 127, 20);
            Assert.That(removed, Is.GreaterThan(0));

            yield return Until(() => clientSync.AppliedSequence == 1, 5f, "Remote client did not replay sequence 1.");
            Assert.That(clientSync.HasDesyncError, Is.False);
            Assert.That(clientTerrain.Mask.Checksum(), Is.EqualTo(hostTerrain.Mask.Checksum()));
            Assert.That(clientTerrain.Topology.Revision, Is.EqualTo(hostTerrain.Topology.Revision));
#else
            Assert.Ignore("Editor prefab path required.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator BallisticProjectileImpactCarvesDestructibleTerrainAndRespectsBedrock()
        {
            if (!Application.CanStreamedLevelBeLoaded(GameSceneNames.CannonBrawlArena))
            {
                Assert.Ignore("CannonBrawlArena Build Settings içinde bulunamadı.");
            }

            MatchLaunchConfig.Reset();
            MatchLaunchConfig.SelectMode(MatchMode.LocalPvP);
            MatchLaunchConfig.SetPresetLoadout(0, new ushort[] { 1, 10, 11, 12, 20 });
            MatchLaunchConfig.SetPresetLoadout(1, new ushort[] { 1, 10, 11, 12, 20 });

            yield return SceneManager.LoadSceneAsync(GameSceneNames.CannonBrawlArena, LoadSceneMode.Single);
            yield return null;

            ArenaSessionBootstrap bootstrap = Object.FindFirstObjectByType<ArenaSessionBootstrap>();
            Assert.That(bootstrap, Is.Not.Null);

            yield return Until(
                () => bootstrap.IsMatchInitialized
                      && bootstrap.CurrentPhase == MatchPhase.Playing
                      && bootstrap.TerrainSync != null
                      && bootstrap.TerrainSync.IsChecksumVerified,
                10f,
                "CannonBrawlArena did not initialize ArenaTerrainSync.");

            Assert.That(bootstrap.Context.ProjectilePrefab, Is.Not.Null, "ProjectilePrefab missing on MatchContext.");

            // Spawn projectile over open valley (-4.5, 1.0) aimed downward so it impacts around (-4.5, -2.0).
            BallisticProjectile valleyShot = Object.Instantiate(
                bootstrap.Context.ProjectilePrefab,
                new Vector3(-4.5f, 1.0f, 0f),
                Quaternion.identity);
            bootstrap.BoundNetworkManager.ServerManager.Spawn(valleyShot.NetworkObject, null, SceneManager.GetActiveScene());
            valleyShot.InitializeServer(
                TeamId.TeamB,
                1,
                new Vector2(0f, -14f),
                1f,
                40f,
                1.5f,
                bootstrap.Context,
                4f);

            yield return Until(
                () => bootstrap.TerrainSync.AppliedSequence >= 1,
                5f,
                "Projectile impact in open valley did not carve DestructibleTerrain.");

            Assert.That(bootstrap.Context.Terrain.SampleGroundSurfaceY(-4.5f), Is.LessThan(-2.4f));

            int seqAfterValley = bootstrap.TerrainSync.AppliedSequence;
            float hqGroundBefore = bootstrap.Context.Terrain.SampleGroundSurfaceY(-12.5f);

            // Spawn a projectile directly over Team A HQ bedrock (-12.5, -0.5). Bedrock must remain intact.
            BallisticProjectile hqShot = Object.Instantiate(
                bootstrap.Context.ProjectilePrefab,
                new Vector3(-12.5f, 1.8f, 0f),
                Quaternion.identity);
            bootstrap.BoundNetworkManager.ServerManager.Spawn(hqShot.NetworkObject, null, SceneManager.GetActiveScene());
            hqShot.InitializeServer(
                TeamId.TeamB,
                1,
                new Vector2(0f, -16f),
                1f,
                20f,
                0.75f,
                bootstrap.Context,
                4f);

            yield return Until(() => hqShot == null || hqShot.HasImpacted, 5f, "HQ bedrock projectile did not impact.");
            yield return null;

            Assert.That(bootstrap.TerrainSync.AppliedSequence, Is.EqualTo(seqAfterValley));
            Assert.That(bootstrap.Context.Terrain.SampleGroundSurfaceY(-12.5f), Is.EqualTo(hqGroundBefore).Within(0.05f));
        }

        [UnityTest]
        public IEnumerator UnderminedGroundStructureFallsUndocksAirshipAndCollapsesWhileBalloonAndHqSurvive()
        {
            if (!Application.CanStreamedLevelBeLoaded(GameSceneNames.CannonBrawlArena))
            {
                Assert.Ignore("CannonBrawlArena Build Settings içinde bulunamadı.");
            }

            MatchLaunchConfig.Reset();
            MatchLaunchConfig.SelectMode(MatchMode.LocalPvP);
            MatchLaunchConfig.SetPresetLoadout(0, new ushort[] { 1, 10, 11, 12, 20 });
            MatchLaunchConfig.SetPresetLoadout(1, new ushort[] { 1, 10, 11, 12, 20 });

            yield return SceneManager.LoadSceneAsync(GameSceneNames.CannonBrawlArena, LoadSceneMode.Single);
            yield return null;

            ArenaSessionBootstrap bootstrap = Object.FindFirstObjectByType<ArenaSessionBootstrap>();
            Assert.That(bootstrap, Is.Not.Null);

            yield return Until(
                () => bootstrap.IsMatchInitialized
                      && bootstrap.CurrentPhase == MatchPhase.Playing
                      && bootstrap.TerrainSync != null
                      && bootstrap.TerrainSync.IsChecksumVerified
                      && bootstrap.BuildController != null,
                10f,
                "CannonBrawlArena failed to enter Playing.");

            // Lower airship within MaxGroundPlacementDistance before building the ground Cannon, then build Balloon above.
            Assert.That(bootstrap.Context.TryGetAirship(0, out AirshipController ship0), Is.True);
            ship0.transform.position = new Vector3(-7.0f, 1.2f, 0f);
            yield return null;

            bootstrap.BuildController.RequestBuildCard(0, 10, new Vector2(-7.0f, 0.2f));
            StructureBase cannon = null;
            yield return Until(() =>
            {
                for (int i = 0; i < bootstrap.Context.Structures.Count; i++)
                {
                    if (bootstrap.Context.Structures[i] is StructureBase s && s.CardId == 10 && s.OwnerSeatId == 0)
                    {
                        cannon = s;
                        return true;
                    }
                }
                return false;
            }, 5f, "Ground Cannon did not spawn.");

            Assert.That(cannon.SupportController, Is.Not.Null);
            Assert.That(cannon.SupportController.IsSupportTracked, Is.True);
            Assert.That(cannon.SupportPhase, Is.EqualTo(BuildingPhase.Grounded));

            bool cannonDestroyedEventFired = false;
            cannon.DestroyedServer += _ => cannonDestroyedEventFired = true;

            yield return new WaitForSecondsRealtime(1.2f);
            bootstrap.BuildController.RequestBuildCard(0, 1, new Vector2(-7.0f, 2.8f));
            StructureBase balloon = null;
            yield return Until(() =>
            {
                for (int i = 0; i < bootstrap.Context.Structures.Count; i++)
                {
                    if (bootstrap.Context.Structures[i] is StructureBase s && s.CardId == 1 && s.OwnerSeatId == 0)
                    {
                        balloon = s;
                        return true;
                    }
                }
                return false;
            }, 5f, "Hovering Territory Balloon did not spawn.");

            Assert.That(balloon.SupportController.IsSupportTracked, Is.False, "Territory Balloon must not track ground support.");
            float balloonInitialY = balloon.transform.position.y;

            // Dock Seat 0 airship onto the ground Cannon.
            ship0.transform.position = new Vector3(cannon.DockAnchorWorld.x, cannon.DockAnchorWorld.y, 0f);
            yield return null;
            bootstrap.RequestToggleDock(0);
            yield return Until(() => ship0.Docking.IsDocked, 5f, "Airship 0 did not dock to ground Cannon.");

            var terrainService = (IDestructibleTerrainService)bootstrap.Context.Terrain;

            // Carve a deep subsurface cavity beneath Cannon (-7.0, -2.35), leaving a solid surface crust above rows 153..175.
            int cavityRemoved = terrainService.CarveCircleServer(new Vector2(-7.0f, -2.35f), 1.45f);
            Assert.That(cavityRemoved, Is.GreaterThan(0));
            Assert.That(cannon.SupportPhase, Is.EqualTo(BuildingPhase.Grounded));
            Assert.That(ship0.Docking.IsDocked, Is.True);

            // Breach through the remaining surface crust across the full 1.8m footprint (-7.0, -0.55, r=1.5) -> Cannon falls and undocks ship0.
            int surfaceRemoved = terrainService.CarveCircleServer(new Vector2(-7.0f, -0.55f), 1.5f);
            Assert.That(surfaceRemoved, Is.GreaterThan(0));

            yield return Until(
                () => cannonDestroyedEventFired && (cannon == null || !cannon.IsAlive),
                6f,
                "Undermined Cannon did not collapse and despawn onto cavity floor.");

            Assert.That(ship0.Docking.IsDocked, Is.False, "Collapsing structure must cleanly undock airship.");
            Assert.That(bootstrap.Context.Structures, Has.No.Member(cannon), "Collapsed Cannon must unregister from MatchContext.");

            // Hovering Territory Balloon and bedrock-protected Team A HQ must survive untouched.
            Assert.That(balloon != null && balloon.IsAlive, Is.True, "Hovering Territory Balloon must survive ground collapse.");
            Assert.That(balloon.transform.position.y, Is.EqualTo(balloonInitialY).Within(0.05f));

            Assert.That(bootstrap.Context.TryGetHq(TeamId.TeamA, out IStructure hqA), Is.True);
            Assert.That(hqA.IsAlive, Is.True);
            Assert.That(bootstrap.Context.Terrain.SampleGroundSurfaceY(-12.5f), Is.EqualTo(-0.5f).Within(0.05f));
        }

        [UnityTest]
        public IEnumerator TwoPeerOnlineTerrainCarveReplicatesStructureFallAndCollapse()
        {
#if UNITY_EDITOR
            var syncPrefabGo = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/ArenaTerrainSync.prefab");
            var structurePrefabGo = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/GreyboxStructure.prefab");
            if (syncPrefabGo == null || structurePrefabGo == null)
            {
                Assert.Ignore("ArenaTerrainSync or GreyboxStructure prefab missing. Run SetupAllScenesAndPrefabs.");
            }

            SinglePrefabObjects prefabs = ScriptableObject.CreateInstance<SinglePrefabObjects>();
            _cleanupObjects.Add(prefabs);
            prefabs.AddObject(syncPrefabGo.GetComponent<NetworkObject>(), true, false);
            prefabs.AddObject(structurePrefabGo.GetComponent<NetworkObject>(), true, false);

            var hostFieldGo = new GameObject("HostStructureCollapseTerrain");
            hostFieldGo.transform.position = TerrainMask.DefaultArenaOrigin;
            hostFieldGo.AddComponent<SpriteRenderer>();
            hostFieldGo.AddComponent<CustomCollider2D>();
            hostFieldGo.AddComponent<TerrainColliderBuilder>();
            DestructibleTerrain hostTerrain = hostFieldGo.AddComponent<DestructibleTerrain>();
            hostTerrain.ConfigureForSetup(TerrainMapPreset.CannonBrawlArena, 1, 16);
            hostTerrain.EnsureInitialized();
            _cleanupObjects.Add(hostFieldGo);

            var clientFieldGo = new GameObject("ClientStructureCollapseTerrain");
            clientFieldGo.transform.position = TerrainMask.DefaultArenaOrigin;
            clientFieldGo.AddComponent<SpriteRenderer>();
            clientFieldGo.AddComponent<CustomCollider2D>();
            clientFieldGo.AddComponent<TerrainColliderBuilder>();
            DestructibleTerrain clientTerrain = clientFieldGo.AddComponent<DestructibleTerrain>();
            clientTerrain.ConfigureForSetup(TerrainMapPreset.CannonBrawlArena, 1, 16);
            clientTerrain.EnsureInitialized();
            _cleanupObjects.Add(clientFieldGo);

            ArenaTerrainSync.TestFieldResolver = sync => sync.IsServerInitialized
                ? new[] { hostTerrain }
                : new[] { clientTerrain };
            StructureSupportController.TestServerTerrainResolver = () => hostTerrain;

            const ushort port = 7792;
            NetworkManager hostNm = CreatePeerManager("CollapseHostNm", prefabs, port, isServer: true);
            NetworkManager clientNm = CreatePeerManager("CollapseClientNm", prefabs, port, isServer: false);
            yield return null;

            hostNm.ServerManager.StartConnection();
            yield return Until(() => hostNm.IsServerStarted, 5f, "Host server failed to start.");
            hostNm.ClientManager.StartConnection("127.0.0.1");
            yield return Until(() => hostNm.IsClientStarted && hostNm.ClientManager.Connection.LoadedStartScenes(true), 6f, "Host local client failed.");

            clientNm.ClientManager.StartConnection("127.0.0.1");
            yield return Until(
                () => clientNm.IsClientStarted
                      && clientNm.ClientManager.Connection != null
                      && clientNm.ClientManager.Connection.LoadedStartScenes(false)
                      && hostNm.ServerManager.Clients.Count == 2,
                8f,
                "Remote client failed to connect.");

            var hostSync = Object.Instantiate(syncPrefabGo).GetComponent<ArenaTerrainSync>();
            _cleanupObjects.Add(hostSync.gameObject);
            hostNm.ServerManager.Spawn(hostSync.NetworkObject, null, SceneManager.GetActiveScene());

            ArenaTerrainSync clientSync = null;
            yield return Until(() =>
            {
                ArenaTerrainSync[] all = Object.FindObjectsByType<ArenaTerrainSync>(FindObjectsSortMode.None);
                for (int i = 0; i < all.Length; i++)
                {
                    if (!ReferenceEquals(all[i], hostSync) && all[i].IsClientInitialized)
                    {
                        clientSync = all[i];
                        return true;
                    }
                }
                return false;
            }, 6f, "Client ArenaTerrainSync replica did not spawn.");
            _cleanupObjects.Add(clientSync.gameObject);

            yield return Until(() => hostSync.IsChecksumVerified && clientSync.IsChecksumVerified, 5f, "Initial checksums not verified.");

            StructureBase hostStructure = Object.Instantiate(
                structurePrefabGo,
                new Vector3(-7.0f, 0.2f, 0f),
                Quaternion.identity).GetComponent<StructureBase>();
            _cleanupObjects.Add(hostStructure.gameObject);
            hostNm.ServerManager.Spawn(hostStructure.NetworkObject, null, SceneManager.GetActiveScene());
            hostStructure.InitializeServer(
                10,
                0,
                TeamId.TeamA,
                StructureCategory.Offense,
                140f,
                new Vector2(1.8f, 1.4f),
                0f,
                0f,
                null,
                buildDurationSeconds: 0f,
                requiresGroundSupport: true);

            StructureBase clientStructure = null;
            yield return Until(() =>
            {
                StructureBase[] all = Object.FindObjectsByType<StructureBase>(FindObjectsSortMode.None);
                for (int i = 0; i < all.Length; i++)
                {
                    if (!ReferenceEquals(all[i], hostStructure) && all[i].IsClientInitialized)
                    {
                        clientStructure = all[i];
                        return true;
                    }
                }
                return false;
            }, 6f, "Client StructureBase replica did not spawn.");
            _cleanupObjects.Add(clientStructure.gameObject);

            Assert.That(hostStructure.SupportController.IsSupportTracked, Is.True);
            Assert.That(hostStructure.SupportPhase, Is.EqualTo(BuildingPhase.Grounded));

            // Carve subsurface cavity and breach full-width surface crust on Host -> synchronized cut + server structure fall & collapse -> replicated despawn.
            Assert.That(hostSync.CarveCircleWorldServer(new Vector2(-7.0f, -2.35f), 1.45f), Is.GreaterThan(0));
            Assert.That(hostSync.CarveCircleWorldServer(new Vector2(-7.0f, -0.55f), 1.5f), Is.GreaterThan(0));

            yield return Until(
                () => (hostStructure == null || !hostStructure.IsAlive)
                      && (clientStructure == null || !clientStructure.IsAlive)
                      && clientSync.AppliedSequence == hostSync.AppliedSequence,
                6f,
                "Collapsed structure and synchronized terrain cuts did not replicate to remote client.");

            Assert.That(clientSync.HasDesyncError, Is.False);
            Assert.That(clientTerrain.Mask.Checksum(), Is.EqualTo(hostTerrain.Mask.Checksum()));
            Assert.That(clientTerrain.Topology.Revision, Is.EqualTo(hostTerrain.Topology.Revision));
#else
            Assert.Ignore("Editor prefab path required.");
            yield break;
#endif
        }

        private NetworkManager CreatePeerManager(string name, SinglePrefabObjects prefabs, ushort port, bool isServer)
        {
#if UNITY_EDITOR
            GameObject template = UnityEditor.EditorUtility.CreateGameObjectWithHideFlags(name + "_Template", HideFlags.HideAndDontSave);
#else
            var template = new GameObject(name + "_Template");
#endif
            template.SetActive(false);

            var tugboat = template.AddComponent<Tugboat>();
            var tm = template.AddComponent<TransportManager>();
            tm.Transport = tugboat;
            var sm = template.AddComponent<ServerManager>();
            template.AddComponent<ClientManager>();
            var time = template.AddComponent<TimeManager>();
            time.SetTickRate(30);
            if (isServer)
            {
                var auth = template.AddComponent<LoopbackAuthenticator>();
                SetPrivateField(sm, "_authenticator", auth);
            }

            var nm = template.AddComponent<NetworkManager>();
            nm.SpawnablePrefabs = prefabs;
            SetPrivateField(nm, "_dontDestroyOnLoad", false);
            SetPrivateField(nm, "_runInBackground", true);
            SetPrivateField(nm, "_persistence", NetworkManager.PersistenceType.AllowMultiple);

            GameObject root = Object.Instantiate(template);
            root.name = name;
            Object.DestroyImmediate(template);
            ClearHideFlags(root);
            _cleanupObjects.Add(root);

            var liveTugboat = root.GetComponent<Tugboat>();
            root.GetComponent<TransportManager>().Transport = liveTugboat;
            SetPrivateField(liveTugboat, "_enableIpv6", false);
            liveTugboat.SetServerBindAddress("127.0.0.1", IPAddressType.IPv4);
            liveTugboat.SetServerBindAddress("::1", IPAddressType.IPv6);
            liveTugboat.SetMaximumClients(isServer ? 2 : 1);
            liveTugboat.SetClientAddress("127.0.0.1");
            liveTugboat.SetPort(port);

            if (isServer)
            {
                SetPrivateField(root.GetComponent<ServerManager>(), "_authenticator", root.GetComponent<LoopbackAuthenticator>());
            }

            var liveNm = root.GetComponent<NetworkManager>();
            liveNm.SpawnablePrefabs = prefabs;
            SetPrivateField(liveNm, "_dontDestroyOnLoad", false);
            SetPrivateField(liveNm, "_runInBackground", true);
            SetPrivateField(liveNm, "_persistence", NetworkManager.PersistenceType.AllowMultiple);
            root.SetActive(true);
            _activeManagers.Add(liveNm);
            return liveNm;
        }

        private static void ClearHideFlags(GameObject root)
        {
            root.hideFlags = HideFlags.None;
            Component[] components = root.GetComponentsInChildren<Component>(true);
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] != null) components[i].hideFlags = HideFlags.None;
            }
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Expected field '{fieldName}' on {target.GetType().Name}");
            field.SetValue(target, value);
        }

        private static IEnumerator Until(Func<bool> condition, float timeoutSeconds, string message)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!condition() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(condition(), Is.True, message);
        }

        private sealed class LoopbackAuthenticator : Authenticator
        {
            public override event Action<NetworkConnection, bool> OnAuthenticationResult;

            public override void OnRemoteConnection(NetworkConnection connection)
            {
                OnAuthenticationResult?.Invoke(connection, true);
            }
        }
    }
}
