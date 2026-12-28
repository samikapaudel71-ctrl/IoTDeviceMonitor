using IoTDeviceMonitor.Interfaces;
using IoTDeviceMonitor.Models;
using IoTDeviceMonitor.Services;
using IoTDeviceMonitor.Sorting;

namespace IoTDeviceMonitor.ConsoleUI;

public sealed class ConsoleMenu
{
    private readonly DeviceService _devices;
    private readonly IAuditLogger _auditLogger;
    private readonly HealthReportService _healthReports;
    private readonly string _reportPath;

    public ConsoleMenu(DeviceService devices, IAuditLogger auditLogger, HealthReportService healthReports, string reportPath)
    {
        _devices = devices;
        _auditLogger = auditLogger;
        _healthReports = healthReports;
        _reportPath = reportPath;
    }

    public void Run()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("=== IoT Device Monitor ===");
            Console.WriteLine($"Registered devices: {_devices.GetDevices().Count}");
            Console.WriteLine("1. Register sensor");
            Console.WriteLine("2. Register actuator");
            Console.WriteLine("3. List devices");
            Console.WriteLine("4. Search devices");
            Console.WriteLine("5. Update device status");
            Console.WriteLine("6. Sort by name (manual insertion sort)");
            Console.WriteLine("7. Sort by name (built-in sort)");
            Console.WriteLine("8. Recent audit activity");
            Console.WriteLine("9. Export health CSV");
            Console.WriteLine("10. Fleet dashboard");
            Console.WriteLine("0. Exit");
            Console.Write("Choose an option > ");

            var choice = Console.ReadLine()?.Trim();
            if (choice is null or "0")
            {
                Console.WriteLine("Goodbye.");
                return;
            }

            try
            {
                switch (choice)
                {
                    case "1": RegisterDevice(sensor: true); break;
                    case "2": RegisterDevice(sensor: false); break;
                    case "3": DisplayDevices(_devices.GetDevices()); break;
                    case "4": SearchDevices(); break;
                    case "5": UpdateStatus(); break;
                    case "6": SortDevices(new ManualInsertionSortByName()); break;
                    case "7": SortDevices(new BuiltInSortByName()); break;
                    case "8": ShowRecentActivity(); break;
                    case "9": ExportHealthReport(); break;
                    case "10": ShowDashboard(); break;
                    default: Console.WriteLine("Invalid choice. Select a number from 0 to 10."); break;
                }
            }
            catch (Exception exception) when (exception is ArgumentException or KeyNotFoundException
                or IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                Console.WriteLine($"Error: {exception.Message}");
            }
        }
    }

    private void RegisterDevice(bool sensor)
    {
        Console.WriteLine("Enter :back at any prompt to return to the main menu.");
        var id = ReadRequired("Device ID");
        if (id is null) return;
        var name = ReadRequired("Device name");
        if (name is null) return;
        var ip = ReadRequired("IP address");
        if (ip is null) return;
        var category = ReadRequired(sensor ? "Sensor category" : "Actuator category");
        if (category is null) return;
        var status = ReadStatus();
        if (status is null) return;

        Device device = sensor
            ? new SensorDevice(id, name, ip, status.Value, category)
            : new ActuatorDevice(id, name, ip, status.Value, category);
        _devices.Register(device);
        Console.WriteLine("Device registered successfully.");
    }

    private void SearchDevices()
    {
        Console.WriteLine("Enter :back to return to the main menu.");
        var query = ReadRequired("Search by ID, name or IP");
        if (query is null) return;
        var results = _devices.Search(query);
        Console.WriteLine($"Search results: {results.Count}");
        DisplayDevices(results);
    }

    private void UpdateStatus()
    {
        Console.WriteLine("Enter :back to return to the main menu.");
        var id = ReadRequired("Device ID");
        if (id is null) return;
        var status = ReadStatus();
        if (status is null) return;
        _devices.UpdateStatus(id, status.Value);
        Console.WriteLine("Device status updated successfully.");
    }

    private void SortDevices(IDeviceSortStrategy strategy)
    {
        DisplayDevices(strategy.Sort(_devices.GetDevices()));
    }

    private void ShowDashboard()
    {
        var devices = _devices.GetDevices();
        var byStatus = devices.ToLookup(device => device.Status);

        Console.WriteLine("=== Fleet dashboard ===");
        Console.WriteLine($"Total registered: {devices.Count}");
        Console.WriteLine($"Online: {byStatus[DeviceStatus.Online].Count()}");
        Console.WriteLine($"Offline: {byStatus[DeviceStatus.Offline].Count()}");
        Console.WriteLine($"Maintenance: {byStatus[DeviceStatus.Maintenance].Count()}");

        if (devices.Count == 0)
        {
            Console.WriteLine("No devices registered yet.");
            return;
        }

        ShowDashboardPreview("Offline", byStatus[DeviceStatus.Offline]);
        ShowDashboardPreview("Maintenance", byStatus[DeviceStatus.Maintenance]);
    }

    private static void ShowDashboardPreview(string label, IEnumerable<Device> devices)
    {
        const int previewLimit = 5;
        var list = devices.ToList();
        Console.WriteLine($"{label} devices:");
        if (list.Count == 0)
        {
            Console.WriteLine("  None.");
            return;
        }

        DisplayDevices(list.Take(previewLimit).ToList());
        if (list.Count > previewLimit)
        {
            Console.WriteLine($"  ... and {list.Count - previewLimit} more.");
        }
    }

    private void ExportHealthReport()
    {
        _healthReports.Export(_devices.GetDevices(), _reportPath);
        Console.WriteLine($"Health CSV exported to {_reportPath}.");
    }

    private void ShowRecentActivity()
    {
        var entries = _auditLogger.GetRecent(10);
        Console.WriteLine("Recent activity (newest first)");
        if (entries.Count == 0)
        {
            Console.WriteLine("No audit activity yet.");
            return;
        }
        foreach (var entry in entries)
        {
            Console.WriteLine(entry);
        }
    }

    private static void DisplayDevices(IReadOnlyList<Device> devices)
    {
        if (devices.Count == 0)
        {
            Console.WriteLine("No devices to display.");
            return;
        }
        foreach (var device in devices)
        {
            Console.WriteLine($"{device.DeviceId} | {device.Name} | {device.IpAddress} | {device.Status} | {device.GetTypeSummary()}");
        }
    }

    private static string? ReadRequired(string label)
    {
        while (true)
        {
            Console.Write($"{label} > ");
            var input = Console.ReadLine()?.Trim();
            if (input is null || input.Equals(":back", StringComparison.OrdinalIgnoreCase)) return null;
            if (!string.IsNullOrWhiteSpace(input)) return input;
            Console.WriteLine("Please enter a value or :back.");
        }
    }

    private static DeviceStatus? ReadStatus()
    {
        while (true)
        {
            Console.Write("Status (1 Online, 2 Offline, 3 Maintenance, :back) > ");
            var input = Console.ReadLine()?.Trim();
            if (input is null || input.Equals(":back", StringComparison.OrdinalIgnoreCase)) return null;
            switch (input)
            {
                case "1": return DeviceStatus.Online;
                case "2": return DeviceStatus.Offline;
                case "3": return DeviceStatus.Maintenance;
                default: Console.WriteLine("Choose 1, 2, 3 or :back."); break;
            }
        }
    }
}
