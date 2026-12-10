using System.Collections;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Object;
using FishNet.Transporting;
using FishNet.Transporting.Tugboat;
using NUnit.Framework;
using PirateGame.Gameplay;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Terrain;
using PirateGame.Gameplay.Economy;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PirateGame.UI.Tests
{
    public sealed class OnlineBattleTransportTests
    {
        [Test]
        public void ResourceReplicaWaitsForTerrainAndRetainsTerminalState()
        {
            var root = new GameObject("Gold replica");
            root.SetActive(false);
            var deposit = root.AddComponent<GoldDeposit>();
            root.AddComponent<TerrainDepositContact>();
            typeof(GoldDeposit).GetField("depositId", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(deposit, 2);
            root.SetActive(true);
            try
            {
                var view = new BattleDepositView
                {
                    Deposit = 2, Sequence = 1, Phase = DepositPhase.Grounded, TerrainId = 1, ComponentId = 2,
                    Position = new Vector2(-.25f, -.5f), Angle = -12f, TerrainSequence = 4
                };
                deposit.OfferReplica(view);
                deposit.PresentReplica(3);
                Assert.False(deposit.IsAvailable);
                Assert.That(deposit.Position, Is.EqualTo(Vector2.zero));
                deposit.PresentReplica(4);
                Assert.True(deposit.IsAvailable);
                Assert.That(deposit.Position, Is.EqualTo(view.Position));
                view.Sequence++;
                view.TerrainSequence++;
                view.Camp = 10005;
                view.Phase = DepositPhase.Falling;
                deposit.OfferReplica(view);
                deposit.PresentReplica(4);
                Assert.IsFalse(deposit.IsOccupied);
                deposit.PresentReplica(5);
                Assert.IsTrue(deposit.IsOccupied);
                Assert.IsFalse(deposit.IsAvailable);
                view.Sequence++;
                view.Camp = 0;
                view.Phase = DepositPhase.Unavailable;
                deposit.OfferReplica(view);
                deposit.PresentReplica(5);
                view.Sequence++;
                view.Phase = DepositPhase.Grounded;
                deposit.OfferReplica(view);
                deposit.PresentReplica(6);
                Assert.That(deposit.Phase, Is.EqualTo(DepositPhase.Unavailable));
                Assert.IsFalse(deposit.IsOccupied);
                Assert.IsFalse(deposit.IsAvailable);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void DuplicateEdgesAndStaleHeldInputCannotRepeatAnAction()
        {
            var buffer = new BattleInputBuffer();
            Assert.IsFalse(buffer.OfferAction(1, (byte)(BattleButtons.Action | BattleButtons.Upgrade), 1));
            Assert.IsTrue(buffer.OfferAction(1, (byte)BattleButtons.Action, 1));
            Assert.IsFalse(buffer.OfferAction(1, (byte)BattleButtons.Action, 1.1f));
            Assert.IsFalse(buffer.OfferAction(2, (byte)BattleButtons.Action, 1.01f));
            Assert.IsTrue(buffer.Take(1.1f).Has(BattleButtons.Action));
            Assert.IsFalse(buffer.Take(1.2f).Has(BattleButtons.Action));
            Assert.IsFalse(buffer.OfferHeld(7, 2, 0, true, 1.2f));
            Assert.IsTrue(buffer.OfferHeld(7, -1, 1, true, 1.2f));
            Assert.IsFalse(buffer.OfferHeld(6, 0, 0, false, 1.27f));
            Assert.AreEqual(new Vector2(-1, 1), buffer.Take(1.3f).Aim);
            Assert.IsTrue(buffer.Take(1.3f).CancelHeld);
            Assert.AreEqual(Vector2.zero, buffer.Take(1.6f).Aim);
            Assert.IsFalse(buffer.Take(1.6f).CancelHeld);
        }

        [Test]
        public void BufferedShieldContactsEachPresentTheirOwnPause()
        {
            var root = new GameObject("Replica shot");
            try
            {
                var shell = root.AddComponent<CannonProjectile>();
                shell.PresentShot(new BattleShotView { Phase = BattleShotPhase.Spawn, Level = 3 });
                shell.PresentShot(new BattleShotView
                {
                    Phase = BattleShotPhase.ShieldPause, Position = Vector2.right, Level = 2, Pause = .12f
                });
                shell.PresentShot(new BattleShotView
                {
                    Phase = BattleShotPhase.ShieldPause, Position = Vector2.right * 2, Level = 1, Pause = .12f
                });
                shell.PresentShot(new BattleShotView { Phase = BattleShotPhase.Motion, Position = Vector2.right * 3 });
                shell.AdvanceReplica(.10f);
                Assert.AreEqual(2, shell.CurrentLevel);
                Assert.AreEqual(1, root.transform.position.x);
                shell.AdvanceReplica(.03f);
                shell.AdvanceReplica(.02f);
                Assert.AreEqual(1, shell.CurrentLevel);
                Assert.AreEqual(2, root.transform.position.x);
                Assert.IsFalse(root.GetComponent<Rigidbody2D>().simulated);
            }
            finally { Object.DestroyImmediate(root); }
        }

        static NetworkManager Peer(string name, ushort port, SinglePrefabObjects prefabs)
        {
            var root = new GameObject(name);
            root.SetActive(false);
            var transport = root.AddComponent<Tugboat>();
            transport.SetPort(port);
            transport.SetClientAddress("127.0.0.1");
#if UNITY_EDITOR
            // FishNet.OnValidate fires before AddComponent returns. Awake receives the fixture's collection below.
            LogAssert.Expect(LogType.Error, $"SpawnablePrefabs is null on {name}. Select the NetworkManager in scene " +
                $"{root.scene.name} and choose a prefabs file. Choosing DefaultPrefabObjects will automatically populate prefabs for you.");
#endif
            var network = root.AddComponent<NetworkManager>();
            network.SpawnablePrefabs = prefabs;
            typeof(NetworkManager).GetField("_persistence", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(network, NetworkManager.PersistenceType.AllowMultiple);
            root.SetActive(true);
            return network;
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator LocalFishNetTerrainCommitsUpdateIndependentArtworkMasks()
        {
            ushort port;
            using (var portProbe = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
                port = (ushort)((IPEndPoint)portProbe.Client.LocalEndPoint).Port;
            var prefabs = ScriptableObject.CreateInstance<SinglePrefabObjects>();
            var host = Peer("Artwork server", port, prefabs);
            var guest = Peer("Artwork client", port, prefabs);
            var definition = TerrainArtworkTests.DiagnosticIsland();
            var hostIsland = TerrainArtworkTests.CreateField(definition, new Vector2(-4f, 12f));
            var guestIsland = TerrainArtworkTests.CreateField(definition, new Vector2(4f, 12f));
            int hostSequence = 0, guestSequence = 0, lastRequest = 0;

            try
            {
                Assert.IsTrue(host.ServerManager.StartConnection());
                Assert.IsTrue(guest.ClientManager.StartConnection());
                float deadline = Time.realtimeSinceStartup + 8f;
                while (!guest.ClientManager.Connection.IsAuthenticated && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Assert.IsTrue(guest.ClientManager.Connection.IsAuthenticated);
                host.ServerManager.RegisterBroadcast<TerrainCut>((peer, cut, channel) =>
                {
                    Assert.That(channel, Is.EqualTo(Channel.Reliable));
                    Assert.Positive(TerrainJournal.Commit(hostIsland, cut, ref lastRequest, ref hostSequence, out var commit));
                    host.ServerManager.Broadcast(peer, commit, true, Channel.Reliable);
                });
                guest.ClientManager.RegisterBroadcast<TerrainCommit>((commit, channel) =>
                {
                    Assert.That(channel, Is.EqualTo(Channel.Reliable));
                    Assert.IsTrue(TerrainJournal.Replay(guestIsland, commit, ref guestSequence));
                    Assert.IsFalse(guestIsland.ArtworkVisual.IsVisible(commit.Cut.X, commit.Cut.Y));
                });

                var cut = new TerrainCut { Match = "artwork-journal", Terrain = hostIsland.TerrainId,
                    X = 96, Y = 48, Radius = 12, Request = 1 };
                guest.ClientManager.Broadcast(cut, Channel.Reliable);
                deadline = Time.realtimeSinceStartup + 8f;
                while (guestSequence < 1 && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(guestSequence, Is.EqualTo(1));
                cut.X += 15;
                cut.Request++;
                guest.ClientManager.Broadcast(cut, Channel.Reliable);
                deadline = Time.realtimeSinceStartup + 8f;
                while (guestSequence < 2 && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(guestSequence, Is.EqualTo(2));
                Assert.That(hostSequence, Is.EqualTo(guestSequence));
                Assert.That(hostIsland.Mask.Checksum(), Is.EqualTo(guestIsland.Mask.Checksum()));
                Assert.IsFalse(guestIsland.ArtworkVisual.IsVisible(96, 48));
                Assert.IsTrue(guestIsland.ArtworkVisual.IsVisible(70, 48));
                Assert.AreNotSame(hostIsland.ArtworkVisual.Visibility, guestIsland.ArtworkVisual.Visibility);
            }
            finally
            {
                guest.ClientManager.StopConnection();
                host.ServerManager.StopConnection(true);
                Object.Destroy(hostIsland.gameObject);
                Object.Destroy(guestIsland.gameObject);
                Object.Destroy(guest.gameObject);
                Object.Destroy(host.gameObject);
                Object.Destroy(prefabs);
            }
            yield return null;
        }
#endif

        [UnityTest]
        public IEnumerator SeparateClientExchangesGameplayContractsOverInstalledFishNet()
        {
            ushort port;
            using (var portProbe = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
                port = (ushort)((IPEndPoint)portProbe.Client.LocalEndPoint).Port;
            var prefabs = ScriptableObject.CreateInstance<SinglePrefabObjects>();
            var host = Peer("06B local server", port, prefabs);
            var guest = Peer("06B local guest", port, prefabs);
            try
            {
                Assert.IsTrue(host.ServerManager.StartConnection());
                Assert.IsTrue(guest.ClientManager.StartConnection());
                float deadline = Time.realtimeSinceStartup + 8;
                while (!guest.ClientManager.Connection.IsAuthenticated && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Assert.IsTrue(guest.ClientManager.Connection.IsAuthenticated);
                Assert.IsFalse(guest.IsServerStarted);

                var input = new BattleInputAction { Match = "local-wire", Sequence = 12, Button = (byte)BattleButtons.Action };
                int first = 0, second = 0, final = 0;
                bool seatReceived = false, heldReceived = false;
                bool groundCreated = false, groundSettled = false, waterDeathReceived = false;
                bool depositReceived = false;
                int pilotStages = 0;
                host.ServerManager.RegisterBroadcast<BattleInputAction>(Respond);
                guest.ClientManager.RegisterBroadcast<BattleShotView>(ObserveShot);
                guest.ClientManager.RegisterBroadcast<BattleOutcomeView>(ObserveResult);
                guest.ClientManager.RegisterBroadcast<BattleBuildingCreated>((view, channel) =>
                {
                    Assert.AreEqual(Channel.Reliable, channel);
                    Assert.AreEqual(input.Match, view.Match);
                    Assert.AreEqual(10007, view.Id);
                    Assert.AreEqual(4, view.TerrainSequence);
                    Assert.AreEqual(2, view.Deposit);
                    Assert.That(Quaternion.Angle(view.Rotation, Quaternion.Euler(0, 0, 27f)), Is.LessThan(.01f));
                    groundCreated = true;
                });
                guest.ClientManager.RegisterBroadcast<BattleDepositView>((view, channel) =>
                {
                    Assert.AreEqual(Channel.Reliable, channel);
                    Assert.AreEqual(input.Match, view.Match);
                    Assert.AreEqual(2, view.Deposit);
                    Assert.AreEqual(10007, view.Camp);
                    Assert.AreEqual(6, view.TerrainSequence);
                    Assert.AreEqual(DepositPhase.Settling, view.Phase);
                    Assert.AreEqual(new Vector2(.75f, -1.2f), view.Position);
                    Assert.AreEqual(-19f, view.Angle);
                    depositReceived = true;
                });
                guest.ClientManager.RegisterBroadcast<BuildingSnapshot>((view, channel) =>
                {
                    Assert.AreEqual(Channel.Reliable, channel);
                    Assert.IsTrue(groundCreated);
                    Assert.AreEqual(10007, view.Building);
                    Assert.AreEqual(6, view.TerrainSequence);
                    if (view.Phase == BuildingPhase.Destroyed)
                    {
                        Assert.IsTrue(groundSettled);
                        Assert.AreEqual(DestructionReason.WaterDeath, view.Reason);
                        waterDeathReceived = true;
                        return;
                    }
                    Assert.AreEqual(BuildingPhase.Settling, view.Phase);
                    Assert.That(Quaternion.Angle(view.Rotation, Quaternion.Euler(0, 0, -19f)), Is.LessThan(.01f));
                    groundSettled = true;
                });
                guest.ClientManager.RegisterBroadcast<BattleSeatView>((view, channel) =>
                {
                    Assert.AreEqual(Channel.Reliable, channel);
                    Assert.AreEqual(input.Match, view.Match);
                    Assert.AreEqual(100, view.Gold);
                    Assert.AreEqual("SPACE", view.First.Key);
                    Assert.AreEqual("BUILD", view.First.Label);
                    seatReceived = true;
                });
                guest.ClientManager.RegisterBroadcast<BattlePilotView>((view, channel) =>
                {
                    Assert.AreEqual(Channel.Reliable, channel);
                    Assert.AreEqual(input.Match, view.Match);
                    Assert.AreEqual(2, view.Team);
                    Assert.AreEqual(pilotStages == 0, view.ShipDock);
                    Assert.AreEqual(pilotStages == 0, view.Shop);
                    Assert.AreEqual(pilotStages == 1, view.Carry);
                    Assert.AreEqual(pilotStages == 1, view.FacingRight);
                    Assert.IsFalse(view.Dock);
                    pilotStages++;
                });
                host.ServerManager.RegisterBroadcast<BattleInputHeld>((peer, view, channel) =>
                {
                    Assert.IsTrue(peer.IsAuthenticated);
                    Assert.AreEqual(Channel.Unreliable, channel);
                    Assert.AreEqual(input.Match, view.Match);
                    Assert.AreEqual(-1, view.X);
                    Assert.AreEqual(1, view.Y);
                    Assert.IsTrue(view.Cancel);
                    heldReceived = true;
                });
                guest.ClientManager.Broadcast(input, Channel.Reliable);
                guest.ClientManager.Broadcast(new BattleInputHeld
                    { Match = input.Match, Sequence = 7, X = -1, Y = 1, Cancel = true }, Channel.Unreliable);
                deadline = Time.realtimeSinceStartup + 8;
                while ((!seatReceived || !heldReceived || !groundSettled || !waterDeathReceived || !depositReceived || final == 0 || pilotStages < 2) &&
                    Time.realtimeSinceStartup < deadline)
                    yield return null;
                Assert.IsTrue(seatReceived);
                Assert.IsTrue(heldReceived);
                Assert.IsTrue(groundSettled);
                Assert.IsTrue(waterDeathReceived);
                Assert.IsTrue(depositReceived);
                Assert.AreEqual(2, pilotStages);
                Assert.AreEqual(1, first);
                Assert.AreEqual(1, second);
                Assert.AreEqual(1, final);

                void Respond(NetworkConnection peer, BattleInputAction request, Channel channel)
                {
                    Assert.IsTrue(peer.IsAuthenticated);
                    Assert.AreEqual(guest.ClientManager.Connection.ClientId, peer.ClientId);
                    Assert.AreEqual(input.Match, request.Match);
                    Assert.AreEqual(input.Sequence, request.Sequence);
                    Assert.AreEqual(input.Button, request.Button);
                    Assert.AreEqual(Channel.Reliable, channel);
                    host.ServerManager.Broadcast(peer, new BattleSeatView
                    {
                        Match = request.Match, Gold = 100, HintCount = 1,
                        First = new BattleHintView { Key = "SPACE", Label = "BUILD", Available = true }
                    }, true, Channel.Reliable);
                    host.ServerManager.Broadcast(peer, new BattlePilotView
                        { Match = request.Match, Team = 2, ShipDock = true, Shop = true }, true, Channel.Reliable);
                    host.ServerManager.Broadcast(peer, new BattlePilotView
                        { Match = request.Match, Team = 2, Carry = true, FacingRight = true, Slot = 2 }, true, Channel.Reliable);
                    host.ServerManager.Broadcast(peer, new BattleBuildingCreated
                    {
                        Match = request.Match, Id = 10007, Team = 2, Slot = 1, Deposit = 2, TerrainSequence = 4,
                        Position = new Vector3(2f, -1f, 0f), Rotation = Quaternion.Euler(0, 0, 27f)
                    }, true, Channel.Reliable);
                    host.ServerManager.Broadcast(peer, new BuildingSnapshot
                    {
                        Match = request.Match, Building = 10007, Serial = 3, TerrainSequence = 6,
                        Phase = BuildingPhase.Settling, Position = new Vector3(2.3f, -2f, 0f),
                        Rotation = Quaternion.Euler(0, 0, -19f)
                    }, true, Channel.Reliable);
                    host.ServerManager.Broadcast(peer, new BuildingSnapshot
                    {
                        Match = request.Match, Building = 10007, Serial = 4, TerrainSequence = 6,
                        Phase = BuildingPhase.Destroyed, Reason = DestructionReason.WaterDeath,
                        Position = new Vector3(2.3f, -3f, 0f)
                    }, true, Channel.Reliable);
                    host.ServerManager.Broadcast(peer, new BattleDepositView
                    {
                        Match = request.Match, Deposit = 2, Camp = 10007, Sequence = 2, TerrainSequence = 6,
                        TerrainId = 1, ComponentId = 2, TerrainRevision = 3,
                        Phase = DepositPhase.Settling, Position = new Vector2(.75f, -1.2f), Angle = -19f
                    }, true, Channel.Reliable);
                    host.ServerManager.Broadcast(peer, new BattleShotView
                    {
                        Match = request.Match, Id = 11, Sequence = 40, Revision = 2, Phase = BattleShotPhase.ShieldPause, Level = 2,
                        Pause = .12f, Position = new Vector2(1, 2)
                    }, true, Channel.Reliable);
                    host.ServerManager.Broadcast(peer, new BattleShotView
                    {
                        Match = request.Match, Id = 11, Sequence = 41, Revision = 3, Phase = BattleShotPhase.ShieldPause, Level = 1,
                        Pause = .12f, Position = new Vector2(2, 3)
                    }, true, Channel.Reliable);
                    host.ServerManager.Broadcast(peer, new BattleOutcomeView
                    {
                        Match = request.Match, Winner = (byte)MatchWinner.Red, BlueHealth = 0, RedHealth = 9
                    }, true, Channel.Reliable);
                }

                void ObserveShot(BattleShotView view, Channel channel)
                {
                    Assert.AreEqual(input.Match, view.Match);
                    Assert.AreEqual(11, view.Id);
                    Assert.AreEqual(BattleShotPhase.ShieldPause, view.Phase);
                    Assert.AreEqual(Channel.Reliable, channel);
                    Assert.AreEqual(.12f, view.Pause, .001f);
                    if (view.Sequence == 40)
                    {
                        Assert.AreEqual(2, view.Level);
                        Assert.AreEqual(new Vector2(1, 2), view.Position);
                        first++;
                    }
                    else
                    {
                        Assert.AreEqual(1, first);
                        Assert.AreEqual(41u, view.Sequence);
                        Assert.AreEqual(1, view.Level);
                        Assert.AreEqual(3u, view.Revision);
                        second++;
                    }
                }

                void ObserveResult(BattleOutcomeView view, Channel channel)
                {
                    Assert.AreEqual(input.Match, view.Match);
                    Assert.AreEqual((byte)MatchWinner.Red, view.Winner);
                    Assert.AreEqual(0, view.BlueHealth);
                    Assert.AreEqual(9, view.RedHealth);
                    Assert.AreEqual(Channel.Reliable, channel);
                    final++;
                }
            }
            finally
            {
                guest.ClientManager.StopConnection();
                host.ServerManager.StopConnection(true);
                Object.Destroy(guest.gameObject);
                Object.Destroy(host.gameObject);
                Object.Destroy(prefabs);
            }
            yield return null;
        }
    }
}
