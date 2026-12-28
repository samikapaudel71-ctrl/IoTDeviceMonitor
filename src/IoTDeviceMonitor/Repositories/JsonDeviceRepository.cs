using System.Text.Json;
using System.Text.Json.Serialization;
using IoTDeviceMonitor.Interfaces;
using IoTDeviceMonitor.Models;

namespace IoTDeviceMonitor.Repositories;

public sealed class JsonDeviceRepository : IDeviceRepository
{
    private static readonly JsonSerializerOptions Options = CreateOptions();
    private readonly string _filePath;

    public JsonDeviceRepository(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = Path.GetFullPath(filePath);
    }

    public IReadOnlyList<Device> LoadAll()
    {
        try
        {
            using var stream = File.OpenRead(_filePath);
            using var document = JsonDocument.Parse(stream);
            ValidateJsonShape(document.RootElement);

            var devices = document.RootElement.Deserialize<List<Device>>(Options)
                ?? throw new JsonException("The device collection cannot be null.");

            ValidateDevices(devices);
            return devices.AsReadOnly();
        }
        catch (FileNotFoundException)
        {
            return Array.Empty<Device>();
        }
        catch (DirectoryNotFoundException)
        {
            return Array.Empty<Device>();
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException or NotSupportedException or InvalidDataException)
        {
            throw new InvalidDataException($"Invalid device data in '{_filePath}': {exception.Message}", exception);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new IOException($"Unable to read device data from '{_filePath}': {exception.Message}", exception);
        }
    }

    public void SaveAll(IReadOnlyCollection<Device> devices)
    {
        ArgumentNullException.ThrowIfNull(devices);
        ValidateDevices(devices);

        var directory = Path.GetDirectoryName(_filePath)!;
        var temporaryPath = Path.Combine(directory, $".{Path.GetFileName(_filePath)}.{Guid.NewGuid():N}.tmp");
        var temporaryFileCreated = false;

        try
        {
            Directory.CreateDirectory(directory);
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                temporaryFileCreated = true;
                JsonSerializer.Serialize(stream, devices, Options);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, _filePath, overwrite: true);
            temporaryFileCreated = false;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            throw new IOException($"Unable to save device data to '{_filePath}': {exception.Message}", exception);
        }
        finally
        {
            // Clean up only a temporary file created by this operation.
            if (temporaryFileCreated)
            {
                try
                {
                    File.Delete(temporaryPath);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    // Preserve the original save error if cleanup also fails.
                }
            }
        }
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        };
        options.Converters.Add(new DeviceStatusJsonConverter());
        return options;
    }

    private static void ValidateJsonShape(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("The device data must be a JSON array.");
        }

        foreach (var item in root.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                throw new JsonException("Every device must be a JSON object.");
            }

            foreach (var property in new[] { "$type", "deviceId", "name", "ipAddress", "status" })
            {
                if (!item.TryGetProperty(property, out _))
                {
                    throw new JsonException($"A device is missing the required '{property}' field.");
                }
            }
        }
    }

    private static void ValidateDevices(IEnumerable<Device> devices)
    {
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var device in devices)
        {
            if (device is null)
            {
                throw new InvalidDataException("The device collection contains a null record.");
            }

            if (!ids.Add(device.DeviceId))
            {
                throw new InvalidDataException($"Duplicate device ID '{device.DeviceId}'.");
            }
        }
    }

    private sealed class DeviceStatusJsonConverter : JsonConverter<DeviceStatus>
    {
        public override DeviceStatus Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String)
            {
                throw new JsonException("Device status must be a string.");
            }

            return reader.GetString() switch
            {
                "Online" => DeviceStatus.Online,
                "Offline" => DeviceStatus.Offline,
                "Maintenance" => DeviceStatus.Maintenance,
                _ => throw new JsonException("Device status must be Online, Offline, or Maintenance.")
            };
        }

        public override void Write(Utf8JsonWriter writer, DeviceStatus value, JsonSerializerOptions options)
        {
            var name = value switch
            {
                DeviceStatus.Online => "Online",
                DeviceStatus.Offline => "Offline",
                DeviceStatus.Maintenance => "Maintenance",
                _ => throw new JsonException("Invalid device status.")
            };
            writer.WriteStringValue(name);
        }
    }
}