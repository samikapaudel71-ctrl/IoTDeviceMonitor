using IoTDeviceMonitor.Interfaces;
using IoTDeviceMonitor.Models;
using IoTDeviceMonitor.Services;

namespace IoTDeviceMonitor.Tests;

[TestClass]
public sealed class ErrorHandlingTests
{
    [TestMethod]
    public void UpdateStatus_SaveFails_LeavesMemoryAndAuditUnchanged()
    {
        var original = new SensorDevice("S1", "Room", "192.168.1.1", DeviceStatus.Online, "Motion");
        var repository = new FailingSaveRepository(original);
        var logger = new RecordingAuditLogger();
        var service = new DeviceService(repository, logger);

        Assert.ThrowsExactly<IOException>(() => service.UpdateStatus("S1", DeviceStatus.Offline));

        Assert.HasCount(1, service.GetDevices());
        Assert.AreSame(original, service.GetDevices()[0]);
        Assert.AreEqual(DeviceStatus.Online, service.GetDevices()[0].Status);
        Assert.HasCount(0, logger.GetRecent(10));
    }

    [TestMethod]
    public void UpdateStatus_AuditFailsAfterSave_PreservesChangeAndReportsError()
    {
        var original = new SensorDevice("S1", "Room", "192.168.1.1", DeviceStatus.Online, "Motion");
        var repository = new MemoryDeviceRepository();
        repository.SaveAll([original]);
        var service = new DeviceService(repository, new FailingAuditLogger());

        var error = Assert.ThrowsExactly<InvalidOperationException>(() =>
            service.UpdateStatus("S1", DeviceStatus.Maintenance));

        StringAssert.Contains(error.Message, "saved");
        StringAssert.Contains(error.Message, "audit");
        Assert.IsInstanceOfType<IOException>(error.InnerException);
        Assert.AreEqual(DeviceStatus.Maintenance, service.GetDevices()[0].Status);
        Assert.AreEqual(DeviceStatus.Maintenance, repository.LoadAll()[0].Status);
        Assert.AreEqual(DeviceStatus.Online, original.Status);
    }

    private sealed class FailingSaveRepository(Device device) : IDeviceRepository
    {
        public IReadOnlyList<Device> LoadAll() => new[] { device };

        public void SaveAll(IReadOnlyCollection<Device> devices) => throw new IOException("Simulated save failure.");
    }

    private sealed class FailingAuditLogger : IAuditLogger
    {
        public void Log(string message) => throw new IOException("Simulated audit failure.");

        public IReadOnlyList<string> GetRecent(int count) => Array.Empty<string>();
    }
}
