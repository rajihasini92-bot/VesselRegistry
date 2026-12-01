namespace VesselRegistry.Domain;

public enum TankerClass
{
    MediumRange,
    Aframax,
    Suezmax,
    Vlcc,
}

public sealed class Tanker : Vessel
{
    public Tanker(string imo, string name, string flag, int yearBuilt, int deadweightTonnes, DateOnly lastDryDock,
        TankerClass tankerClass, int cargoTankCapacityM3)
        : base(imo, name, flag, yearBuilt, deadweightTonnes, lastDryDock)
    {
        if (cargoTankCapacityM3 <= 0) throw new ArgumentOutOfRangeException(nameof(cargoTankCapacityM3));
        TankerClass = tankerClass;
        CargoTankCapacityM3 = cargoTankCapacityM3;
    }

    public TankerClass TankerClass { get; }
    public int CargoTankCapacityM3 { get; }

    public override VesselType Type => VesselType.Tanker;

    public override string Describe() => TankerClass switch
    {
        TankerClass.MediumRange => "MR product tanker",
        TankerClass.Aframax => "Aframax tanker",
        TankerClass.Suezmax => "Suezmax tanker",
        TankerClass.Vlcc => "VLCC crude tanker",
        _ => "Tanker",
    };
}
