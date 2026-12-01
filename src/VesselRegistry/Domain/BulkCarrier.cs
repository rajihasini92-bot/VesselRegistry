namespace VesselRegistry.Domain;

public enum BulkCarrierClass
{
    Handysize,
    Supramax,
    Panamax,
    Capesize,
}

public sealed class BulkCarrier : Vessel
{
    public BulkCarrier(string imo, string name, string flag, int yearBuilt, int deadweightTonnes, DateOnly lastDryDock,
        BulkCarrierClass bulkClass, int holdCount)
        : base(imo, name, flag, yearBuilt, deadweightTonnes, lastDryDock)
    {
        if (holdCount <= 0) throw new ArgumentOutOfRangeException(nameof(holdCount));
        BulkClass = bulkClass;
        HoldCount = holdCount;
    }

    public BulkCarrierClass BulkClass { get; }
    public int HoldCount { get; }

    public override VesselType Type => VesselType.BulkCarrier;

    public override string Describe() => $"{BulkClass} bulk carrier ({HoldCount} holds)";
}
