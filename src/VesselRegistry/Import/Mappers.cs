using VesselRegistry.Domain;

namespace VesselRegistry.Import;

/// <summary>Turns one validated CSV row into a domain entity, throwing <see cref="CsvValidationException"/> on bad data.</summary>
public interface ICsvRowMapper<out T>
{
    IReadOnlyCollection<string> RequiredColumns { get; }
    T Map(CsvRow row);
}

public sealed class VesselCsvMapper : ICsvRowMapper<Vessel>
{
    public IReadOnlyCollection<string> RequiredColumns { get; } =
        ["imo", "name", "type", "class", "flag", "year_built", "dwt", "last_dry_dock", "cargo_tank_capacity_m3", "hold_count"];

    public Vessel Map(CsvRow row)
    {
        var imo = row.Required("imo");
        if (!ImoNumber.IsValid(imo))
            throw row.Invalid("imo", $"'{imo}' is not a valid 7-digit IMO number (check digit mismatch)");

        var name = row.Required("name");
        var flag = row.Required("flag");
        var yearBuilt = row.RequiredInt("year_built", 1960, DateTime.UtcNow.Year + 1);
        var dwt = row.RequiredInt("dwt", 1);
        var lastDryDock = row.RequiredDate("last_dry_dock");
        if (lastDryDock.Year < yearBuilt)
            throw row.Invalid("last_dry_dock", $"dry-dock {lastDryDock:yyyy-MM-dd} predates build year {yearBuilt}");

        var type = row.Required("type");
        return Normalize(type) switch
        {
            "TANKER" => new Tanker(imo, name, flag, yearBuilt, dwt, lastDryDock,
                ParseTankerClass(row), row.RequiredInt("cargo_tank_capacity_m3", 1)),
            "BULKCARRIER" or "BULK" => new BulkCarrier(imo, name, flag, yearBuilt, dwt, lastDryDock,
                row.RequiredEnum<BulkCarrierClass>("class"), row.RequiredInt("hold_count", 1, 12)),
            _ => throw row.Invalid("type", $"unknown vessel type '{type}' (expected Tanker or BulkCarrier)"),
        };
    }

    private static TankerClass ParseTankerClass(CsvRow row)
    {
        var raw = row.Required("class");
        return Normalize(raw) switch
        {
            "MR" or "MEDIUMRANGE" => TankerClass.MediumRange,
            "AFRAMAX" => TankerClass.Aframax,
            "SUEZMAX" => TankerClass.Suezmax,
            "VLCC" => TankerClass.Vlcc,
            _ => throw row.Invalid("class", $"unknown tanker class '{raw}'"),
        };
    }

    private static string Normalize(string value) =>
        value.Replace("_", "").Replace(" ", "").Replace("-", "").ToUpperInvariant();
}

public sealed class EquipmentCsvMapper : ICsvRowMapper<Equipment>
{
    public IReadOnlyCollection<string> RequiredColumns { get; } =
        ["equipment_id", "vessel_imo", "name", "category", "maker", "installed_on"];

    public Equipment Map(CsvRow row) => new(
        row.Required("equipment_id"),
        row.Required("vessel_imo"),
        row.Required("name"),
        row.RequiredEnum<EquipmentCategory>("category"),
        row.Required("maker"),
        row.RequiredDate("installed_on"));
}

public sealed class MaintenanceJobCsvMapper : ICsvRowMapper<MaintenanceJob>
{
    public IReadOnlyCollection<string> RequiredColumns { get; } =
        ["job_id", "vessel_imo", "equipment_id", "description", "priority", "due_date", "completed_on", "cost_usd"];

    public MaintenanceJob Map(CsvRow row) => new(
        row.Required("job_id"),
        row.Required("vessel_imo"),
        row.Required("equipment_id"),
        row.Required("description"),
        row.RequiredEnum<JobPriority>("priority"),
        row.RequiredDate("due_date"),
        row.OptionalDate("completed_on"),
        row.RequiredDecimal("cost_usd", min: 0m));
}

public static class ImoNumber
{
    /// <summary>IMO numbers are 7 digits; the last is the sum of the first six weighted 7..2, mod 10.</summary>
    public static bool IsValid(string? imo)
    {
        if (imo is not { Length: 7 } || !imo.All(char.IsAsciiDigit)) return false;
        return ComputeCheckDigit(imo[..6]) == imo[6] - '0';
    }

    public static int ComputeCheckDigit(string firstSixDigits) =>
        firstSixDigits.Select((c, i) => (c - '0') * (7 - i)).Sum() % 10;
}
