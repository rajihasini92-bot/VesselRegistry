using VesselRegistry.Domain;
using VesselRegistry.Reporting;

namespace VesselRegistry.Tests;

public class ReportTests
{
    private readonly FleetReportService _reports = new(TestFleet.Build());

    [Fact]
    public void Overdue_jobs_are_grouped_per_vessel()
    {
        var report = _reports.OverdueJobsByVessel(TestFleet.AsOf);

        var row = Assert.Single(report.Rows);
        Assert.Equal("Test Tanker", row.VesselName);
        Assert.Equal(2, row.OverdueJobCount);
        Assert.Equal(40, row.MaxDaysOverdue);
        Assert.Equal(54_000m, row.EstimatedCostUsd);
        Assert.Equal("Critical", row.Urgency);
        Assert.Equal(["J-1", "J-2"], row.OverdueJobIds);
    }

    [Fact]
    public void Cost_is_summed_per_vessel_and_completion_month()
    {
        var rows = _reports.MaintenanceCostByVesselAndMonth(TestFleet.AsOf).Rows;

        Assert.Equal(
            [
                new MonthlyCostRow("9322372", "Test Bulker", "2026-06", 1, 12_000m),
                new MonthlyCostRow("9310006", "Test Tanker", "2026-03", 2, 85_000m),
            ],
            rows);
    }

    [Fact]
    public void Top_equipment_is_ranked_by_completed_cost()
    {
        var rows = _reports.TopCostliestEquipment(TestFleet.AsOf, count: 2).Rows;

        Assert.Equal(2, rows.Count);
        Assert.Equal((1, "EQ-1", 80_000m), (rows[0].Rank, rows[0].EquipmentId, rows[0].TotalCostUsd));
        Assert.Equal((2, "EQ-3", 12_000m), (rows[1].Rank, rows[1].EquipmentId, rows[1].TotalCostUsd));
    }

    [Fact]
    public void Dry_dock_report_excludes_vessels_exactly_at_threshold()
    {
        var row = Assert.Single(_reports.VesselsDueForDryDock(TestFleet.AsOf).Rows);

        Assert.Equal("Test Tanker", row.VesselName);
        Assert.Equal(36, row.MonthsSinceDryDock);
        Assert.Equal(6, row.MonthsOverThreshold);
        Assert.Equal("Vlcc", row.VesselClass);
        Assert.Equal("Critical", row.Priority);
    }

    [Theory]
    [InlineData(TankerClass.Vlcc, 3, "Critical")]
    [InlineData(TankerClass.MediumRange, 3, "High")]
    [InlineData(TankerClass.MediumRange, 1, "Schedule")]
    [InlineData(TankerClass.MediumRange, 9, "Critical")]
    public void Dry_dock_priority_depends_on_vessel_class(TankerClass tankerClass, int monthsOver, string expected)
    {
        var tanker = new Tanker("9310006", "T", "Panama", 2015, 100_000, TestFleet.AsOf, tankerClass, 110_000);

        Assert.Equal(expected, FleetReportService.ClassifyDryDockPriority(tanker, monthsOver));
    }

    [Fact]
    public void Capesize_escalates_sooner_than_smaller_bulkers()
    {
        var cape = new BulkCarrier("9322372", "C", "Malta", 2012, 180_000, TestFleet.AsOf, BulkCarrierClass.Capesize, 9);
        var handy = new BulkCarrier("9322372", "H", "Malta", 2012, 30_000, TestFleet.AsOf, BulkCarrierClass.Handysize, 5);

        Assert.Equal("High", FleetReportService.ClassifyDryDockPriority(cape, 1));
        Assert.Equal("Schedule", FleetReportService.ClassifyDryDockPriority(handy, 1));
    }

    [Fact]
    public async Task Sample_data_produces_non_empty_reports()
    {
        var fleet = new Fleet();
        await new VesselRegistry.Import.FleetImporter().ImportAsync(TestFleet.RepoDataDirectory, fleet);
        var reports = new FleetReportService(fleet);

        Assert.NotEmpty(reports.OverdueJobsByVessel(TestFleet.AsOf).Rows);
        Assert.NotEmpty(reports.MaintenanceCostByVesselAndMonth(TestFleet.AsOf).Rows);
        Assert.Equal(5, reports.TopCostliestEquipment(TestFleet.AsOf).Rows.Count);
        Assert.Equal(4, reports.VesselsDueForDryDock(TestFleet.AsOf).Rows.Count);
    }
}
