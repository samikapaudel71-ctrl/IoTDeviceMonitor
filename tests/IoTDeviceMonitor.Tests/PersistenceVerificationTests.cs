using System.Text.Json.Nodes;
using IoTDeviceMonitor.Logging;
using IoTDeviceMonitor.Models;
using IoTDeviceMonitor.Repositories;

namespace IoTDeviceMonitor.Tests;

[TestClass]
public sealed class PersistenceVerificationTests
{
    [TestMethod]
    public void Log_AppendsEvents_GetRecentReturnsNewestFirst()
    {
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Path, "logs", "events.txt");
        var logger = new TextAuditLogger(path);

        logger.Log("First event");
        logger.Log("Second event");

        var lines = File.ReadAllLines(path);
        Assert.HasCount(2, lines);
        StringAssert.EndsWith(lines[0], " | First event");
        StringAssert.EndsWith(lines[1], " | Second event");
        Assert.IsTrue(DateTimeOffset.TryParse(lines[0].Split(" | ")[0], out var timestamp));
        Assert.AreEqual(TimeSpan.Zero, timestamp.Offset);
        CollectionAssert.AreEqual(new[] { lines[1], lines[0] }, logger.GetRecent(2).ToArray());
        CollectionAssert.AreEqual(new[] { lines[1] }, logger.GetRecent(1).ToArray());
    }

    [TestMethod]
    public void GetRecent_MissingFile_ReturnsEmptyWithoutCreatingFile()
    {
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Path, "missing", "events.txt");
        var logger = new TextAuditLogger(path);

        Assert.HasCount(0, logger.GetRecent(10));
        Assert.IsFalse(File.Exists(path));
        Assert.IsFalse(Directory.Exists(Path.GetDirectoryName(path)));
    }

    [TestMethod]
    public void Log_PathIsDirectory_ReportsWriteFailure()
    {
        using var directory = new TemporaryDirectory();
        var logger = new TextAuditLogger(directory.Path);

        var error = Assert.ThrowsExactly<IOException>(() => logger.Log("Test event"));

        StringAssert.Contains(error.Message, "Unable to append");
        StringAssert.Contains(error.Message, directory.Path);
        Assert.IsTrue(error.InnerException is IOException or UnauthorizedAccessException);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void GetRecent_NonPositiveCount_Throws(int count)
    {
        using var directory = new TemporaryDirectory();
        var logger = new TextAuditLogger(Path.Combine(directory.Path, "events.txt"));

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => logger.GetRecent(count));
    }

    [TestMethod]
    [DataRow("\"Online, Offline\"")]
    [DataRow("1")]
    [DataRow("\"Unknown\"")]
    [DataRow("null")]
    [DataRow("true")]
    public void LoadAll_InvalidStatus_ThrowsInvalidDataException(string statusJson)
    {
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Path, "devices.json");
        var repository = new JsonDeviceRepository(path);
        repository.SaveAll([new SensorDevice("S1", "Room", "192.168.1.1", DeviceStatus.Online, "Motion")]);
        var json = JsonNode.Parse(File.ReadAllText(path))!.AsArray();
        json[0]!["status"] = JsonNode.Parse(statusJson);
        var invalid = json.ToJsonString();
        File.WriteAllText(path, invalid);

        var error = Assert.ThrowsExactly<InvalidDataException>(() => repository.LoadAll());

        StringAssert.Contains(error.Message, "Invalid device data");
        Assert.AreEqual(invalid, File.ReadAllText(path));
    }

    [TestMethod]
    public void SaveAll_ExistingFile_ReplacesDataAndLeavesNoTemporaryFiles()
    {
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Path, "devices.json");
        var repository = new JsonDeviceRepository(path);
        repository.SaveAll([new SensorDevice("S1", "Room", "192.168.1.1", DeviceStatus.Online, "Motion")]);

        repository.SaveAll([new ActuatorDevice("A1", "Light", "192.168.1.2", DeviceStatus.Maintenance, "Relay")]);

        var loaded = repository.LoadAll();
        Assert.HasCount(1, loaded);
        Assert.IsInstanceOfType<ActuatorDevice>(loaded[0]);
        Assert.AreEqual("A1", loaded[0].DeviceId);
        CollectionAssert.AreEqual(new[] { path }, Directory.GetFiles(directory.Path));
    }

    [TestMethod]
    public void SaveAll_DestinationIsDirectory_CleansUpTemporaryFile()
    {
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Path, "devices.json");
        Directory.CreateDirectory(path);
        var repository = new JsonDeviceRepository(path);

        var error = Assert.ThrowsExactly<IOException>(() =>
            repository.SaveAll([new SensorDevice("S1", "Room", "192.168.1.1", DeviceStatus.Online, "Motion")]));

        StringAssert.Contains(error.Message, "Unable to save device data");
        Assert.IsTrue(Directory.Exists(path));
        Assert.HasCount(0, Directory.GetFiles(directory.Path));
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "IoTDeviceMonitor-PersistenceTest-" + Guid.NewGuid().ToString("N"));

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
