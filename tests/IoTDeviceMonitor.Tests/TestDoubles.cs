using IoTDeviceMonitor.Interfaces;
using IoTDeviceMonitor.Models;

namespace IoTDeviceMonitor.Tests;

internal sealed class MemoryDeviceRepository : IDeviceRepository
{
    private List<Device> _devices = [];

    public int SaveCount { get; private set; }

    public IReadOnlyList<Device> LoadAll() => _devices.AsReadOnly();

    public void SaveAll(IReadOnlyCollection<Device> devices)
    {
        _devices = devices.ToList();
        SaveCount++;
    }
}

internal sealed class RecordingAuditLogger : IAuditLogger
{
    private readonly List<string> _events = [];

    public void Log(string message) => _events.Add(message);

    public IReadOnlyList<string> GetRecent(int count) => _events.TakeLast(count).Reverse().ToArray();
}
