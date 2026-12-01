using VesselRegistry.Domain;

namespace VesselRegistry.Tests;

public class DomainTests
{
    [Theory]
    [InlineData("2024-05-30", "2026-12-01", 30)]
    [InlineData("2024-05-01", "2026-12-01", 31)]
    [InlineData("2026-11-15", "2026-12-01", 0)]
    [InlineData("2027-01-01", "2026-12-01", 0)]
    public void MonthsSinceDryDock_counts_whole_months(string lastDryDock, string asOf, int expected)
    {
        var vessel = new BulkCarrier("9322372", "B", "Malta", 2010, 50_000, DateOnly.Parse(lastDryDock), BulkCarrierClass.Supramax, 5);

        Assert.Equal(expected, vessel.MonthsSinceDryDock(DateOnly.Parse(asOf)));
    }

    [Fact]
    public void Job_is_overdue_only_when_open_and_past_due()
    {
        var asOf = TestFleet.AsOf;
        var open = new MaintenanceJob("J", "1", "E", "d", JobPriority.Low, asOf.AddDays(-3), null, 1m);
        var done = open with { CompletedOn = asOf.AddDays(-1) };
        var dueToday = open with { DueDate = asOf };

        Assert.True(open.IsOverdue(asOf));
        Assert.Equal(3, open.DaysOverdue(asOf));
        Assert.False(done.IsOverdue(asOf));
        Assert.False(dueToday.IsOverdue(asOf));
    }

    [Fact]
    public void Vessel_subtypes_describe_themselves()
    {
        Vessel tanker = new Tanker("9310006", "T", "Panama", 2015, 300_000, TestFleet.AsOf, TankerClass.Vlcc, 350_000);
        Vessel bulk = new BulkCarrier("9322372", "B", "Malta", 2012, 80_000, TestFleet.AsOf, BulkCarrierClass.Panamax, 7);

        Assert.Equal(VesselType.Tanker, tanker.Type);
        Assert.Equal("VLCC crude tanker", tanker.Describe());
        Assert.Equal("Panamax bulk carrier (7 holds)", bulk.Describe());
    }

    [Fact]
    public void Repository_rejects_duplicates_and_reports_missing_ids()
    {
        var repo = new InMemoryRepository<Equipment>();
        var item = new Equipment("EQ-1", "9310006", "Main engine", EquipmentCategory.MainEngine, "MAN", TestFleet.AsOf);
        repo.Add(item);

        Assert.Same(item, repo.GetById("eq-1"));
        Assert.Throws<DuplicateEntityException>(() => repo.Add(item));
        var ex = Assert.Throws<EntityNotFoundException>(() => repo.GetById("EQ-404"));
        Assert.Equal("EQ-404", ex.EntityId);
        Assert.True(repo.Remove("EQ-1"));
        Assert.Equal(0, repo.Count);
    }
}
