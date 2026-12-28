using System.Globalization;
using System.Text;
using IoTDeviceMonitor.Models;

namespace IoTDeviceMonitor.Services;

public sealed class HealthReportService
{
    public void Export(IReadOnlyCollection<Device> devices, string path)
    {
        ArgumentNullException.ThrowIfNull(devices);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var fullPath = Path.GetFullPath(path);
        var generatedUtc = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        var online = devices.Count(device => device.Status == DeviceStatus.Online);
        var offline = devices.Count(device => device.Status == DeviceStatus.Offline);
        var maintenance = devices.Count(device => device.Status == DeviceStatus.Maintenance);

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            using var writer = new StreamWriter(fullPath, append: false, new UTF8Encoding(false));
            WriteRow(writer, "RowType", "GeneratedUtc", "TotalDevices", "OnlineCount", "OfflineCount",
                "MaintenanceCount", "DeviceId", "DeviceName", "IpAddress", "DeviceType", "Status");
            WriteRow(writer, "Summary", generatedUtc, devices.Count.ToString(CultureInfo.InvariantCulture),
                online.ToString(CultureInfo.InvariantCulture), offline.ToString(CultureInfo.InvariantCulture),
                maintenance.ToString(CultureInfo.InvariantCulture), "", "", "", "", "");

            foreach (var device in devices.Where(device => device.Status is DeviceStatus.Offline or DeviceStatus.Maintenance))
            {
                var type = device switch
                {
                    SensorDevice => "Sensor",
                    ActuatorDevice => "Actuator",
                    _ => throw new InvalidOperationException("Unsupported device type in health report.")
                };
                WriteRow(writer, "Device", "", "", "", "", "", device.DeviceId, device.Name,
                    device.IpAddress, type, device.Status.ToString());
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new IOException($"Unable to write health report to '{fullPath}': {exception.Message}", exception);
        }
    }

    private static void WriteRow(TextWriter writer, params string[] fields)
    {
        // Quoting every field also preserves commas, quotes and embedded line breaks.
        writer.WriteLine(string.Join(",", fields.Select(field => "\"" + field.Replace("\"", "\"\"") + "\"")));
    }
}
