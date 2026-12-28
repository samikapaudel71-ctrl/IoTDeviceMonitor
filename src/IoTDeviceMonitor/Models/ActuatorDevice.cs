using System.Text.Json.Serialization;

namespace IoTDeviceMonitor.Models;

public sealed class ActuatorDevice : Device
{
    public string ActuatorCategory { get; }

    [JsonConstructor]
    public ActuatorDevice(string deviceId, string name, string ipAddress, DeviceStatus status, string actuatorCategory)
        : base(deviceId, name, ipAddress, status)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actuatorCategory);
        ActuatorCategory = actuatorCategory.Trim();
    }

    public override Device WithStatus(DeviceStatus status)
    {
        return new ActuatorDevice(DeviceId, Name, IpAddress, status, ActuatorCategory);
    }

    public override string GetTypeSummary()
    {
        return $"Actuator: {ActuatorCategory}";
    }
}