namespace IoTDeviceMonitor.Interfaces;

public interface IAuditLogger
{
    void Log(string message);

    IReadOnlyList<string> GetRecent(int count);
}