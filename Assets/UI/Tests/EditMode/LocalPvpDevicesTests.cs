using NUnit.Framework;
using PirateGame.Gameplay;
using UnityEngine.InputSystem;

namespace PirateGame.UI.Tests
{
    public sealed class LocalPvpDevicesTests
    {
        [Test]
        public void MatchSnapshotKeepsDeviceIdentityAcrossDisconnect()
        {
            var blue = InputSystem.AddDevice<Keyboard>();
            var red = InputSystem.AddDevice<Gamepad>();
            var unrelated = InputSystem.AddDevice<Gamepad>();
            try
            {
                var devices = new LocalPvpDevices();
                Assert.IsTrue(devices.TryAssign(0,blue));
                Assert.IsTrue(devices.TryAssign(1,red));
                var context = new BattleLaunchContext(BattleMode.LocalPvP,0,0,
                    BattleCards.Starters,BattleCards.Starters,localDevices:devices);
                Assert.IsTrue(context.LocalRosterComplete);
                InputSystem.RemoveDevice(red);
                Assert.IsFalse(context.LocalRosterComplete);
                Assert.IsNull(context.AssignedLocalDevice(1));
                Assert.AreSame(blue,context.AssignedLocalDevice(0));
                Assert.AreNotSame(unrelated,context.AssignedLocalDevice(1));
                InputSystem.AddDevice(red);
                Assert.IsTrue(context.LocalRosterComplete);
                Assert.AreSame(red,context.AssignedLocalDevice(1));
            }
            finally
            {
                foreach (var device in new InputDevice[] { blue,red,unrelated })
                    if (device.added) InputSystem.RemoveDevice(device);
            }
        }

        [Test]
        public void OnlyDistinctDevicesOrExplicitEditorKeyboardPairCanCompleteRoster()
        {
            bool previous = LocalPvpDevices.AllowSharedKeyboard;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var secondKeyboard = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();
            var secondPad = InputSystem.AddDevice<Gamepad>();
            try
            {
                LocalPvpDevices.AllowSharedKeyboard = false;
                var devices = new LocalPvpDevices();
                Assert.IsTrue(devices.TryAssign(0, keyboard));
                Assert.IsFalse(devices.TryAssign(1, keyboard));
                Assert.IsFalse(devices.TryAssign(1, secondKeyboard));
                Assert.IsFalse(devices.Complete);
                Assert.IsTrue(devices.TryAssign(1, pad));
                Assert.IsTrue(devices.Complete);
                Assert.AreEqual(2, devices.Remove(pad));
                Assert.IsFalse(devices.Complete);
                Assert.AreSame(keyboard, devices.Device(0));

                var twoPads = new LocalPvpDevices();
                Assert.IsTrue(twoPads.TryAssign(0, pad));
                Assert.IsFalse(twoPads.TryAssign(1, pad));
                Assert.IsFalse(twoPads.TryAssign(1, keyboard));
                Assert.IsTrue(twoPads.TryAssign(1, secondPad));

                LocalPvpDevices.AllowSharedKeyboard = true;
                Assert.IsTrue(devices.TryAssign(1, keyboard));
                Assert.IsTrue(devices.Complete);
                Assert.IsTrue(devices.ArrowKeys(1));
                LocalPvpDevices.AllowSharedKeyboard = false;
                Assert.IsFalse(devices.Complete);
                Assert.AreEqual(2, devices.RemoveUnavailable());
                Assert.AreSame(keyboard, devices.Device(0));
            }
            finally
            {
                LocalPvpDevices.AllowSharedKeyboard = previous;
                foreach (var device in new InputDevice[] { keyboard, secondKeyboard, pad, secondPad })
                    if (device.added) InputSystem.RemoveDevice(device);
            }
        }
    }
}
