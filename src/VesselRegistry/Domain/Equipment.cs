namespace VesselRegistry.Domain;

public enum EquipmentCategory
{
    MainEngine,
    AuxiliaryEngine,
    Boiler,
    CargoPump,
    BallastSystem,
    DeckCrane,
    Navigation,
    Safety,
}

/// <summary>A maintainable item of machinery or outfitting installed on a vessel.</summary>
public sealed record Equipment(
    string Id,
    string VesselImo,
    string Name,
    EquipmentCategory Category,
    string Maker,
    DateOnly InstalledOn) : IEntity;
