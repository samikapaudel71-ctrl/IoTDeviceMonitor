using IoTDeviceMonitor.Models;
using IoTDeviceMonitor.Services;

namespace IoTDeviceMonitor.Tests;

[TestClass]
public sealed class DeviceServiceTests
{
    private static SensorDevice CreateSensor(string id = "S1", string name = "Room Sensor",
        string ip = "192.168.1.1", DeviceStatus status = DeviceStatus.Online) =>
        new(id, name, ip, status, "Motion");

    [TestMethod]
    public void Register_ValidDevice_SavesAndListsDevice()
    {
        var repository = new MemoryDeviceRepository();
        var logger = new RecordingAuditLogger();
        var service = new DeviceService(repository, logger);
        var device = CreateSensor();

        service.Register(device);

        Assert.HasCount(1, service.GetDevices());
        Assert.AreSame(device, service.GetDevices()[0]);
        Assert.AreEqual(1, repository.SaveCount);
        Assert.AreEqual("S1", repository.LoadAll()[0].DeviceId);
        Assert.HasCount(1, logger.GetRecent(10));
    }

    [TestMethod]
    public void Register_DuplicateIdIgnoringCase_RejectsWithoutSaving()
    {
        var repository = new MemoryDeviceRepository();
        var logger = new RecordingAuditLogger();
        var service = new DeviceService(repository, logger);
        service.Register(CreateSensor("S1"));

        Assert.ThrowsExactly<ArgumentException>(() => service.Register(CreateSensor("s1")));

        Assert.HasCount(1, service.GetDevices());
        Assert.AreEqual(1, repository.SaveCount);
        Assert.HasCount(1, logger.GetRecent(10));
    }

    [TestMethod]
    public void UpdateStatus_ExistingSensor_PreservesTypeAndIdentity()
    {
        var repository = new MemoryDeviceRepository();
        var service = new DeviceService(repository, new RecordingAuditLogger());
        var original = CreateSensor();
        service.Register(original);

        service.UpdateStatus("s1", DeviceStatus.Offline);

        var updated = service.GetDevices()[0];
        Assert.IsInstanceOfType<SensorDevice>(updated);
        Assert.AreNotSame(original, updated);
        Assert.AreEqual(DeviceStatus.Online, original.Status);
        Assert.AreEqual(DeviceStatus.Offline, updated.Status);
        Assert.AreEqual("S1", updated.DeviceId);
        Assert.AreEqual("Motion", ((SensorDevice)updated).SensorCategory);
        Assert.AreEqual(DeviceStatus.Offline, repository.LoadAll()[0].Status);
    }

    [TestMethod]
    public void UpdateStatus_UnknownId_ThrowsWithoutSaving()
    {
        var repository = new MemoryDeviceRepository();
        var service = new DeviceService(repository, new RecordingAuditLogger());
        service.Register(CreateSensor());

        Assert.ThrowsExactly<KeyNotFoundException>(() => service.UpdateStatus("missing", DeviceStatus.Offline));

        Assert.AreEqual(1, repository.SaveCount);
        Assert.AreEqual(DeviceStatus.Online, service.GetDevices()[0].Status);
    }

    [TestMethod]
    public void Search_IdIgnoringCase_ReturnsMatchingDevice()
    {
        var service = new DeviceService(new MemoryDeviceRepository(), new RecordingAuditLogger());
        service.Register(CreateSensor("S1", "Room Sensor"));
        service.Register(CreateSensor("S2", "Hall Sensor", "192.168.1.2"));

        var results = service.Search("s1");

        Assert.HasCount(1, results);
        Assert.AreEqual("S1", results[0].DeviceId);
    }

    [TestMethod]
    public void Search_PartialNameIgnoringCase_ReturnsMatchingDevices()
    {
        var service = new DeviceService(new MemoryDeviceRepository(), new RecordingAuditLogger());
        service.Register(CreateSensor("S1", "Room Sensor"));
        service.Register(CreateSensor("S2", "Room Monitor", "192.168.1.2"));
        service.Register(CreateSensor("S3", "Hall Sensor", "192.168.1.3"));

        var results = service.Search("rOoM");

        Assert.HasCount(2, results);
        CollectionAssert.AreEquivalent(new[] { "S1", "S2" }, results.Select(device => device.DeviceId).ToArray());
    }
}
