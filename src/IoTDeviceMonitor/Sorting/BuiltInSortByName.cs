using IoTDeviceMonitor.Interfaces;
using IoTDeviceMonitor.Models;

namespace IoTDeviceMonitor.Sorting;

public sealed class BuiltInSortByName : IDeviceSortStrategy
{
    public IReadOnlyList<Device> Sort(IReadOnlyCollection<Device> devices)
    {
        ArgumentNullException.ThrowIfNull(devices);
        return devices.OrderBy(device => device, Comparer<Device>.Create(DeviceNameComparison.Compare))
            .ToList().AsReadOnly();
    }
}
