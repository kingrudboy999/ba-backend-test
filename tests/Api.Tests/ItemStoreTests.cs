using Api.Items;

namespace Api.Tests;

public class ItemStoreTests
{
    [Fact]
    public void CreatesListsAndDeletes()
    {
        var store = new ItemStore();
        var milk = store.Create("  Milk  ");
        Assert.Equal(new Item(1, "Milk"), milk);
        Assert.Equal([milk], store.List());
        Assert.True(store.Delete(milk.Id));
        Assert.False(store.Delete(milk.Id));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RejectsAMissingName(string? name)
    {
        var e = Assert.Throws<ItemException>(() => new ItemStore().Create(name));
        Assert.Equal("name is required", e.Message);
    }

    [Fact]
    public void CountsCharactersNotBytes()
    {
        var store = new ItemStore();
        Assert.Throws<ItemException>(() => store.Create(new string('é', 201)));
        Assert.Equal(200, store.Create(new string('é', 200)).Name.Length);
    }

    [Fact]
    public async Task GivesUniqueIdsUnderConcurrency()
    {
        var store = new ItemStore();
        await Task.WhenAll(Enumerable.Range(0, 50).Select(_ => Task.Run(() => store.Create("x"))));
        Assert.Equal(50, store.List().Select(it => it.Id).Distinct().Count());
    }
}
