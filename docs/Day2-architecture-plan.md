# Day 2 Architecture Plan — IoT Device Monitor

**Status:** Day 2 design draft. This file contains planning notes and UML diagram source; it contains no application code.

## Scope and design goals

Build a C# console application for Scenario 2. The required device fields are a unique ID, name, IP address, and status (`Online`, `Offline`, or `Maintenance`). Users can add devices, update status, view the list, search and sort real device records, persist JSON, export a system-health CSV, and review important events in a TXT audit log.

Keep the app modular enough to demonstrate OOP, interfaces, collections/generics, persistence, algorithms, and error handling without adding network monitoring, device control, a database, or a complex framework.

## Proposed folder structure
```text
IoTDeviceMonitor/
├── IoTDeviceMonitor.sln
├── IoTDeviceMonitor/IoTDeviceMonitor.slnx  # existing; retain unchanged
├── README.md
├── src/IoTDeviceMonitor/
│   ├── Program.cs
│   ├── Models/
│   ├── Interfaces/
│   ├── Services/
│   ├── Repositories/
│   ├── Sorting/
│   ├── Logging/
│   └── ConsoleUI/
├── tests/IoTDeviceMonitor.Tests/
├── data/devices.json
├── logs/events.txt
├── reports/device-health.csv
└── docs/
```

The root `.sln` is the canonical submission solution. The `.slnx` remains as-is. The app and test projects should both be included in the eventual zipped solution. At the Day 2 planning stage, logs/ was ignored. The current .gitignore includes an exception for logs/events.txt.

## Classes and responsibilities

### Device model

- `DeviceStatus` — the three allowed status values.
- `Device` (abstract) — shared ID, name, IP address, and status. Identity fields are immutable after creation. `WithStatus` returns a new device with the same subtype and a new status, supporting safe staged updates.
- `SensorDevice : Device` — a small sensor category value, such as temperature or motion; no sensor readings.
- `ActuatorDevice : Device` — a small actuator category value, such as light or relay; no control behavior.

The two concrete types are a deliberately small way to demonstrate inheritance and polymorphism. Their category metadata is the only scope addition. Do not add readings, commands, or device discovery.

### Application and infrastructure

- `Program` — composition root; `Main` wires dependencies and starts the app.
- `ConsoleMenu` — collects input, displays the dashboard/menu and results, and calls services. Keep file access and algorithms out of the menu.
- `DeviceService` — owns the in-memory `List<Device>` and handles registration, duplicate checks, status updates, viewing, and practical search. It coordinates repository saves and audit events.
- `IDeviceRepository` — typed load/save contract for a device collection.
- `JsonDeviceRepository` — JSON serialization, loading, and robust file error handling.
- `IAuditLogger` — contract for recording important events.
- `TextAuditLogger` — appends timestamped events to `logs/events.txt` and supports reading the most recent entries for the activity view.
- `IDeviceSortStrategy` — sort contract used by the console when the user chooses a sort option.
- `ManualInsertionSortByName` — manual insertion sort by name.
- `BuiltInSortByName` — built-in sort using the exact same comparison rules.
- `HealthReportService` — calculates status totals and exports the CSV health report.

To keep the design manageable, do not add separate `DeviceFactory`, `DeviceValidator`, `DeviceSearchService`, `DeviceSortService`, `HealthSummary`, or exporter-interface classes. The selected device type can be constructed by the menu; field/IP validation belongs with device construction, duplicate checking and search belong with `DeviceService`, and CSV output belongs with `HealthReportService`.

## OOP, validation, and consistency

Use `List<Device>` for the working collection and return read-only views. `Device` encapsulates its identity and status; callers use the service to change a status. Derived types override a short type/summary description and `WithStatus`, so polymorphic collections and status changes preserve the concrete type.

Trim ID, name, and IP input. Reject empty ID/name values. Parse an IP address with `IPAddress.TryParse` and report invalid input before attempting a save. Compare IDs with `StringComparer.OrdinalIgnoreCase` and reject duplicates before persistence. Check loaded data too; invalid or duplicate records should produce a clear data error rather than being silently dropped.

For add/update operations, `DeviceService` builds a candidate collection. It asks the repository to save that collection first and swaps it into memory only after the save succeeds. The repository writes JSON to a temporary file and replaces the data file after a complete write. If saving fails, the in-memory collection stays unchanged and no successful audit event is written. If the JSON save succeeds but appending the TXT event fails, keep the persisted device change and show an explicit audit-warning; do not claim that the event was logged. On first run, a missing JSON file can mean an empty collection; malformed JSON should be reported without overwriting the original.

## Approved user-facing behavior

