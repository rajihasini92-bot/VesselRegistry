using System.Globalization;
using VesselRegistry.Common;
using VesselRegistry.Domain;
using VesselRegistry.Import;

namespace VesselRegistry.DataGeneration;

/// <summary>
/// Writes a deterministic, entirely fictional fleet (15 vessels, 60 equipment items, 60 jobs) relative to a reference date.
/// A handful of deliberately invalid rows are appended to each file to exercise import validation.
/// </summary>
public sealed class SyntheticFleetGenerator(DateOnly referenceDate, int seed = 20261201)
{
    private static readonly string[] Names =
    [
        "Coral Horizon", "Nordic Tern", "Sagar Pride", "Amber Meridian", "Bay of Kestrels",
        "Iron Albatross", "Jade Monsoon", "Silver Petrel", "Cape Lumen", "Ocean Tamarind",
        "Polar Orchid", "Red Sea Falcon", "Granite Voyager", "Laccadive Star", "Blue Kittiwake",
    ];

    private static readonly string[] Flags = ["Panama", "Liberia", "Marshall Islands", "Singapore", "India", "Malta"];

    // Months since last dry-dock per vessel; four exceed the 30-month threshold and one sits exactly on it.
    private static readonly int[] DryDockMonthsAgo = [8, 14, 31, 20, 26, 12, 34, 18, 22, 38, 10, 30, 42, 16, 24];

    private readonly Random _random = new(seed);

    public async Task<(int Vessels, int Equipment, int Jobs)> WriteAsync(string directory, CancellationToken ct = default)
    {
        Directory.CreateDirectory(directory);
        var vessels = new List<string[]>();
        var equipment = new List<string[]>();
        var jobs = new List<string[]>();

        for (var v = 0; v < Names.Length; v++)
        {
            var isTanker = v % 2 == 0;
            var imo = MakeImo(931_000 + v * 1_237);
            var yearBuilt = referenceDate.Year - _random.Next(4, 19);
            var lastDryDock = referenceDate.AddMonths(-DryDockMonthsAgo[v]).AddDays(-_random.Next(0, 20));

            var dwt = DwtFor(v, isTanker);

            vessels.Add(isTanker
                ? [imo, Names[v], "Tanker", TankerClassFor(v), Flags[v % Flags.Length], Inv(yearBuilt), Inv(dwt),
                    Date(lastDryDock), Inv((int)Math.Round(dwt * 1.17 / 100) * 100), ""]
                : [imo, Names[v], "BulkCarrier", BulkClassFor(v), Flags[v % Flags.Length], Inv(yearBuilt), Inv(dwt),
                    Date(lastDryDock), "", Inv(v % 4 == 1 ? 5 : 7)]);

            EquipmentCategory[] categories = isTanker
                ? [EquipmentCategory.MainEngine, EquipmentCategory.AuxiliaryEngine, EquipmentCategory.CargoPump, EquipmentCategory.Boiler]
                : [EquipmentCategory.MainEngine, EquipmentCategory.AuxiliaryEngine, EquipmentCategory.DeckCrane, EquipmentCategory.BallastSystem];

            for (var e = 0; e < categories.Length; e++)
            {
                var category = categories[e];
                var equipmentId = $"EQ-{v + 1:00}{e + 1:00}";
                var installed = new DateOnly(yearBuilt, 1 + _random.Next(0, 12), 1);
                equipment.Add([equipmentId, imo, EquipmentName(category, e), category.ToString(), MakerFor(category), Date(installed)]);

                var k = v * categories.Length + e;
                jobs.Add(MakeJob($"MJ-{k + 1:0000}", imo, equipmentId, category, k));
            }
        }

        AppendInvalidRows(vessels, equipment, jobs);

        await WriteCsvAsync(Path.Combine(directory, FleetImporter.VesselsFile),
            ["imo", "name", "type", "class", "flag", "year_built", "dwt", "last_dry_dock", "cargo_tank_capacity_m3", "hold_count"], vessels, ct);
        await WriteCsvAsync(Path.Combine(directory, FleetImporter.EquipmentFile),
            ["equipment_id", "vessel_imo", "name", "category", "maker", "installed_on"], equipment, ct);
        await WriteCsvAsync(Path.Combine(directory, FleetImporter.JobsFile),
            ["job_id", "vessel_imo", "equipment_id", "description", "priority", "due_date", "completed_on", "cost_usd"], jobs, ct);

        return (vessels.Count, equipment.Count, jobs.Count);
    }

