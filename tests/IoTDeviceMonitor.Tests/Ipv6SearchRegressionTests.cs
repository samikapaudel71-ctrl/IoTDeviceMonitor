using IoTDeviceMonitor.Models;
using IoTDeviceMonitor.Services;

namespace IoTDeviceMonitor.Tests;

[TestClass]
public sealed class Ipv6SearchRegressionTests
{
    [TestMethod]
    public void Search_ExpandedIpv6Address_FindsDeviceWithNormalizedAddress()
    {
        const string expandedAddress = "2001:0db8:0000:0000:0000:0000:0000:0001";
        var service = new DeviceService(new MemoryDeviceRepository(), new RecordingAuditLogger());
        var device = new SensorDevice("S1", "IPv6 Sensor", expandedAddress, DeviceStatus.Online, "Motion");
        service.Register(device);

        var results = service.Search(expandedAddress);

        Assert.HasCount(1, results);
        Assert.AreSame(device, results[0]);
    }

    [TestMethod]
    public void Search_CompressedIpv6Address_FindsDeviceRegisteredWithExpandedAddress()
    {
        const string expandedAddress = "2001:0db8:0000:0000:0000:0000:0000:0001";
        var service = new DeviceService(new MemoryDeviceRepository(), new RecordingAuditLogger());
        var device = new SensorDevice("S1", "IPv6 Sensor", expandedAddress, DeviceStatus.Online, "Motion");
        service.Register(device);

        var results = service.Search("2001:db8::1");

        Assert.HasCount(1, results);
        Assert.AreSame(device, results[0]);
    }

    [TestMethod]
    public void Search_PartialIpText_StillFindsMatchingDevice()
    {
        var service = new DeviceService(new MemoryDeviceRepository(), new RecordingAuditLogger());
        var device = new SensorDevice("S1", "Room Sensor", "192.168.1.42", DeviceStatus.Online, "Motion");
        service.Register(device);

        var results = service.Search("168.1");

        Assert.HasCount(1, results);
        Assert.AreSame(device, results[0]);
    }
}
