using System.Reflection;
using DS4Windows;

namespace DS4WindowsTests
{
    [TestClass]
    public class HidDeviceCloseTests
    {
        private string path;
        private HidDevice device;

        // A normal file stands in for the controller: opening and closing work the same way
        [TestInitialize]
        public void OpenDevice()
        {
            path = Path.GetTempFileName();
            File.WriteAllBytes(path, new byte[64]);
            device = (HidDevice)Activator.CreateInstance(typeof(HidDevice),
                BindingFlags.Instance | BindingFlags.NonPublic, null,
                new object[] { path, null, null }, null);
            device.OpenDevice(true);
            Assert.IsTrue(device.IsOpen);
        }

        [TestCleanup]
        public void DeleteFile()
        {
            device.CloseDevice();
            File.Delete(path);
        }

        [TestMethod]
        public void CloseReleasesTheDevice()
        {
            // Opened exclusively, so nobody else can open it until it is really closed
            Assert.ThrowsException<IOException>(() => File.OpenRead(path).Dispose());

            device.CloseDevice();

            Assert.IsFalse(device.IsOpen);
            File.OpenRead(path).Dispose();
        }

        [TestMethod]
        public void CallsAfterCloseFailWithoutException()
        {
            Assert.AreEqual(HidDevice.ReadStatus.Success, device.ReadFile(new byte[64]));

            device.CloseDevice();

            byte[] buffer = new byte[64];
            Assert.AreEqual(HidDevice.ReadStatus.ReadError, device.ReadFile(buffer));
            Assert.IsFalse(device.WriteOutputReportViaInterrupt(buffer, 0));
            Assert.IsFalse(device.WriteOutputReportViaControl(buffer));
            Assert.IsFalse(device.WriteFeatureReport(buffer));
            Assert.IsFalse(device.readFeatureData(buffer));
            device.CancelIO();
        }

        [TestMethod]
        public void CanOpenAgainAfterClose()
        {
            device.CloseDevice();
            device.CloseDevice();

            device.OpenDevice(true);

            Assert.IsTrue(device.IsOpen);
            Assert.AreEqual(HidDevice.ReadStatus.Success, device.ReadFile(new byte[64]));
        }
    }
}