    private string[] MakeJob(string id, string imo, string equipmentId, EquipmentCategory category, int k)
    {
        var (description, minCost, maxCost) = category switch
        {
            EquipmentCategory.MainEngine => ("Main engine unit overhaul (piston, liner, rings)", 45_000, 120_000),
            EquipmentCategory.AuxiliaryEngine => ("Auxiliary generator 12,000 h decarbonisation", 8_000, 25_000),
            EquipmentCategory.CargoPump => ("Cargo pump mechanical seal replacement", 10_000, 32_000),
            EquipmentCategory.Boiler => ("Boiler survey, tube cleaning and safety-valve test", 6_000, 18_000),
            EquipmentCategory.DeckCrane => ("Deck crane wire renewal and slewing-ring inspection", 12_000, 36_000),
            EquipmentCategory.BallastSystem => ("Ballast water treatment UV lamp & filter service", 5_000, 15_000),
            _ => ("General maintenance", 1_000, 5_000),
        };
        var cost = Math.Round((decimal)(minCost + _random.NextDouble() * (maxCost - minCost)), 2);

        // Every 7th job (offset 3) plus job index 1 is open and past due, so the first vessel has two overdue jobs;
        // offset 6 is open and due in future; the rest are completed.
        string due, completed;
        JobPriority priority;
        switch (k == 1 ? 3 : k % 7)
        {
            case 3:
                due = Date(referenceDate.AddDays(-_random.Next(5, 120)));
                completed = "";
                priority = k % 14 == 3 ? JobPriority.Critical : JobPriority.High;
                break;
            case 6:
                due = Date(referenceDate.AddDays(_random.Next(10, 150)));
                completed = "";
                priority = JobPriority.Medium;
                break;
            default:
                var dueDate = referenceDate.AddMonths(-_random.Next(1, 12)).AddDays(-_random.Next(0, 25));
                due = Date(dueDate);
                completed = Date(dueDate.AddDays(_random.Next(-10, 8)));
                priority = (JobPriority)(k % 3);
                break;
        }

        return [id, imo, equipmentId, description, priority.ToString(), due, completed, cost.ToString("0.00", CultureInfo.InvariantCulture)];
    }

    private static void AppendInvalidRows(List<string[]> vessels, List<string[]> equipment, List<string[]> jobs)
    {
        vessels.Add(["9999999", "Phantom Trader", "Tanker", "Aframax", "Panama", "2015", "105000", "2024-05-01", "120000", ""]);
        equipment.Add(["EQ-9901", "1234567", "Orphan purifier", "AuxiliaryEngine", "Alfa Laval", "2018-03-01"]);
        jobs.Add(["MJ-9001", vessels[0][0], "EQ-0101", "Bad due date sample", "High", "2026-13-45", "", "1500.00"]);
        jobs.Add(["MJ-9002", vessels[0][0], "EQ-0102", "Negative cost sample", "Low", "2026-06-01", "2026-06-02", "-250.00"]);
        jobs.Add(["MJ-9003", vessels[1][0], "EQ-7777", "Unknown equipment sample", "Medium", "2026-07-01", "", "900.00"]);
        jobs.Add(["MJ-0001", vessels[0][0], "EQ-0101", "Duplicate job id sample", "Low", "2026-02-01", "", "100.00"]);
    }

    private static async Task WriteCsvAsync(string path, string[] header, IEnumerable<string[]> rows, CancellationToken ct)
    {
        await using var writer = new StreamWriter(path);
        await writer.WriteLineAsync(CsvText.JoinLine(header).AsMemory(), ct);
        foreach (var row in rows)
            await writer.WriteLineAsync(CsvText.JoinLine(row).AsMemory(), ct);
    }

    private static string MakeImo(int firstSix)
    {
        var prefix = firstSix.ToString("000000", CultureInfo.InvariantCulture);
        return prefix + ImoNumber.ComputeCheckDigit(prefix);
    }

    private static string TankerClassFor(int v) => (v / 2 % 4) switch { 0 => "MR", 1 => "Aframax", 2 => "Suezmax", _ => "VLCC" };

    private static string BulkClassFor(int v) => (v / 2 % 4) switch { 0 => "Handysize", 1 => "Supramax", 2 => "Panamax", _ => "Capesize" };

    private int DwtFor(int v, bool tanker) => (tanker, v / 2 % 4) switch
    {
        (true, 0) => _random.Next(45_000, 52_000),
        (true, 1) => _random.Next(100_000, 120_000),
        (true, 2) => _random.Next(150_000, 165_000),
        (true, _) => _random.Next(290_000, 320_000),
        (false, 0) => _random.Next(28_000, 38_000),
        (false, 1) => _random.Next(52_000, 60_000),
        (false, 2) => _random.Next(74_000, 82_000),
        (false, _) => _random.Next(170_000, 210_000),
    };

    private static string EquipmentName(EquipmentCategory category, int index) => category switch
    {
        EquipmentCategory.MainEngine => "Main engine",
        EquipmentCategory.AuxiliaryEngine => $"Diesel generator No.{index}",
        EquipmentCategory.CargoPump => "Cargo oil pump No.1",
        EquipmentCategory.Boiler => "Auxiliary boiler",
        EquipmentCategory.DeckCrane => "Deck crane No.2",
        EquipmentCategory.BallastSystem => "Ballast water treatment system",
        _ => category.ToString(),
    };

    private static string MakerFor(EquipmentCategory category) => category switch
    {
        EquipmentCategory.MainEngine => "MAN Energy Solutions",
        EquipmentCategory.AuxiliaryEngine => "Yanmar",
        EquipmentCategory.CargoPump => "Framo",
        EquipmentCategory.Boiler => "Alfa Laval",
        EquipmentCategory.DeckCrane => "MacGregor",
        EquipmentCategory.BallastSystem => "Wärtsilä",
        _ => "Generic Marine",
    };

    private static string Inv(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
