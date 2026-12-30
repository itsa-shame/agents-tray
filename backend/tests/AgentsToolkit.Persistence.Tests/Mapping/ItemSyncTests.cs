using AgentsToolkit.Persistence.Mapping;
using AgentsToolkit.Persistence.Repositories;

namespace AgentsToolkit.Persistence.Tests.Mapping;

public class ItemSyncTests
{
    [Fact]
    public void Only_the_differences_are_written()
    {
        var repository = new RecordingRepository(new Item("a", 1), new Item("b", 2), new Item("c", 3));

        ItemSync.Apply(repository, [new Item("a", 1), new Item("b", 20), new Item("d", 4)], item => item.Key);

        Assert.Equal(["delete c", "update b", "create d"], repository.Calls);
    }

    [Fact]
    public void Equal_items_write_nothing()
    {
        var repository = new RecordingRepository(new Item("a", 1), new Item("b", 2));

        ItemSync.Apply(repository, [new Item("a", 1), new Item("b", 2)], item => item.Key);

        Assert.Empty(repository.Calls);
    }

    [Fact]
    public void A_new_item_last_needs_no_reorder()
    {
        var repository = new RecordingRepository(new Item("a", 1));

        ItemSync.Apply(repository, [new Item("a", 1), new Item("b", 2)], item => item.Key);

        Assert.Equal(["create b"], repository.Calls);
    }

    [Fact]
    public void A_new_item_first_or_a_move_reorders()
    {
        var repository = new RecordingRepository(new Item("a", 1), new Item("b", 2));

        ItemSync.Apply(repository, [new Item("c", 3), new Item("b", 2), new Item("a", 1)], item => item.Key);

        Assert.Equal(["create c", "reorder c,b,a"], repository.Calls);
    }

    private sealed record Item(string Key, int Value);

    /// <summary>Holds items in order and records each write.</summary>
    private sealed class RecordingRepository(params Item[] items) : IOrderedRepository<Item, string>
    {
        public List<string> Calls { get; } = [];

        public IReadOnlyList<Item> FindAll()
        {
            return items;
        }

        public Item? FindById(string id)
        {
            return items.FirstOrDefault(item => item.Key == id);
        }

        public void Create(Item item)
        {
            Calls.Add($"create {item.Key}");
        }

        public void Update(Item item)
        {
            Calls.Add($"update {item.Key}");
        }

        public void Delete(string id)
        {
            Calls.Add($"delete {id}");
        }

        public void Reorder(IReadOnlyList<string> keys)
        {
            Calls.Add($"reorder {string.Join(",", keys)}");
        }
    }
}
