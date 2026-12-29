using System.Text.Json.Nodes;
using IoTDeviceMonitor.Models;
using IoTDeviceMonitor.Repositories;

namespace IoTDeviceMonitor.Tests;

[TestClass]
public sealed class JsonDeviceRepositoryTests
{
    [TestMethod]
    public void SaveAndLoad_PreservesSensorAndActuator()
    {
        using var directory = new TemporaryDirectory();
        var repository = new JsonDeviceRepository(Path.Combine(directory.Path, "devices.json"));
        Device[] devices =
        [
            new SensorDevice("S1", "Room", "192.168.1.1", DeviceStatus.Online, "Motion"),
            new ActuatorDevice("A1", "Light", "192.168.1.2", DeviceStatus.Maintenance, "Relay")
        ];

        repository.SaveAll(devices);
        var loaded = repository.LoadAll();

        Assert.HasCount(2, loaded);
        Assert.IsInstanceOfType<SensorDevice>(loaded[0]);
        Assert.IsInstanceOfType<ActuatorDevice>(loaded[1]);
        Assert.AreEqual("Motion", ((SensorDevice)loaded[0]).SensorCategory);
        Assert.AreEqual("Relay", ((ActuatorDevice)loaded[1]).ActuatorCategory);
        for (var i = 0; i < devices.Length; i++)
        {
            Assert.AreEqual(devices[i].DeviceId, loaded[i].DeviceId);
            Assert.AreEqual(devices[i].Name, loaded[i].Name);
            Assert.AreEqual(devices[i].IpAddress, loaded[i].IpAddress);
            Assert.AreEqual(devices[i].Status, loaded[i].Status);
        }
    }

    [TestMethod]
    public void LoadAll_MissingFile_ReturnsEmptyCollection()
    {
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Path, "missing.json");
        var repository = new JsonDeviceRepository(path);

        var devices = repository.LoadAll();

        Assert.HasCount(0, devices);
        Assert.IsFalse(File.Exists(path));
    }

    [TestMethod]
    public void LoadAll_MalformedJson_ThrowsInvalidDataException()
    {
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Path, "devices.json");
        File.WriteAllText(path, "{broken");
        var repository = new JsonDeviceRepository(path);

        var error = Assert.ThrowsExactly<InvalidDataException>(() => repository.LoadAll());

        StringAssert.Contains(error.Message, "Invalid device data");
        Assert.AreEqual("{broken", File.ReadAllText(path));
    }

    [TestMethod]
    public void LoadAll_DuplicateIdsIgnoringCase_ThrowsInvalidDataException()
    {
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Path, "devices.json");
        var repository = new JsonDeviceRepository(path);
        repository.SaveAll(
        [
            new SensorDevice("S1", "Room", "192.168.1.1", DeviceStatus.Online, "Motion"),
            new ActuatorDevice("A1", "Light", "192.168.1.2", DeviceStatus.Offline, "Relay")
        ]);
        var json = JsonNode.Parse(File.ReadAllText(path))!.AsArray();
        json[1]!["deviceId"] = "s1";
        File.WriteAllText(path, json.ToJsonString());

        var error = Assert.ThrowsExactly<InvalidDataException>(() => repository.LoadAll());

        StringAssert.Contains(error.Message, "Duplicate device ID");
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "IoTDeviceMonitor-Test-" + Guid.NewGuid().ToString("N"));

        public TemporaryDirectory() => Directory.CreateDirectory(Path);

        public void Dispose()
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, recursive: true);
            }
        }
    }
}
