using System.Net;
using System.Net.Sockets;
using IoTDeviceMonitor.Interfaces;
using IoTDeviceMonitor.Models;

namespace IoTDeviceMonitor.Services;

public sealed class DeviceService
{
    private readonly IDeviceRepository _repository;
    private readonly IAuditLogger _auditLogger;
    private List<Device> _devices;

    public DeviceService(IDeviceRepository repository, IAuditLogger auditLogger)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(auditLogger);
        _repository = repository;
        _auditLogger = auditLogger;
        _devices = repository.LoadAll().ToList();
    }

    public void Register(Device device)
    {
        ArgumentNullException.ThrowIfNull(device);
        if (_devices.Any(existing => StringComparer.OrdinalIgnoreCase.Equals(existing.DeviceId, device.DeviceId)))
        {
            throw new ArgumentException($"A device with ID '{device.DeviceId}' already exists.", nameof(device));
        }

        var candidate = new List<Device>(_devices) { device };
        SaveAndLog(candidate, $"Registered device {device.DeviceId}");
    }

    public void UpdateStatus(string id, DeviceStatus status)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        var index = _devices.FindIndex(device => StringComparer.OrdinalIgnoreCase.Equals(device.DeviceId, id.Trim()));
        if (index < 0)
        {
            throw new KeyNotFoundException($"Device '{id.Trim()}' was not found.");
        }

        var candidate = new List<Device>(_devices);
        candidate[index] = candidate[index].WithStatus(status);
        SaveAndLog(candidate, $"Updated device {candidate[index].DeviceId} to {status}");
    }

    public IReadOnlyList<Device> GetDevices()
    {
        return _devices.AsReadOnly();
    }

    public IReadOnlyList<Device> Search(string query)
    {
        ArgumentNullException.ThrowIfNull(query);
        var term = query.Trim();
        var normalizedIpv6 = IPAddress.TryParse(term, out var address) &&
            address.AddressFamily == AddressFamily.InterNetworkV6
            ? address.ToString()
            : null;

        return _devices.Where(device =>
            device.DeviceId.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            device.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            device.IpAddress.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            (normalizedIpv6 is not null && StringComparer.OrdinalIgnoreCase.Equals(device.IpAddress, normalizedIpv6)))
            .ToList().AsReadOnly();
    }

    private void SaveAndLog(List<Device> candidate, string message)
    {
        _repository.SaveAll(candidate);
        _devices = candidate;

        try
        {
            // Keep each audit event on one line even when an ID contains a line break.
            _auditLogger.Log(message.Replace('\r', ' ').Replace('\n', ' '));
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException("Device changes were saved, but the audit event could not be written.", exception);
        }
    }
}
