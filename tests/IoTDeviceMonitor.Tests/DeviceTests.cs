using IoTDeviceMonitor.Models;

namespace IoTDeviceMonitor.Tests;

[TestClass]
public sealed class DeviceTests
{
    [TestMethod]
    public void SensorConstructor_ValidInput_TrimsFields()
    {
        var device = new SensorDevice(" S1 ", " Room Sensor ", " 192.168.1.1 ", DeviceStatus.Online, " Motion ");

        Assert.AreEqual("S1", device.DeviceId);
        Assert.AreEqual("Room Sensor", device.Name);
        Assert.AreEqual("192.168.1.1", device.IpAddress);
        Assert.AreEqual("Motion", device.SensorCategory);
        Assert.AreEqual(DeviceStatus.Online, device.Status);
    }

    [TestMethod]
    public void SensorConstructor_WhitespaceId_ThrowsArgumentException()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            new SensorDevice("  ", "Room Sensor", "192.168.1.1", DeviceStatus.Online, "Motion"));
    }

    [TestMethod]
    public void SensorConstructor_InvalidIp_ThrowsArgumentException()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            new SensorDevice("S1", "Room Sensor", "invalid-ip", DeviceStatus.Online, "Motion"));
    }

    [TestMethod]
    public void SensorConstructor_UndefinedStatus_ThrowsArgumentOutOfRangeException()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            new SensorDevice("S1", "Room Sensor", "192.168.1.1", (DeviceStatus)99, "Motion"));
    }
}
