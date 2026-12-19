#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using PirateGame.Gameplay;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Territory;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace PirateGame.UI.Tests
{
    public partial class OfflineMatchIntegrationTests
    {
        [UnityTest]
        public IEnumerator LocalDeviceKeyboardAndPadKeepLoadoutAndReadySeparate()
        {
            LocalPvpDevices.AllowSharedKeyboard = false;
            var pad = InputSystem.AddDevice<Gamepad>();
            var replacement = InputSystem.AddDevice<Gamepad>();
            try
            {
                yield return EnterCompetitivePreparation(BattleMode.LocalPvP);
                yield return KeyPress(Key.Space);
                var devices = Read<LocalPvpDevices>(ui, "localDevices");
                Assert.AreSame(keyboard, devices.Device(0), "Space claims the test keyboard for P1");
                Assert.IsFalse(ui.IsArmyReady(0), "Joining is not READY");
                yield return KeyPress(Key.Enter, Key.RightArrow);
                Assert.IsFalse(ui.SecondJoined);
                Assert.IsNotNull(ui.View.transform.Find("Battle Preparation/Reference layout/Preparation panels/Seat 2/Player 2/Waiting inset"));
                Assert.IsFalse(ui.launch.Busy);

                yield return PadTap(pad, GamepadButton.South);
                Assert.IsTrue(ui.SecondJoined);
                Assert.IsFalse(ui.IsArmyReady(1), "Joining is not READY");
                InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.LeftShoulder));
                yield return null;
                yield return null;
                Assert.IsTrue(ui.MapVisible,"The assigned gamepad can hold the map open");
                InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.LeftShoulder)
                    .WithButton(GamepadButton.South));
                yield return null;
                yield return null;
                Assert.IsFalse(ui.IsArmyReady(1),"Map hold blocks card and READY actions");
                InputSystem.QueueStateEvent(pad,new GamepadState());
                yield return null;
                yield return null;
                Assert.IsFalse(ui.MapVisible);
                yield return KeyPress(Key.X);
                Assert.IsFalse(Read<bool[]>(ui, "readyFocus")[0], "Only the assigned keyboard enters P1 editing");
                yield return KeyPress(Key.W);
                Assert.AreEqual(0, Read<int[]>(ui, "armyCursor")[0], "W leaves the focus in Choices");
                yield return KeyPress(Key.D);
                Assert.AreEqual(1, Read<int[]>(ui, "armyCursor")[0], "D focuses Mining Camp in Choices");
                yield return KeyPress(Key.Space);
                var loadouts = Read<LoadoutPresenter>(ui, "loadouts");
                Assert.AreEqual(-1, loadouts.Equipped(0, 1));
                Assert.AreEqual(1, loadouts.Equipped(1, 1));
                yield return PadTap(pad, GamepadButton.South);
                Assert.IsFalse(ui.IsArmyReady(1));
                yield return PadTap(pad, GamepadButton.South);
                Assert.IsTrue(ui.IsArmyReady(1));
                Assert.IsFalse(ui.launch.Busy);

                InputSystem.RemoveDevice(pad);
                yield return null;
                Assert.IsFalse(ui.IsArmyReady(1));
                Assert.IsFalse(ui.SecondJoined);
                Assert.AreEqual(-1, loadouts.Equipped(0, 1));
                yield return KeyPress(Key.Space);
                Assert.AreEqual(1, loadouts.Equipped(0, 1));
                yield return KeyPress(Key.X);
                yield return KeyPress(Key.Space);
                yield return KeyPress(Key.Space);
                Assert.IsTrue(ui.IsArmyReady(0));
                Assert.IsFalse(ui.launch.Busy);
                yield return PadTap(replacement, GamepadButton.South);
                Assert.IsTrue(ui.SecondJoined);
                Assert.IsFalse(ui.IsArmyReady(1));
                Assert.IsFalse(ui.launch.Busy);
                yield return PadTap(replacement, GamepadButton.South);
                yield return PadTap(replacement, GamepadButton.South);
                yield return Until(() => ui.launch.IsActive, "Distinct keyboard and pad launch Local PvP");

                const TerritoryOwner blue = TerritoryOwner.Blue, red = TerritoryOwner.Red;
                yield return KeyPress(Key.Space);
                yield return Until(() => HqCard(blue, 0), "Assigned keyboard opens Blue shop");
                Assert.IsFalse(HqCard(red, 0));
                yield return KeyPress(Key.Enter, Key.RightArrow);
                Assert.AreEqual(0, Placement(blue).SelectedSlot);
                Assert.IsFalse(HqCard(red, 0));
                yield return PadTap(replacement, GamepadButton.South);
                yield return Until(() => HqCard(red, 0), "Assigned pad opens Red shop");
                yield return PadTap(replacement, GamepadButton.DpadRight);
                Assert.AreEqual(1, Placement(red).SelectedSlot);
                Assert.AreEqual(0, Placement(blue).SelectedSlot);
                int before = Economy.GetGold(red);
                Economy.enabled = false;
                yield return PadTap(replacement, GamepadButton.South);
                Assert.IsTrue(Placement(red).IsCarrying);
                Assert.AreEqual(before - ui.catalog.gameplayCards.Get(1).cost, Economy.GetGold(red));
                Assert.IsTrue(Placement(blue).ShopOpen);
                yield return WaitForShipDeparture(Zeppelin(red));
                yield return PadTap(replacement, GamepadButton.East);
                Assert.IsFalse(Placement(red).IsCarrying);
                Assert.AreEqual(before, Economy.GetGold(red));

                var tender = Zeppelin(red);
                var placement = Placement(red);
                float nearIsland = placement.Ship.position.x - 2f;
                AddGroundingTerritory(red, nearIsland);
                Move(tender, placement.Ship.position + Vector3.up * .52f);
                yield return PadTap(replacement, GamepadButton.South);
                yield return Until(() => placement.ShopOpen, "Pad docks at Red HQ");
                yield return PadTap(replacement, GamepadButton.DpadRight);
                yield return PadTap(replacement, GamepadButton.DpadRight);
                yield return PadTap(replacement, GamepadButton.South);
                Assert.IsTrue(placement.IsCarrying);
                yield return WaitForShipDeparture(tender);
                Assert.IsNotEmpty(Nodes(placement));
                Move(tender, NearX(Nodes(placement), nearIsland) + Vector2.up * 1.1f);
                yield return Until(() => placement.Captured, "Cannon captures legal ground");
                yield return PadTap(replacement, GamepadButton.South);
                Assert.IsFalse(placement.IsCarrying);
                CannonTower tower = null;
                yield return Until(() => tower = Object.FindFirstObjectByType<CannonTower>(), "Pad placed a real Cannon Tower");
                yield return Until(() => tower.GetComponent<BuildingConstruction>().Completed, "Cannon construction completes");
                Move(tender, tower.DockPoint.position);
                yield return PadTap(replacement, GamepadButton.South);
                var pilot = tender.GetComponent<ZeppelinTowerController>();
                Assert.AreSame(tower, pilot.DockedTower);
                float oldAim = tower.AimAngle;
                InputSystem.QueueStateEvent(replacement, new GamepadState { leftStick = Vector2.left });
                yield return new WaitForSecondsRealtime(.22f);
                InputSystem.QueueStateEvent(replacement, new GamepadState());
                yield return null;
                Assert.AreNotEqual(oldAim, tower.AimAngle);
                yield return PadTap(replacement, GamepadButton.South);
                Assert.Greater(tower.CooldownRemaining, 0);
                Assert.IsFalse(pilot.IsDocked);
                Assert.IsTrue(Placement(blue).ShopOpen, "Red gamepad cannot act on Blue");
            }
            finally
            {
                if (pad.added) InputSystem.RemoveDevice(pad);
                if (replacement.added) InputSystem.RemoveDevice(replacement);
            }
        }

        [UnityTest]
        public IEnumerator LocalDeviceTwoPadsStayAssignedDuringMatch()
        {
            LocalPvpDevices.AllowSharedKeyboard = false;
            var bluePad = InputSystem.AddDevice<Gamepad>();
            var redPad = InputSystem.AddDevice<Gamepad>();
            var unassigned = InputSystem.AddDevice<Gamepad>();
            try
            {
                yield return EnterCompetitivePreparation(BattleMode.LocalPvP);
                yield return PadTap(bluePad, GamepadButton.South);
                yield return PadTap(bluePad, GamepadButton.South);
                Assert.IsFalse(ui.IsArmyReady(0));
                yield return PadTap(bluePad, GamepadButton.South);
                Assert.IsTrue(ui.IsArmyReady(0));
                Assert.IsFalse(ui.SecondJoined);
                Assert.IsFalse(ui.launch.Busy);
                yield return PadTap(redPad, GamepadButton.South);
                Assert.IsFalse(ui.IsArmyReady(1));
                yield return PadTap(redPad, GamepadButton.South);
                yield return PadTap(redPad, GamepadButton.South);
                yield return Until(() => ui.launch.IsActive, "Two distinct pads launch Local PvP");
                const TerritoryOwner blue = TerritoryOwner.Blue, red = TerritoryOwner.Red;
                yield return KeyPress(Key.X, Key.Backspace);
                Assert.IsTrue(Zeppelin(blue).GetComponent<ZeppelinTowerController>().IsShipDocked);
                Assert.IsTrue(Zeppelin(red).GetComponent<ZeppelinTowerController>().IsShipDocked);

                yield return PadTap(bluePad, GamepadButton.East);
                yield return PadTap(redPad, GamepadButton.East);
                yield return WaitForShipDeparture(Zeppelin(blue));
                yield return WaitForShipDeparture(Zeppelin(red));
                var blueMotor = Zeppelin(blue).GetComponent<ZeppelinMotor>();
                var redMotor = Zeppelin(red).GetComponent<ZeppelinMotor>();
                InputSystem.QueueStateEvent(bluePad, new GamepadState { leftStick = Vector2.right });
                InputSystem.QueueStateEvent(redPad, new GamepadState { leftStick = Vector2.up });
                yield return null;
                yield return null;
                Assert.AreEqual(Vector2.right, Read<Vector2>(blueMotor, "moveInput"));
                Assert.AreEqual(Vector2.up, Read<Vector2>(redMotor, "moveInput"));
                InputSystem.RemoveDevice(redPad);
                InputSystem.QueueStateEvent(unassigned, new GamepadState { leftStick = Vector2.left });
                yield return null;
                yield return null;
                Assert.AreEqual(Vector2.zero, Read<Vector2>(blueMotor, "moveInput"));
                Assert.AreEqual(Vector2.zero, Read<Vector2>(redMotor, "moveInput"));
                Assert.AreEqual(0f,Time.timeScale);
                Assert.IsTrue(GameObject.Find("PauseMenu"));
                Assert.IsNull(ui.launch.Context.LocalDevices.Device(1));
                Assert.IsFalse(ui.launch.RestartSkirmish(),"Disconnected seat prevents restart");
                InputSystem.AddDevice(redPad);
                InputSystem.QueueStateEvent(bluePad,new GamepadState());
                InputSystem.QueueStateEvent(redPad,new GamepadState());
                yield return null;
                yield return null;
                Assert.AreSame(redPad,ui.launch.Context.LocalDevices.Device(1));
                yield return PadTap(bluePad,GamepadButton.Start);
                yield return Until(() => Time.timeScale > 0f,"Original gamepad reconnects before resume");
                yield return PadTap(redPad,GamepadButton.Start);
                yield return Until(() => Time.timeScale == 0f,"Assigned Red gamepad opens shared pause");
                yield return PadTap(bluePad,GamepadButton.South);
                Assert.AreEqual(0f,Time.timeScale,"Blue cannot operate Red's pause");
                yield return PadTap(redPad,GamepadButton.Start);
                yield return Until(() => Time.timeScale > 0f,"Red can close its own pause");
                InputSystem.RemoveDevice(bluePad);
                InputSystem.RemoveDevice(redPad);
                yield return KeyPress(Key.Escape);
                Assert.IsTrue(GameObject.Find("PauseMenu"),
                    "The existing emergency pause is available when both pads disconnect");
            }
            finally
            {
                foreach (var pad in new[] {bluePad, redPad, unassigned})
                    if (pad.added) InputSystem.RemoveDevice(pad);
            }
        }

        static IEnumerator PadTap(Gamepad pad, GamepadButton button)
        {
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return null;
            yield return null;
        }
    }
}
#endif
