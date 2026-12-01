# VesselRegistry

A .NET 10 console app that imports a fleet's vessels, equipment and maintenance jobs from CSV, validates every row,
and produces four maintenance reports, which it prints as console tables and exports to JSON and CSV.

All data in `data/` is **synthetic**: the ship names, IMO numbers and costs are made up. A seeded generator produces it.

## Why this matters to a ship manager

- Overdue jobs and dry-dock deadlines surface before they become Port State Control detentions or class findings.
- Cost by vessel, month and equipment shows where the maintenance budget really goes, for example main engines versus deck gear.
- Bad source data is rejected line by line with a reason, so the reports can be trusted and the spreadsheets get fixed at source.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (built and tested with SDK 10.0.404)
- Linux, macOS or Windows. No database or network access is needed at runtime.

```bash
# Linux without root, if the SDK is missing:
curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 10.0
export DOTNET_ROOT=$HOME/.dotnet PATH=$HOME/.dotnet:$PATH
```

## Run

From the repository root:

```bash
dotnet build
dotnet test                                                    # 33 xUnit tests
dotnet run --project src/VesselRegistry                        # reports as of today
dotnet run --project src/VesselRegistry -- --as-of 2026-12-01  # reproduce the sample output below
```

Options are `report` (the default), `generate-data`, `help`, `--data <dir>` (default `data`), `--out <dir>`
(default `output`) and `--as-of yyyy-MM-dd` (default today).

The reports are written to `output/` (git-ignored) as `<report>.json` and `<report>.csv`:

| Report | File stem |
| --- | --- |
| Overdue jobs per vessel | `overdue-jobs-by-vessel` |
| Maintenance cost by vessel and month (completed jobs) | `maintenance-cost-by-vessel-month` |
| Top 5 costliest equipment (completed jobs) | `top-costliest-equipment` |
| Vessels more than 30 months since last dry-dock | `vessels-due-for-dry-dock` |

To regenerate the synthetic data, run `dotnet run --project src/VesselRegistry -- generate-data --as-of 2026-12-01`. The
output is deterministic for a given date. The files hold 15 vessels, 60 equipment items and 60 jobs, plus 6 deliberately
invalid rows: an IMO number with a bad check digit, an unknown vessel, an impossible date, a negative cost, an unknown
equipment ID and a duplicate job ID. The importer reports and skips these rows.

Exit codes:

| Code | Meaning |
| --- | --- |
| `0` | OK |
| `64` | Bad arguments |
| `65` | Fatal data error, such as a missing CSV column |
| `66` | Data file not found |

### Sample output (as of 2026-12-01, abridged)

```text
Imported 15 vessels, 60 equipment items, 60 maintenance jobs from .../data
Rejected 6 invalid row(s):
   - vessels.csv:17 [imo] '9999999' is not a valid 7-digit IMO number (check digit mismatch)
   - maintenance_jobs.csv:65 [id] duplicate id 'MJ-0001'
   ...
== Vessels more than 30 months since last dry-dock (as of 2026-12-01) — 4 row(s)
   Imo      VesselName       VesselType   VesselClass  LastDryDock  MonthsSinceDryDock  MonthsOverThreshold  Priority
   9458444  Granite Voyager  Tanker       Suezmax      2023-05-19   42                  12                   Critical
   9421336  Ocean Tamarind   BulkCarrier  Handysize    2023-09-12   38                  8                    High
   9384227  Jade Monsoon     Tanker       Vlcc         2024-01-20   34                  4                    Critical
   9334741  Sagar Pride      Tanker       Aframax      2024-04-25   31                  1                    Schedule
```

## Design

The code is in `src/VesselRegistry`. Each folder is a layer that depends only on the layers above it in this list:

| Layer | Responsibility |
| --- | --- |
| `Domain/` | Entities, `IRepository<T>` with `InMemoryRepository<T>`, and the custom exceptions |
| `Import/` | `CsvFileReader` streams rows as `IAsyncEnumerable<CsvRow>`. The `ICsvRowMapper<T>` mappers validate each row, and `FleetImporter` checks cross-references |
| `Reporting/` | `IFleetReportService`, which builds the LINQ reports as `record` rows |
| `Export/` | `IReportExporter`, implemented by the async `JsonReportExporter` (System.Text.Json) and `CsvReportExporter` |
| `App/` | CLI parsing, console tables and `FleetApplication` orchestration. `Program.cs` is the composition root |
| `DataGeneration/` | Seeded synthetic fleet generator |

