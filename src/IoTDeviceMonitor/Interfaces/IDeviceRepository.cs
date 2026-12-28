using IoTDeviceMonitor.Models;

namespace IoTDeviceMonitor.Interfaces;

public interface IDeviceRepository
{
    IReadOnlyList<Device> LoadAll();

    void SaveAll(IReadOnlyCollection<Device> devices);
}