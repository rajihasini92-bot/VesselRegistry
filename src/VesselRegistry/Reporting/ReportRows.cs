namespace VesselRegistry.Reporting;

/// <summary>A named, dated set of rows ready for display or export.</summary>
public sealed record Report<TRow>(string Name, string Title, DateOnly AsOf, IReadOnlyList<TRow> Rows);

public sealed record OverdueJobsByVesselRow(
    string Imo,
    string VesselName,
    string VesselType,
    int OverdueJobCount,
    int MaxDaysOverdue,
    decimal EstimatedCostUsd,
    string Urgency,
    IReadOnlyList<string> OverdueJobIds);

public sealed record MonthlyCostRow(
    string Imo,
    string VesselName,
    string Month,
    int CompletedJobs,
    decimal TotalCostUsd);

public sealed record EquipmentCostRow(
    int Rank,
    string EquipmentId,
    string EquipmentName,
    string Category,
    string VesselName,
    int JobCount,
    decimal TotalCostUsd);

public sealed record DryDockDueRow(
    string Imo,
    string VesselName,
    string VesselType,
    string VesselClass,
    DateOnly LastDryDock,
    int MonthsSinceDryDock,
    int MonthsOverThreshold,
    string Priority);