- **Dashboard:** show total, online, offline, and maintenance counts, plus the devices currently offline or in maintenance.
- **Search:** one case-insensitive partial query across ID, name, and IP. Show result count and a clear no-match message.
- **Sort comparison:** both strategies sort the same records by name with a case-insensitive comparison and ID tie-breaker. The user can choose either; the demo and tests can compare the resulting ID order. Avoid timing claims for small datasets.
- **Recent activity:** display the latest audit entries from the required TXT log; do not create a second history store.
- **Health CSV:** include UTC generation time, total device count, status counts, and details for offline/maintenance devices. Use an explicit row type so the summary and device-detail rows remain understandable in one CSV. This summarizes user-recorded statuses; it is not live network health monitoring.

## Patterns and rubric fit

- **Repository:** `DeviceService` depends on `IDeviceRepository`, while `JsonDeviceRepository` owns JSON mechanics. This separates business rules from storage and supports testing with a substitute repository.
- **Strategy:** the two name-sort classes implement `IDeviceSortStrategy`, making the manual and built-in implementations interchangeable and directly comparable.

The abstract device hierarchy demonstrates inheritance and polymorphism; controlled properties demonstrate encapsulation; repository, audit, and sort contracts demonstrate interfaces. `List<Device>` and typed repository/sort APIs demonstrate collections and generics. Search and both sort strategies act on real application data. Persistence, logging, and reports have separate responsibilities.

## UML class diagram

```mermaid
classDiagram
    direction LR

    class Program {
        +Main(args) void
    }
    class ConsoleMenu {
        +Run() void
        -ShowDashboard() void
        -ShowRecentActivity() void
    }
    class DeviceStatus {
        <<enumeration>>
        Online
        Offline
        Maintenance
    }
    class Device {
        <<abstract>>
        +DeviceId string [readOnly]
        +Name string [readOnly]
        +IpAddress string [readOnly]
        +Status DeviceStatus [readOnly]
        +WithStatus(status) Device
        +GetTypeSummary() string
    }
    class SensorDevice {
        +WithStatus(status) Device
        +GetTypeSummary() string
    }
    class ActuatorDevice {
        +WithStatus(status) Device
        +GetTypeSummary() string
    }
    class DeviceService {
        +Register(device) void
        +UpdateStatus(id, status) void
        +GetDevices() IReadOnlyList~Device~
        +Search(query) IReadOnlyList~Device~
    }
    class IDeviceRepository {
        <<interface>>
        +LoadAll() IReadOnlyList~Device~
        +SaveAll(devices) void
    }
    class JsonDeviceRepository {
        +LoadAll() IReadOnlyList~Device~
        +SaveAll(devices) void
    }
    class IAuditLogger {
        <<interface>>
        +Log(event) void
        +GetRecent(count) IReadOnlyList~string~
    }
    class TextAuditLogger {
        +Log(event) void
        +GetRecent(count) IReadOnlyList~string~
    }
    class IDeviceSortStrategy {
        <<interface>>
        +Sort(devices) IReadOnlyList~Device~
    }
    class ManualInsertionSortByName {
        +Sort(devices) IReadOnlyList~Device~
    }
    class BuiltInSortByName {
        +Sort(devices) IReadOnlyList~Device~
    }
    class HealthReportService {
        +Export(devices, path) void
    }

    Program --> ConsoleMenu : starts
    ConsoleMenu --> DeviceService : uses
    ConsoleMenu --> IDeviceSortStrategy : selects
    ConsoleMenu --> IAuditLogger : reads recent events
    ConsoleMenu --> HealthReportService : requests report
    note for Device "DeviceId, Name and IpAddress are read-only after creation. Invalid fields throw ArgumentException."
    note for DeviceService "Register throws ArgumentException for duplicate IDs, propagates save errors and signals a saved audit failure with InvalidOperationException."
    Device <|-- SensorDevice
    Device <|-- ActuatorDevice
    DeviceService --> Device : manages many
    DeviceService --> IDeviceRepository : persists through
    DeviceService --> IAuditLogger : records events through
    JsonDeviceRepository ..|> IDeviceRepository
    TextAuditLogger ..|> IAuditLogger
    ManualInsertionSortByName ..|> IDeviceSortStrategy
    BuiltInSortByName ..|> IDeviceSortStrategy
    HealthReportService --> Device : summarizes
```

The menu selects one sort strategy and passes it a read-only device collection. Both implementations return a sorted collection and use the same ordering rules described below. `DeviceService` depends on interfaces, while the composition root (`Program`) supplies the file-backed implementations.

## UML sequence diagram: device registration

