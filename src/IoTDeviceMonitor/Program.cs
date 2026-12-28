using IoTDeviceMonitor.ConsoleUI;
using IoTDeviceMonitor.Logging;
using IoTDeviceMonitor.Repositories;
using IoTDeviceMonitor.Services;

namespace IoTDeviceMonitor;

internal static class Program
{
    private static void Main(string[] args)
    {
        try
        {
            var root = FindProjectRoot();
            var repository = new JsonDeviceRepository(Path.Combine(root, "data", "devices.json"));
            var logger = new TextAuditLogger(Path.Combine(root, "logs", "events.txt"));
            var devices = new DeviceService(repository, logger);
            var reports = new HealthReportService();
            var reportPath = Path.Combine(root, "reports", "device-health.csv");
            new ConsoleMenu(devices, logger, reports, reportPath).Run();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or InvalidDataException or ArgumentException or InvalidOperationException)
        {
            Console.Error.WriteLine($"Unable to start IoT Device Monitor: {exception.Message}");
            Environment.ExitCode = 1;
        }
    }

    private static string FindProjectRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "IoTDeviceMonitor.sln")))
            {
                return directory.FullName;
            }
        }

        return Directory.GetCurrentDirectory();
    }
}
