using AgentTells.Shop.Data;

namespace AgentTells.Tests;

public class ProductRepositoryTests : IDisposable
{
    private readonly TestDatabase _database;
    private readonly ProductRepository _repository;

    public ProductRepositoryTests()
    {
        _database = new TestDatabase();
        ShopDatabase.EnsureCreatedAndSeeded(_database.ConnectionString);
        _repository = new ProductRepository(_database.ConnectionString);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    [Fact]
    public void GetAll_ReturnsAllTenProductsInIdOrder()
    {
        List<Product> products = _repository.GetAll();

        Assert.Equal(10, products.Count);
        Assert.Equal(1, products[0].Id);
        Assert.Equal("Blue Coffee Mug", products[0].Name);
        Assert.Equal(10, products[9].Id);
        Assert.Equal("Wall Clock", products[9].Name);
    }

    [Fact]
    public void GetById_ReturnsTheRightProduct()
    {
        Product? product = _repository.GetById(3);

        Assert.NotNull(product);
        Assert.Equal(3, product.Id);
        Assert.Equal("Desk Lamp", product.Name);
        Assert.Equal(34900, product.PriceInCents);
        Assert.Equal("A small lamp with a bendable neck.", product.Description);
    }

    [Fact]
    public void GetById_ReturnsNull_ForUnknownId()
    {
        Assert.Null(_repository.GetById(999));
    }

    [Fact]
    public void GetById_ReturnsNull_ForZero()
    {
        Assert.Null(_repository.GetById(0));
    }

    [Fact]
    public void GetById_ReturnsNull_ForNegativeId()
    {
        Assert.Null(_repository.GetById(-1));
    }
}
