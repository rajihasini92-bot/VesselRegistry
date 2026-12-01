namespace VesselRegistry.Domain;

public enum VesselType
{
    Tanker,
    BulkCarrier,
}

/// <summary>A ship in the managed fleet, identified by its IMO number.</summary>
public abstract class Vessel : IEntity
{
    protected Vessel(string imo, string name, string flag, int yearBuilt, int deadweightTonnes, DateOnly lastDryDock)
    {
        if (string.IsNullOrWhiteSpace(imo)) throw new ArgumentException("IMO number is required.", nameof(imo));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Vessel name is required.", nameof(name));
        if (deadweightTonnes <= 0) throw new ArgumentOutOfRangeException(nameof(deadweightTonnes), "Deadweight must be positive.");

        Imo = imo;
        Name = name;
        Flag = flag;
        YearBuilt = yearBuilt;
        DeadweightTonnes = deadweightTonnes;
        LastDryDock = lastDryDock;
    }

    public string Id => Imo;
    public string Imo { get; }
    public string Name { get; }
    public string Flag { get; }
    public int YearBuilt { get; }
    public int DeadweightTonnes { get; }
    public DateOnly LastDryDock { get; }

    public abstract VesselType Type { get; }

    /// <summary>Short commercial class description, e.g. "VLCC tanker".</summary>
    public abstract string Describe();

    /// <summary>Whole calendar months elapsed since the last dry-dock, as of <paramref name="asOf"/>.</summary>
    public int MonthsSinceDryDock(DateOnly asOf)
    {
        var months = (asOf.Year - LastDryDock.Year) * 12 + asOf.Month - LastDryDock.Month;
        if (asOf.Day < LastDryDock.Day) months--;
        return Math.Max(0, months);
    }

    public override string ToString() => $"{Name} (IMO {Imo})";
}
