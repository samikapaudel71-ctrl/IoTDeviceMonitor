using IoTDeviceMonitor.Models;

namespace IoTDeviceMonitor.Interfaces;

public interface IDeviceSortStrategy
{
    IReadOnlyList<Device> Sort(IReadOnlyCollection<Device> devices);
}

internal static class DeviceNameComparison
{
    public static int Compare(Device left, Device right)
    {
        var nameComparison = StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name);
        return nameComparison != 0
            ? nameComparison
            : StringComparer.OrdinalIgnoreCase.Compare(left.DeviceId, right.DeviceId);
    }
}
