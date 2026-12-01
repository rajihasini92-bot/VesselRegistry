namespace VesselRegistry.Domain;

/// <summary>Groups the repositories that make up one managed fleet.</summary>
public sealed class Fleet(
    IRepository<Vessel> vessels,
    IRepository<Equipment> equipment,
    IRepository<MaintenanceJob> jobs)
{
    public Fleet() : this(new InMemoryRepository<Vessel>(), new InMemoryRepository<Equipment>(), new InMemoryRepository<MaintenanceJob>()) { }

    public IRepository<Vessel> Vessels { get; } = vessels;
    public IRepository<Equipment> Equipment { get; } = equipment;
    public IRepository<MaintenanceJob> Jobs { get; } = jobs;
}
