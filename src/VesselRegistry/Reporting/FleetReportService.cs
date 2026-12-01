using System.Globalization;
using VesselRegistry.Domain;

namespace VesselRegistry.Reporting;

public interface IFleetReportService
{
    Report<OverdueJobsByVesselRow> OverdueJobsByVessel(DateOnly asOf);
    Report<MonthlyCostRow> MaintenanceCostByVesselAndMonth(DateOnly asOf);
    Report<EquipmentCostRow> TopCostliestEquipment(DateOnly asOf, int count = 5);
    Report<DryDockDueRow> VesselsDueForDryDock(DateOnly asOf, int thresholdMonths = DefaultDryDockThresholdMonths);

    const int DefaultDryDockThresholdMonths = 30;
}

/// <summary>
/// Cost reports use completed jobs only (actual spend); open jobs carry estimates, which the overdue report shows separately.
/// </summary>
public sealed class FleetReportService(Fleet fleet) : IFleetReportService
{
    public Report<OverdueJobsByVesselRow> OverdueJobsByVessel(DateOnly asOf)
    {
        var rows = fleet.Jobs.GetAll()
            .Where(job => job.IsOverdue(asOf))
            .GroupBy(job => job.VesselImo)
            .Select(group =>
            {
                var vessel = fleet.Vessels.GetById(group.Key);
                var maxDays = group.Max(job => job.DaysOverdue(asOf));
                var hasCritical = group.Any(job => job.Priority == JobPriority.Critical);
                return new OverdueJobsByVesselRow(
                    vessel.Imo,
                    vessel.Name,
                    vessel.Type.ToString(),
                    group.Count(),
                    maxDays,
                    group.Sum(job => job.CostUsd),
                    ClassifyUrgency(maxDays, hasCritical),
                    group.OrderBy(job => job.DueDate).Select(job => job.Id).ToList());
            })
            .OrderByDescending(row => row.MaxDaysOverdue)
            .ThenBy(row => row.VesselName)
            .ToList();

        return new Report<OverdueJobsByVesselRow>("overdue-jobs-by-vessel", "Overdue maintenance jobs per vessel", asOf, rows);
    }

    public Report<MonthlyCostRow> MaintenanceCostByVesselAndMonth(DateOnly asOf)
    {
        var rows = (
                from job in fleet.Jobs.GetAll()
                where job.CompletedOn is { } done && done <= asOf
                join vessel in fleet.Vessels.GetAll() on job.VesselImo equals vessel.Imo
                group job by new { vessel.Imo, vessel.Name, Month = job.CompletedOn!.Value.ToString("yyyy-MM", CultureInfo.InvariantCulture) }
                into g
                orderby g.Key.Name, g.Key.Month
                select new MonthlyCostRow(g.Key.Imo, g.Key.Name, g.Key.Month, g.Count(), g.Sum(j => j.CostUsd)))
            .ToList();

        return new Report<MonthlyCostRow>("maintenance-cost-by-vessel-month", "Maintenance cost by vessel and month (completed jobs)", asOf, rows);
    }

    public Report<EquipmentCostRow> TopCostliestEquipment(DateOnly asOf, int count = 5)
    {
        var rows = fleet.Jobs.GetAll()
            .Where(job => job.CompletedOn is { } done && done <= asOf)
            .GroupBy(job => job.EquipmentId)
            .Select(group => (Equipment: fleet.Equipment.GetById(group.Key), Jobs: group.Count(), Total: group.Sum(job => job.CostUsd)))
            .OrderByDescending(x => x.Total)
            .ThenBy(x => x.Equipment.Id)
            .Take(count)
            .Select((x, index) => new EquipmentCostRow(
                index + 1,
                x.Equipment.Id,
                x.Equipment.Name,
                x.Equipment.Category.ToString(),
                fleet.Vessels.GetById(x.Equipment.VesselImo).Name,
                x.Jobs,
                x.Total))
            .ToList();

        return new Report<EquipmentCostRow>("top-costliest-equipment", $"Top {count} costliest equipment (completed jobs)", asOf, rows);
    }

    public Report<DryDockDueRow> VesselsDueForDryDock(DateOnly asOf, int thresholdMonths = IFleetReportService.DefaultDryDockThresholdMonths)
    {
        var rows = fleet.Vessels.GetAll()
            .Select(vessel => (Vessel: vessel, Months: vessel.MonthsSinceDryDock(asOf)))
            .Where(x => x.Months > thresholdMonths)
            .OrderByDescending(x => x.Months)
            .Select(x => new DryDockDueRow(
                x.Vessel.Imo,
                x.Vessel.Name,
                x.Vessel.Type.ToString(),
                ClassOf(x.Vessel),
                x.Vessel.LastDryDock,
                x.Months,
                x.Months - thresholdMonths,
                ClassifyDryDockPriority(x.Vessel, x.Months - thresholdMonths)))
            .ToList();

        return new Report<DryDockDueRow>("vessels-due-for-dry-dock", $"Vessels more than {thresholdMonths} months since last dry-dock", asOf, rows);
    }

    internal static string ClassifyUrgency(int maxDaysOverdue, bool hasCritical) => (maxDaysOverdue, hasCritical) switch
    {
        (_, true) => "Critical",
        ( > 60, _) => "High",
        ( > 14, _) => "Medium",
        _ => "Low",
    };

    internal static string ClassOf(Vessel vessel) => vessel switch
    {
        Tanker t => t.TankerClass.ToString(),
        BulkCarrier b => b.BulkClass.ToString(),
        _ => "Unknown",
    };

    /// <summary>Large vessels lose the most charter revenue when forced off-hire, so they escalate sooner.</summary>
    internal static string ClassifyDryDockPriority(Vessel vessel, int monthsOver) => (vessel, monthsOver) switch
    {
        (_, >= 9) => "Critical",
        (Tanker { TankerClass: TankerClass.Vlcc or TankerClass.Suezmax }, >= 3) => "Critical",
        (BulkCarrier { BulkClass: BulkCarrierClass.Capesize }, >= 1) => "High",
        (_, >= 3) => "High",
        _ => "Schedule",
    };
}
