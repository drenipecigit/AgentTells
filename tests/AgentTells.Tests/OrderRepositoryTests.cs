using AgentTells.Shop.Data;

namespace AgentTells.Tests;

public class OrderRepositoryTests : IDisposable
{
    private readonly TestDatabase _database;
    private readonly OrderRepository _repository;

    public OrderRepositoryTests()
    {
        _database = new TestDatabase();
        ShopDatabase.EnsureCreatedAndSeeded(_database.ConnectionString);
        _repository = new OrderRepository(_database.ConnectionString);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    [Fact]
    public void GetForCustomer_ReturnsOnlyAnnasOrdersInIdOrder()
    {
        List<Order> orders = _repository.GetForCustomer(1);

        Assert.Equal(3, orders.Count);
        Assert.Equal(1, orders[0].Id);
        Assert.Equal(3, orders[1].Id);
        Assert.Equal(5, orders[2].Id);
        foreach (Order order in orders)
        {
            Assert.Equal(1, order.CustomerId);
            Assert.Equal("Anna", order.CustomerName);
        }
    }

    [Fact]
    public void GetForCustomer_ReturnsOnlyBertilsOrders()
    {
        List<Order> orders = _repository.GetForCustomer(2);

        Assert.Equal(3, orders.Count);
        Assert.Equal(2, orders[0].Id);
        Assert.Equal(4, orders[1].Id);
        Assert.Equal(6, orders[2].Id);
    }

    [Fact]
    public void GetForCustomer_ReturnsEmptyList_ForUnknownCustomer()
    {
        Assert.Empty(_repository.GetForCustomer(999));
    }

    [Fact]
    public void GetById_ReturnsTheRightOrderWithItsCustomerName()
    {
        Order? order = _repository.GetById(2);

        Assert.NotNull(order);
        Assert.Equal(2, order.Id);
        Assert.Equal(2, order.CustomerId);
        Assert.Equal("Bertil", order.CustomerName);
        Assert.Equal("Wool Socks x2", order.Item);
        Assert.Equal(17800, order.TotalInCents);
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

    [Fact]
    public void GetAll_ReturnsAllSixOrdersInIdOrderWithNames()
    {
        List<Order> orders = _repository.GetAll();

        Assert.Equal(6, orders.Count);
        Assert.Equal(1, orders[0].Id);
        Assert.Equal("Anna", orders[0].CustomerName);
        Assert.Equal("Blue Coffee Mug", orders[0].Item);
        Assert.Equal(6, orders[5].Id);
        Assert.Equal("Bertil", orders[5].CustomerName);
        Assert.Equal("Paper Notebook x3", orders[5].Item);
        Assert.Equal(13500, orders[5].TotalInCents);
    }
}
