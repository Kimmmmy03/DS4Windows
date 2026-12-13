using System.Threading;
using DS4Windows;
using DS4WinWPF.DS4Control;

namespace DS4WindowsTests
{
    [TestClass]
    public class OutputSlotHoldTests
    {
        private class FakeOutDevice : OutputDevice
        {
            public int Disconnects;
            public int Resets;
            public override void ConvertandSendReport(DS4State state, int device) { }
            public override void Connect() { }
            public override void Disconnect() => Interlocked.Increment(ref Disconnects);
            public override void ResetState(bool submit = true) => Resets++;
            public override string GetDeviceType() => OutContType.DS4.ToString();
            public override void RemoveFeedbacks() { }
            public override void RemoveFeedback(int inIdx) { }
        }

        private readonly OutputSlotManager manager = new OutputSlotManager();
        private readonly FakeOutDevice device = new FakeOutDevice();
        private OutSlotDevice slot;

        [TestInitialize]
        public void PluginDevice()
        {
            manager.DeferredPlugin(device, 0, "test",
                new OutputDevice[ControlService.CURRENT_DS4_CONTROLLER_LIMIT], OutContType.DS4);
            slot = manager.GetOutSlotDevice(device);
        }

        [TestMethod]
        public void HeldDeviceIsRemovedWhenTimeEnds()
        {
            manager.HoldForReconnect(slot, 100);
            Assert.AreEqual(1, device.Resets);
            Assert.AreEqual(0, device.Disconnects);
            Assert.AreEqual(OutSlotDevice.AttachedStatus.Attached, slot.CurrentAttachedStatus);

            Assert.IsTrue(SpinWait.SpinUntil(() =>
                slot.CurrentAttachedStatus == OutSlotDevice.AttachedStatus.UnAttached, 3000));
            Assert.AreEqual(1, device.Disconnects);
            Assert.IsNull(manager.TakeUnboundSlot(OutContType.DS4));
        }

        [TestMethod]
        public void ReconnectTakesOverTheSameDevice()
        {
            manager.HoldForReconnect(slot, 100);
            Assert.AreSame(slot, manager.TakeUnboundSlot(OutContType.DS4));
            Assert.AreEqual(OutSlotDevice.InputBound.Bound, slot.CurrentInputBound);

            Thread.Sleep(500);
            Assert.AreEqual(0, device.Disconnects);
            Assert.AreSame(device, slot.OutputDevice);
        }

        [TestMethod]
        public void SecondDropoutStartsTheTimeAgain()
        {
            manager.HoldForReconnect(slot, 100);
            manager.TakeUnboundSlot(OutContType.DS4);
            manager.HoldForReconnect(slot, 60000);

            Thread.Sleep(500);
            Assert.AreEqual(0, device.Disconnects);
        }

        [TestMethod]
        public void PermanentSlotIsNotRemoved()
        {
            manager.HoldForReconnect(slot, 100);
            slot.CurrentReserveStatus = OutSlotDevice.ReserveStatus.Permanent;

            Thread.Sleep(500);
            Assert.AreEqual(0, device.Disconnects);
        }
    }
}
