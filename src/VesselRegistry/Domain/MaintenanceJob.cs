namespace VesselRegistry.Domain;

public enum JobPriority
{
    Low,
    Medium,
    High,
    Critical,
}

/// <summary>
/// A planned maintenance job. <see cref="CostUsd"/> is the actual cost once completed,
/// otherwise the budgeted estimate.
/// </summary>
public sealed record MaintenanceJob(
    string Id,
    string VesselImo,
    string EquipmentId,
    string Description,
    JobPriority Priority,
    DateOnly DueDate,
    DateOnly? CompletedOn,
    decimal CostUsd) : IEntity
{
    public bool IsCompleted => CompletedOn is not null;

    public bool IsOverdue(DateOnly asOf) => !IsCompleted && DueDate < asOf;

    public int DaysOverdue(DateOnly asOf) => IsOverdue(asOf) ? asOf.DayNumber - DueDate.DayNumber : 0;
}
