using System.Net;
using System.Text.Json.Serialization;

namespace IoTDeviceMonitor.Models;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(SensorDevice), "sensor")]
[JsonDerivedType(typeof(ActuatorDevice), "actuator")]
public abstract class Device
{
    public string DeviceId { get; }
    public string Name { get; }
    public string IpAddress { get; }
    public DeviceStatus Status { get; }

    protected Device(string deviceId, string name, string ipAddress, DeviceStatus status)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(ipAddress);

        if (!IPAddress.TryParse(ipAddress.Trim(), out var parsedAddress))
        {
            throw new ArgumentException("Enter a valid IP address.", nameof(ipAddress));
        }

        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status), "Choose a valid device status.");
        }

        DeviceId = deviceId.Trim();
        Name = name.Trim();
        IpAddress = parsedAddress.ToString();
        Status = status;
    }

    public abstract Device WithStatus(DeviceStatus status);

    public abstract string GetTypeSummary();
}