Some decisions:

- The cost reports count only completed jobs, which carry actual cost. Open jobs carry estimates, and the overdue report
  shows those as `EstimatedCostUsd`.
- A bad row is recorded as an `ImportIssue` and skipped. Only a missing header column (`CsvValidationException`) or a
  missing file stops the run.
- Switch expressions do the type-specific work: parsing the vessel type and tanker class, `Vessel switch { Tanker t => ..., BulkCarrier b => ... }`,
  and dry-dock priority. VLCCs and Suezmaxes escalate sooner, as do Capesizes.

```mermaid
classDiagram
    direction LR
    class IEntity {
        <<interface>>
        +string Id
    }
    class Vessel {
        <<abstract>>
        +string Imo
        +string Name
        +string Flag
        +int YearBuilt
        +int DeadweightTonnes
        +DateOnly LastDryDock
        +VesselType Type
        +Describe()* string
        +MonthsSinceDryDock(DateOnly) int
    }
    class Tanker {
        +TankerClass TankerClass
        +int CargoTankCapacityM3
    }
    class BulkCarrier {
        +BulkCarrierClass BulkClass
        +int HoldCount
    }
    class Equipment {
        <<record>>
        +string Id
        +string VesselImo
        +string Name
        +EquipmentCategory Category
        +string Maker
    }
    class MaintenanceJob {
        <<record>>
        +string Id
        +string VesselImo
        +string EquipmentId
        +JobPriority Priority
        +DateOnly DueDate
        +DateOnly? CompletedOn
        +decimal CostUsd
        +IsOverdue(DateOnly) bool
    }
    class IRepository~T~ {
        <<interface>>
        +Add(T)
        +GetById(string) T
        +GetAll() IReadOnlyCollection~T~
        +Find(Func~T,bool~) IEnumerable~T~
    }
    class InMemoryRepository~T~
    class Fleet {
        +IRepository~Vessel~ Vessels
        +IRepository~Equipment~ Equipment
        +IRepository~MaintenanceJob~ Jobs
    }
    class IFleetImporter {
        <<interface>>
        +ImportAsync(dir, Fleet) Task~ImportSummary~
    }
    class FleetImporter
    class ICsvFileReader {
        <<interface>>
        +ReadAsync(path, columns) IAsyncEnumerable~CsvRow~
    }
    class ICsvRowMapper~T~ {
        <<interface>>
        +Map(CsvRow) T
    }
    class IFleetReportService {
        <<interface>>
        +OverdueJobsByVessel(asOf)
        +MaintenanceCostByVesselAndMonth(asOf)
        +TopCostliestEquipment(asOf, count)
        +VesselsDueForDryDock(asOf, months)
    }
    class FleetReportService
    class IReportExporter {
        <<interface>>
        +ExportAsync(Report~TRow~, dir) Task~string~
    }
    class JsonReportExporter
    class CsvReportExporter
    class FleetApplication
    class FleetDataException {
        <<abstract>>
    }
    class CsvValidationException
    class EntityNotFoundException

    IEntity <|.. Vessel
    IEntity <|.. Equipment
    IEntity <|.. MaintenanceJob
    Vessel <|-- Tanker
    Vessel <|-- BulkCarrier
    Vessel "1" o-- "*" Equipment : fitted with
    Equipment "1" o-- "*" MaintenanceJob : maintained by
    IRepository~T~ <|.. InMemoryRepository~T~
    Fleet --> IRepository~T~
    IFleetImporter <|.. FleetImporter
    FleetImporter --> ICsvFileReader
    FleetImporter --> ICsvRowMapper~T~
    FleetImporter --> Fleet
    IFleetReportService <|.. FleetReportService
    FleetReportService --> Fleet
    IReportExporter <|.. JsonReportExporter
    IReportExporter <|.. CsvReportExporter
    FleetApplication --> IFleetImporter
    FleetApplication --> IFleetReportService
    FleetApplication --> IReportExporter
    FleetDataException <|-- CsvValidationException
    FleetDataException <|-- EntityNotFoundException
```
