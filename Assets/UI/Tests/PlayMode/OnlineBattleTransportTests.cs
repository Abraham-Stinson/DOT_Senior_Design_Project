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
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PirateGame.UI.Tests
{
    public sealed class OnlineBattleTransportTests
    {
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
                int pilotStages = 0;
                host.ServerManager.RegisterBroadcast<BattleInputAction>(Respond);
                guest.ClientManager.RegisterBroadcast<BattleShotView>(ObserveShot);
                guest.ClientManager.RegisterBroadcast<BattleOutcomeView>(ObserveResult);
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
                while ((!seatReceived || !heldReceived || final == 0 || pilotStages < 2) && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Assert.IsTrue(seatReceived);
                Assert.IsTrue(heldReceived);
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
