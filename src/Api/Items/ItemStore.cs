namespace Api.Items;

public sealed record Item(int Id, string Name);

public sealed class ItemException(string message) : Exception(message);

/// <summary>
/// The example resource. The items are kept in memory, so they reset when the server restarts: replace this class
/// with a database (for example PostgreSQL with Entity Framework Core and a connection string) for real data.
/// </summary>
public sealed class ItemStore
{
    private readonly Lock _gate = new();
    private readonly List<Item> _items = [];
    private int _nextId = 1;

    public IReadOnlyList<Item> List()
    {
        lock (_gate)
        {
            return [.. _items];
        }
    }

    public Item Create(string? name)
    {
        var trimmed = (name ?? "").Trim();
        if (trimmed.Length == 0)
        {
            throw new ItemException("name is required");
        }
        if (trimmed.EnumerateRunes().Count() > 200)
        {
            throw new ItemException("name is too long (200 characters at most)");
        }
        lock (_gate)
        {
            var item = new Item(_nextId++, trimmed);
            _items.Add(item);
            return item;
        }
    }

    public bool Delete(int id)
    {
        lock (_gate)
        {
            return _items.RemoveAll(it => it.Id == id) > 0;
        }
    }
}
