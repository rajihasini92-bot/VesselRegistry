using VesselRegistry.Domain;

namespace VesselRegistry.Import;

public sealed record ImportIssue(string File, int LineNumber, string Field, string Reason)
{
    public override string ToString() => $"{File}:{LineNumber} [{Field}] {Reason}";
}

public sealed record ImportSummary(int VesselsImported, int EquipmentImported, int JobsImported, IReadOnlyList<ImportIssue> Issues)
{
    public int RejectedRows => Issues.Count;
}

public interface IFleetImporter
{
    Task<ImportSummary> ImportAsync(string dataDirectory, Fleet fleet, CancellationToken cancellationToken = default);
}

/// <summary>
/// Loads vessels, then equipment, then jobs so each stage can be checked against what was already accepted.
/// Bad rows are collected as <see cref="ImportIssue"/>s and skipped; only an unusable file header is fatal.
/// </summary>
public sealed class FleetImporter(
    ICsvFileReader reader,
    ICsvRowMapper<Vessel> vesselMapper,
    ICsvRowMapper<Equipment> equipmentMapper,
    ICsvRowMapper<MaintenanceJob> jobMapper) : IFleetImporter
{
    public const string VesselsFile = "vessels.csv";
    public const string EquipmentFile = "equipment.csv";
    public const string JobsFile = "maintenance_jobs.csv";

    public FleetImporter()
        : this(new CsvFileReader(), new VesselCsvMapper(), new EquipmentCsvMapper(), new MaintenanceJobCsvMapper()) { }

    public async Task<ImportSummary> ImportAsync(string dataDirectory, Fleet fleet, CancellationToken cancellationToken = default)
    {
        var issues = new List<ImportIssue>();

        var vessels = await ImportFileAsync(Path.Combine(dataDirectory, VesselsFile), vesselMapper, fleet.Vessels,
            (_, _) => { }, issues, cancellationToken);

        var equipment = await ImportFileAsync(Path.Combine(dataDirectory, EquipmentFile), equipmentMapper, fleet.Equipment,
            (row, item) =>
            {
                if (!fleet.Vessels.TryGetById(item.VesselImo, out _))
                    throw row.Invalid("vessel_imo", $"unknown vessel IMO '{item.VesselImo}'");
            }, issues, cancellationToken);

        var jobs = await ImportFileAsync(Path.Combine(dataDirectory, JobsFile), jobMapper, fleet.Jobs,
            (row, job) =>
            {
                if (!fleet.Vessels.TryGetById(job.VesselImo, out _))
                    throw row.Invalid("vessel_imo", $"unknown vessel IMO '{job.VesselImo}'");
                if (!fleet.Equipment.TryGetById(job.EquipmentId, out var eq))
                    throw row.Invalid("equipment_id", $"unknown equipment '{job.EquipmentId}'");
                if (!string.Equals(eq!.VesselImo, job.VesselImo, StringComparison.OrdinalIgnoreCase))
                    throw row.Invalid("equipment_id", $"equipment '{job.EquipmentId}' belongs to vessel {eq.VesselImo}, not {job.VesselImo}");
                if (job.CompletedOn is { } done && done < eq.InstalledOn)
                    throw row.Invalid("completed_on", $"completed {done:yyyy-MM-dd} before equipment was installed ({eq.InstalledOn:yyyy-MM-dd})");
            }, issues, cancellationToken);

        return new ImportSummary(vessels, equipment, jobs, issues);
    }

    private async Task<int> ImportFileAsync<T>(
        string path,
        ICsvRowMapper<T> mapper,
        IRepository<T> repository,
        Action<CsvRow, T> crossCheck,
        List<ImportIssue> issues,
        CancellationToken cancellationToken) where T : class, IEntity
    {
        if (!File.Exists(path))
            throw new FileNotFoundException($"Required data file not found: {path}", path);

        var imported = 0;
        await foreach (var row in reader.ReadAsync(path, mapper.RequiredColumns, cancellationToken))
        {
            try
            {
                var entity = mapper.Map(row);
                crossCheck(row, entity);
                repository.Add(entity);
                imported++;
            }
            catch (CsvValidationException ex)
            {
                issues.Add(new ImportIssue(ex.File, ex.LineNumber, ex.Field, ex.Reason));
            }
            catch (DuplicateEntityException ex)
            {
                issues.Add(new ImportIssue(row.File, row.LineNumber, "id", $"duplicate id '{ex.EntityId}'"));
            }
            catch (ArgumentException ex)
            {
                issues.Add(new ImportIssue(row.File, row.LineNumber, ex.ParamName ?? "?", ex.Message));
            }
        }

        return imported;
    }
}
