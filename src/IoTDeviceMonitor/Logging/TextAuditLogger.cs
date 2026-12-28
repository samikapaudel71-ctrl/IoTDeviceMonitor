using System.Text;
using IoTDeviceMonitor.Interfaces;

namespace IoTDeviceMonitor.Logging;

public sealed class TextAuditLogger : IAuditLogger
{
    private readonly string _filePath;

    public TextAuditLogger(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = Path.GetFullPath(filePath);
    }

    public void Log(string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        if (message.Contains('\r') || message.Contains('\n'))
        {
            throw new ArgumentException("An audit event must be a single line.", nameof(message));
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            var entry = $"{DateTimeOffset.UtcNow:O} | {message.Trim()}{Environment.NewLine}";
            File.AppendAllText(_filePath, entry, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new IOException($"Unable to append to audit log '{_filePath}': {exception.Message}", exception);
        }
    }

    public IReadOnlyList<string> GetRecent(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);

        try
        {
            return File.ReadLines(_filePath).TakeLast(count).Reverse().ToArray();
        }
        catch (FileNotFoundException)
        {
            return Array.Empty<string>();
        }
        catch (DirectoryNotFoundException)
        {
            return Array.Empty<string>();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new IOException($"Unable to read audit log '{_filePath}': {exception.Message}", exception);
        }
    }
}