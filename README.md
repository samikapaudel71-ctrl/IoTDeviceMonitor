# CET2007 IoT Device Monitor

A C# console application for CET2007 Scenario 2. It manages a local inventory of sensor and actuator records, allowing users to review recorded device statuses, maintain the inventory and export a health summary.

The application uses manually recorded statuses. It does not connect to devices or measure live network availability.

## Technologies

- C# and .NET 10
- Visual Studio 2026
- JSON file persistence, TXT audit logging and CSV export
- Git and GitHub for version control and project hosting

## Features

- Register sensors and actuators with an ID, name, IP address, category and status.
- Validate required fields and IP addresses, and reject duplicate IDs case-insensitively.
- List devices and update their status to Online, Offline or Maintenance.
- Search by partial ID, name or IP address without case sensitivity.
- Display devices using either manual insertion sort or built-in sorting. Both use the same name and ID ordering.
- Review recent audit events.
- View fleet totals and previews of Offline and Maintenance devices.
- Export a CSV health report with UTC generation time, status counts and Offline/Maintenance device details.

## Project structure

```text
IoTDeviceMonitor/
├── IoTDeviceMonitor.sln
├── IoTDeviceMonitor/IoTDeviceMonitor.slnx
├── src/IoTDeviceMonitor/
│   ├── IoTDeviceMonitor.csproj
│   ├── Program.cs
│   ├── ConsoleUI/
│   ├── Interfaces/
│   ├── Logging/
│   ├── Models/
│   ├── Repositories/
│   ├── Services/
│   └── Sorting/
├── tests/IoTDeviceMonitor.Tests/
│   └── IoTDeviceMonitor.Tests.csproj
└── docs/Day2-architecture-plan.md
```

The root `IoTDeviceMonitor.sln` is the solution to open and build. The application creates data, log and report directories as needed.

## Main classes and interfaces

| Component | Responsibility |
|---|---|
| `Program` | Configures storage, logging, services and the menu. |
| `ConsoleMenu` | Collects input and displays devices, activity and the dashboard. |
| `Device`, `SensorDevice`, `ActuatorDevice` | Represent validated device records and preserve the concrete type when status changes. |
| `DeviceStatus` | Defines Online, Offline and Maintenance. |
| `DeviceService` | Coordinates registration, updates, search, persistence and audit events. |
| `IDeviceRepository`, `JsonDeviceRepository` | Define and implement JSON loading and saving. |
| `IAuditLogger`, `TextAuditLogger` | Define and implement audit logging and recent-event retrieval. |
| `IDeviceSortStrategy`, `ManualInsertionSortByName`, `BuiltInSortByName` | Provide interchangeable sorting implementations. |
| `HealthReportService` | Exports recorded status counts and Offline/Maintenance details to CSV. |

## Design patterns

- **Repository** — `DeviceService` uses `IDeviceRepository` to keep JSON storage separate from device operations.
- **Strategy** — both sorting classes implement `IDeviceSortStrategy` and share the same comparison rules.

The abstract `Device` class and its subclasses also demonstrate inheritance, encapsulation and polymorphism.

## Build and run

Install the .NET 10 SDK or use Visual Studio 2026 with the .NET desktop development workload and .NET 10 SDK.

In Visual Studio, open the root `IoTDeviceMonitor.sln`, select the IoTDeviceMonitor project as the startup project if needed, and start the application.

From a terminal in the repository root, run

```powershell
dotnet build IoTDeviceMonitor.sln
dotnet test IoTDeviceMonitor.sln
dotnet run --project src/IoTDeviceMonitor/IoTDeviceMonitor.csproj
```

Choose a numbered menu option. Enter `:back` during registration, search or status updates to return to the main menu. Choose `0` at the main menu to exit.

## Generated files

| Path | Contents |
|---|---|
| `data/devices.json` | Device records, including their concrete types and statuses. |
| `logs/events.txt` | Timestamped audit events for successful device changes. |
| `reports/device-health.csv` | Health summary and Offline/Maintenance detail rows, written when export is selected. |

The application looks for the root solution above its executable directory and falls back to the current working directory if it cannot find it. Run from the repository build output or root to use the paths above.

## Validation and errors

Required fields and IP addresses are validated when devices are constructed. Duplicate IDs are rejected before saving. Device changes are saved before the in-memory list is updated. A failed save leaves the previous list unchanged.

A missing JSON file starts an empty inventory. Invalid JSON or invalid records produce a startup error. If an audit write fails after a successful save, the application reports that the device change was saved and the audit event could not be written. Report-writing errors are displayed in the menu.

