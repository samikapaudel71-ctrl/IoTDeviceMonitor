using System.Globalization;
using IoTDeviceMonitor.Models;
using IoTDeviceMonitor.Services;

namespace IoTDeviceMonitor.Tests;

[TestClass]
public sealed class HealthReportServiceTests
{
    [TestMethod]
    public void Export_MixedStatuses_WritesCountsAndUtcTimestamp()
    {
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Path, "reports", "health.csv");
        var before = DateTimeOffset.UtcNow;
        new HealthReportService().Export(CreateDevices(), path);
        var after = DateTimeOffset.UtcNow;

        var rows = File.ReadAllLines(path);
        Assert.HasCount(4, rows);
        var summary = rows[1].Trim('"').Split("\",\"");
        Assert.AreEqual("Summary", summary[0]);
        var generated = DateTimeOffset.Parse(summary[1], CultureInfo.InvariantCulture);
        Assert.AreEqual(TimeSpan.Zero, generated.Offset);
        Assert.IsTrue(generated >= before && generated <= after);
        Assert.AreEqual("3", summary[2]);
        Assert.AreEqual("1", summary[3]);
        Assert.AreEqual("1", summary[4]);
        Assert.AreEqual("1", summary[5]);
    }

    [TestMethod]
    public void Export_MixedStatuses_WritesOnlyOfflineAndMaintenanceDetails()
    {
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Path, "health.csv");
        new HealthReportService().Export(CreateDevices(), path);

        var rows = File.ReadAllLines(path);
        Assert.HasCount(4, rows);
        Assert.AreEqual("\"Device\",\"\",\"\",\"\",\"\",\"\",\"S2\",\"Hall\",\"192.168.1.2\",\"Sensor\",\"Offline\"", rows[2]);
        Assert.AreEqual("\"Device\",\"\",\"\",\"\",\"\",\"\",\"A1\",\"Light\",\"192.168.1.3\",\"Actuator\",\"Maintenance\"", rows[3]);
    }

    [TestMethod]
    public void Export_NameWithCommaAndQuotes_EscapesCsvField()
    {
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Path, "health.csv");
        Device[] devices =
        [
            new SensorDevice("S1", "Room, \"North\"", "192.168.1.1", DeviceStatus.Offline, "Motion")
        ];

        new HealthReportService().Export(devices, path);

        var rows = File.ReadAllLines(path);
        Assert.HasCount(3, rows);
        StringAssert.Contains(rows[2], "\"Room, \"\"North\"\"\"");
    }

    [TestMethod]
    public void Export_PathIsDirectory_ReportsWriteFailure()
    {
        using var directory = new TemporaryDirectory();

        var error = Assert.ThrowsExactly<IOException>(() =>
            new HealthReportService().Export(CreateDevices(), directory.Path));

        StringAssert.Contains(error.Message, "Unable to write health report");
        StringAssert.Contains(error.Message, directory.Path);
        Assert.IsTrue(error.InnerException is IOException or UnauthorizedAccessException);
        Assert.IsTrue(Directory.Exists(directory.Path));
    }

    private static Device[] CreateDevices() =>
    [
        new SensorDevice("S1", "Room", "192.168.1.1", DeviceStatus.Online, "Motion"),
        new SensorDevice("S2", "Hall", "192.168.1.2", DeviceStatus.Offline, "Motion"),
        new ActuatorDevice("A1", "Light", "192.168.1.3", DeviceStatus.Maintenance, "Relay")
    ];

    private sealed class TemporaryDirectory : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "IoTDeviceMonitor-HealthTest-" + Guid.NewGuid().ToString("N"));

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