```mermaid
sequenceDiagram
    actor User
    participant Menu as ConsoleMenu
    participant Model as SensorDevice or ActuatorDevice
    participant Service as DeviceService
    participant Repo as JsonDeviceRepository
    participant File as devices.json
    participant Logger as TextAuditLogger

    User->>Menu: Choose Add and enter device fields
    Menu->>Model: Construct selected device type
    alt Required field or IP address is invalid
        Model-->>Menu: Throw ArgumentException
        Menu-->>User: Show validation error
    else Device model is valid
        Model-->>Menu: Return Device
        Menu->>Service: Register(device)
        Service->>Service: Check ID uniqueness and build candidate collection
        alt ID already exists
            Service-->>Menu: Throw ArgumentException
            Menu-->>User: Show duplicate-ID error
        else ID is unique
            Service->>Repo: SaveAll(candidate collection)
            Repo->>File: Write temporary JSON, then replace data file
            alt JSON save fails
                File-->>Repo: File error
                Repo-->>Service: Throw save exception
                Service-->>Menu: Propagate save exception
                Note over Service,Logger: Keep old in-memory list and do not log a successful registration
                Menu-->>User: Show save error
            else JSON save succeeds
                File-->>Repo: Save complete
                Repo-->>Service: Save successful
                Service->>Service: Replace in-memory list with candidate collection
                Service->>Logger: Append registration event
                alt TXT append fails
                    Logger-->>Service: Throw logging exception
                    Service-->>Menu: Throw InvalidOperationException indicating the save succeeded
                    Menu-->>User: Display error stating save succeeded but audit failed
                else TXT append succeeds
                    Logger-->>Service: Event appended
                    Service-->>Menu: Return successfully
                    Menu-->>User: Show confirmation
                end
            end
        end
    end
```

Device construction and duplicate checks throw `ArgumentException` for invalid input. `Register` propagates repository save exceptions to the menu. If the save succeeds and the TXT append fails, `Register` wraps the logging exception in an `InvalidOperationException` that explicitly identifies the saved change and audit failure. The menu displays the exception message as an error explaining that the save succeeded and the audit entry failed. Device identity properties remain read-only, and `WithStatus` creates a new instance of the same subtype.
## Assignment and marking-rubric mapping

| Assignment area | Design support | Work still needed later |
|---|---|---|
| Task 1: Design and documentation (20 marks) | Class and sequence diagrams, architecture notes, pattern rationale, agreed board evidence checklist | Complete README/Wiki, capture GitHub/board screenshots, include diagrams and explanations in the final design document, maintain meaningful commit history |
| Task 2: OOP and design patterns (20 marks) | Abstract `Device`, two concrete device types, encapsulated state, interfaces, Repository and Strategy | Implement and demonstrate inheritance, polymorphism, interfaces, and patterns in the app and screencast |
| Task 2: Data structures, persistence and file I/O (20 marks) | `List<Device>`, JSON repository, TXT logger, CSV report, missing/malformed-file behavior | Implement and verify persistence, logging, report output, and exception handling |
| Task 2: Algorithms, error handling and code quality (20 marks) | Partial multi-field linear search; manual insertion sort and built-in comparison using identical rules; input validation | Implement against real records, handle invalid input and file errors, keep code readable and modular |
| Task 3: Testing (10 marks) | Clear seams for testing service, repository, search, and sorting behavior | Add a unit-test project with at least five meaningful passing tests; debug a real bug and document the fix with Visual Studio evidence |
| Task 4: Screencast (10 marks) | Dashboard, activity view, search/sort, persistence, report, and patterns form a concise demonstration path | Record a clear video no longer than 10 minutes, run the tests, explain and justify selected patterns |

The brief requires an academic declaration, a design document, a zipped Visual Studio solution containing a `.sln`, app and test projects and required data files, plus the screencast. Those final submission items remain future work. The root `IoTDeviceMonitor.sln` is the canonical solution; the existing `.slnx` remains unchanged.

## Agile planning evidence to capture

The board itself is user-managed and has not been inspected or changed here. For Day 2, keep a card with checkboxes for architecture review, class diagram, registration sequence, pattern rationale, and a manual test checklist. Capture:

1. A board overview showing the Day 2 card in its current list and the board’s progress columns.
2. The open Day 2 card showing its checklist and status.
3. The completed diagram views when they are placed in the design document.

Keep screenshots genuine and update the card as work changes state. Continue adding a manual test checklist to each later day’s card.

## Day 2 completion status

- Architecture and scope are recorded.
- Class and registration-sequence UML source is included above.
- Repository and Strategy rationale and requirement mapping are recorded.
- The Agile board and evidence screenshots remain to be captured by the user.
- README/Wiki, implementation, unit tests, debugging reflection, final design-document packaging, and screencast remain assigned to later work.

No application code is included in this document.