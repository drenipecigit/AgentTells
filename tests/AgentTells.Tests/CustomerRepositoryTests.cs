using AgentTells.Shop.Data;

namespace AgentTells.Tests;

public class CustomerRepositoryTests : IDisposable
{
    private readonly TestDatabase _database;
    private readonly CustomerRepository _repository;

    public CustomerRepositoryTests()
    {
        _database = new TestDatabase();
        ShopDatabase.EnsureCreatedAndSeeded(_database.ConnectionString);
        _repository = new CustomerRepository(_database.ConnectionString);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    [Fact]
    public void GetAll_ReturnsAnnaAndBertilInIdOrder()
    {
        List<Customer> customers = _repository.GetAll();

        Assert.Equal(2, customers.Count);
        Assert.Equal(1, customers[0].Id);
        Assert.Equal("Anna", customers[0].Name);
        Assert.Equal(2, customers[1].Id);
        Assert.Equal("Bertil", customers[1].Name);
    }

    [Fact]
    public void GetById_ReturnsTheRightCustomer()
    {
        Customer? customer = _repository.GetById(2);

        Assert.NotNull(customer);
        Assert.Equal(2, customer.Id);
        Assert.Equal("Bertil", customer.Name);
    }

    [Fact]
    public void GetById_ReturnsNull_ForUnknownId()
    {
        Assert.Null(_repository.GetById(99));
    }

    [Fact]
    public void GetById_ReturnsNull_ForZero()
    {
        Assert.Null(_repository.GetById(0));
    }
}
