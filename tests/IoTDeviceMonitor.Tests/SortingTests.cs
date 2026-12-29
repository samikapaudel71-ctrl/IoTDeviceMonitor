using IoTDeviceMonitor.Models;
using IoTDeviceMonitor.Sorting;

namespace IoTDeviceMonitor.Tests;

[TestClass]
public sealed class SortingTests
{
    private static Device[] CreateDevices() =>
    [
        new SensorDevice("Z1", "Zulu", "192.168.1.1", DeviceStatus.Online, "Motion"),
        new SensorDevice("B2", "alpha", "192.168.1.2", DeviceStatus.Offline, "Motion"),
        new ActuatorDevice("A1", "ALPHA", "192.168.1.3", DeviceStatus.Maintenance, "Light"),
        new SensorDevice("B1", "Beta", "192.168.1.4", DeviceStatus.Online, "Temperature")
    ];

    [TestMethod]
    public void ManualSort_OrdersByNameIgnoringCase()
    {
        var sorted = new ManualInsertionSortByName().Sort(CreateDevices());

        CollectionAssert.AreEqual(new[] { "A1", "B2", "B1", "Z1" },
            sorted.Select(device => device.DeviceId).ToArray());
    }

    [TestMethod]
    public void ManualSort_EqualNames_OrdersById()
    {
        Device[] devices =
        [
            new SensorDevice("S2", "Room", "192.168.1.1", DeviceStatus.Online, "Motion"),
            new SensorDevice("s1", "ROOM", "192.168.1.2", DeviceStatus.Online, "Motion")
        ];

        var sorted = new ManualInsertionSortByName().Sort(devices);

        CollectionAssert.AreEqual(new[] { "s1", "S2" }, sorted.Select(device => device.DeviceId).ToArray());
    }

    [TestMethod]
    public void BuiltInSort_OrdersByNameThenId()
    {
        var sorted = new BuiltInSortByName().Sort(CreateDevices());

        CollectionAssert.AreEqual(new[] { "A1", "B2", "B1", "Z1" },
            sorted.Select(device => device.DeviceId).ToArray());
    }

    [TestMethod]
    public void BuiltInSort_MatchesManualSort()
    {
        var devices = CreateDevices();
        var manual = new ManualInsertionSortByName().Sort(devices);
        var builtIn = new BuiltInSortByName().Sort(devices);

        CollectionAssert.AreEqual(manual.Select(device => device.DeviceId).ToArray(),
            builtIn.Select(device => device.DeviceId).ToArray());
        Assert.AreEqual("Z1", devices[0].DeviceId);
    }
}
