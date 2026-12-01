using VesselRegistry.Domain;

namespace VesselRegistry.Tests;

internal static class TestFleet
{
    public static readonly DateOnly AsOf = new(2026, 12, 1);

    public static string RepoDataDirectory
    {
        get
        {
            for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
                if (File.Exists(Path.Combine(dir.FullName, "VesselRegistry.slnx")))
                    return Path.Combine(dir.FullName, "data");
            throw new DirectoryNotFoundException("Repository root not found.");
        }
    }

    /// <summary>Two vessels, three equipment items and a mix of completed, overdue and future jobs.</summary>
    public static Fleet Build()
    {
        var fleet = new Fleet();
        fleet.Vessels.Add(new Tanker("9310006", "Test Tanker", "Panama", 2015, 300_000, AsOf.AddMonths(-36), TankerClass.Vlcc, 350_000));
        fleet.Vessels.Add(new BulkCarrier("9322372", "Test Bulker", "Malta", 2012, 80_000, AsOf.AddMonths(-30), BulkCarrierClass.Panamax, 7));

        fleet.Equipment.Add(new Equipment("EQ-1", "9310006", "Main engine", EquipmentCategory.MainEngine, "MAN", new DateOnly(2015, 1, 1)));
        fleet.Equipment.Add(new Equipment("EQ-2", "9310006", "Cargo pump", EquipmentCategory.CargoPump, "Framo", new DateOnly(2015, 1, 1)));
        fleet.Equipment.Add(new Equipment("EQ-3", "9322372", "Deck crane", EquipmentCategory.DeckCrane, "MacGregor", new DateOnly(2012, 1, 1)));

        fleet.Jobs.Add(Job("J-1", "9310006", "EQ-1", due: AsOf.AddDays(-40), completed: null, 50_000m, JobPriority.Critical));
        fleet.Jobs.Add(Job("J-2", "9310006", "EQ-2", due: AsOf.AddDays(-5), completed: null, 4_000m));
        fleet.Jobs.Add(Job("J-3", "9310006", "EQ-1", due: new DateOnly(2026, 3, 10), completed: new DateOnly(2026, 3, 12), 80_000m));
        fleet.Jobs.Add(Job("J-4", "9310006", "EQ-2", due: new DateOnly(2026, 3, 20), completed: new DateOnly(2026, 3, 21), 5_000m));
        fleet.Jobs.Add(Job("J-5", "9322372", "EQ-3", due: new DateOnly(2026, 6, 1), completed: new DateOnly(2026, 6, 2), 12_000m));
        fleet.Jobs.Add(Job("J-6", "9322372", "EQ-3", due: AsOf.AddDays(30), completed: null, 9_000m));
        return fleet;
    }

    private static MaintenanceJob Job(string id, string imo, string eq, DateOnly due, DateOnly? completed, decimal cost,
        JobPriority priority = JobPriority.Medium) =>
        new(id, imo, eq, $"Job {id}", priority, due, completed, cost);
}
