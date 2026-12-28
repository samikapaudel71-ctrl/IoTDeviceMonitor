using System.Text.Json.Serialization;

namespace IoTDeviceMonitor.Models;

public sealed class SensorDevice : Device
{
    public string SensorCategory { get; }

    [JsonConstructor]
    public SensorDevice(string deviceId, string name, string ipAddress, DeviceStatus status, string sensorCategory)
        : base(deviceId, name, ipAddress, status)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sensorCategory);
        SensorCategory = sensorCategory.Trim();
    }

    public override Device WithStatus(DeviceStatus status)
    {
        return new SensorDevice(DeviceId, Name, IpAddress, status, SensorCategory);
    }

    public override string GetTypeSummary()
    {
        return $"Sensor: {SensorCategory}";
    }
}