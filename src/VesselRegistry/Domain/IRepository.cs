namespace VesselRegistry.Domain;

public interface IRepository<T> where T : class, IEntity
{
    /// <exception cref="DuplicateEntityException">An entity with the same id is already stored.</exception>
    void Add(T entity);

    /// <exception cref="EntityNotFoundException">No entity has the given id.</exception>
    T GetById(string id);

    bool TryGetById(string id, out T? entity);

    IReadOnlyCollection<T> GetAll();

    IEnumerable<T> Find(Func<T, bool> predicate);

    bool Remove(string id);

    int Count { get; }
}
