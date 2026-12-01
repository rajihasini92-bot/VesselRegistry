using System.Collections.Concurrent;

namespace VesselRegistry.Domain;

public sealed class InMemoryRepository<T> : IRepository<T> where T : class, IEntity
{
    private readonly ConcurrentDictionary<string, T> _items = new(StringComparer.OrdinalIgnoreCase);

    public int Count => _items.Count;

    public void Add(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        if (!_items.TryAdd(entity.Id, entity))
            throw new DuplicateEntityException(typeof(T).Name, entity.Id);
    }

    public T GetById(string id) =>
        _items.TryGetValue(id, out var entity) ? entity : throw new EntityNotFoundException(typeof(T).Name, id);

    public bool TryGetById(string id, out T? entity) => _items.TryGetValue(id, out entity);

    public IReadOnlyCollection<T> GetAll() => _items.Values.OrderBy(e => e.Id, StringComparer.Ordinal).ToList();

    public IEnumerable<T> Find(Func<T, bool> predicate) => GetAll().Where(predicate);

    public bool Remove(string id) => _items.TryRemove(id, out _);
}
