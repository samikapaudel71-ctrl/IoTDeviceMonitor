using IoTDeviceMonitor.Interfaces;
using IoTDeviceMonitor.Models;

namespace IoTDeviceMonitor.Sorting;

public sealed class ManualInsertionSortByName : IDeviceSortStrategy
{
    public IReadOnlyList<Device> Sort(IReadOnlyCollection<Device> devices)
    {
        ArgumentNullException.ThrowIfNull(devices);
        var sorted = devices.ToList();

        for (var i = 1; i < sorted.Count; i++)
        {
            var current = sorted[i];
            var j = i - 1;
            while (j >= 0 && DeviceNameComparison.Compare(sorted[j], current) > 0)
            {
                sorted[j + 1] = sorted[j];
                j--;
            }
            sorted[j + 1] = current;
        }

        return sorted.AsReadOnly();
    }
}
