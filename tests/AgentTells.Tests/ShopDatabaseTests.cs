using AgentTells.Shop.Data;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace AgentTells.Tests;

public class ShopDatabaseTests
{
    private static IConfiguration MakeConfiguration(Dictionary<string, string?> settings)
    {
        ConfigurationBuilder builder = new ConfigurationBuilder();
        builder.AddInMemoryCollection(settings);
        return builder.Build();
    }

    private static long CountProducts(string connectionString)
    {
        using SqliteConnection connection = new SqliteConnection(connectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Products";
        object? result = command.ExecuteScalar();
        return Convert.ToInt64(result);
    }

    private static long CountCustomers(string connectionString)
    {
        using SqliteConnection connection = new SqliteConnection(connectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Customers";
        object? result = command.ExecuteScalar();
        return Convert.ToInt64(result);
    }

    private static long CountOrders(string connectionString)
    {
        using SqliteConnection connection = new SqliteConnection(connectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Orders";
        object? result = command.ExecuteScalar();
        return Convert.ToInt64(result);
    }

    private static List<long> GetOrderIdsForCustomer(string connectionString, int customerId)
    {
        List<long> orderIds = new List<long>();
        using SqliteConnection connection = new SqliteConnection(connectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT Id FROM Orders WHERE CustomerId = $customerId ORDER BY Id";
        command.Parameters.AddWithValue("$customerId", customerId);
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            orderIds.Add(reader.GetInt64(0));
        }
        return orderIds;
    }

    [Fact]
    public void EnsureCreatedAndSeeded_AddsTwoCustomersAndSixOrders()
    {
        using TestDatabase database = new TestDatabase();

        ShopDatabase.EnsureCreatedAndSeeded(database.ConnectionString);

        Assert.Equal(2, CountCustomers(database.ConnectionString));
        Assert.Equal(6, CountOrders(database.ConnectionString));
    }

    [Fact]
    public void EnsureCreatedAndSeeded_GivesAnnaOddOrdersAndBertilEvenOrders()
    {
        using TestDatabase database = new TestDatabase();

        ShopDatabase.EnsureCreatedAndSeeded(database.ConnectionString);

        Assert.Equal(new List<long> { 1, 3, 5 }, GetOrderIdsForCustomer(database.ConnectionString, 1));
        Assert.Equal(new List<long> { 2, 4, 6 }, GetOrderIdsForCustomer(database.ConnectionString, 2));
    }

    [Fact]
    public void EnsureCreatedAndSeeded_DoesNotAddCustomersOrOrdersTwice()
    {
        using TestDatabase database = new TestDatabase();

        ShopDatabase.EnsureCreatedAndSeeded(database.ConnectionString);
        ShopDatabase.EnsureCreatedAndSeeded(database.ConnectionString);

        Assert.Equal(2, CountCustomers(database.ConnectionString));
        Assert.Equal(6, CountOrders(database.ConnectionString));
    }

    [Fact]
    public void EnsureCreatedAndSeeded_UpgradesAnOldDatabaseThatOnlyHasProducts()
    {
        using TestDatabase database = new TestDatabase();
        // Build a database the way the previous version did: only a Products table, with one product.
        using (SqliteConnection connection = new SqliteConnection(database.ConnectionString))
        {
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText =
                "CREATE TABLE Products (Id INTEGER PRIMARY KEY, Name TEXT NOT NULL, " +
                "PriceInCents INTEGER NOT NULL, Description TEXT NOT NULL); " +
                "INSERT INTO Products VALUES (1, 'Old Product', 100, 'From before.');";
            command.ExecuteNonQuery();
        }

        ShopDatabase.EnsureCreatedAndSeeded(database.ConnectionString);

        // The products are left alone, and the new tables are created and filled.
        Assert.Equal(1, CountProducts(database.ConnectionString));
        Assert.Equal(2, CountCustomers(database.ConnectionString));
        Assert.Equal(6, CountOrders(database.ConnectionString));
    }

    [Fact]
    public void GetDatabasePath_CombinesARelativePathWithTheContentRoot()
    {
        Dictionary<string, string?> settings = new Dictionary<string, string?>();
        settings["Shop:DatabasePath"] = "shop.db";
        IConfiguration configuration = MakeConfiguration(settings);
        string contentRoot = Path.Combine(AppContext.BaseDirectory, "content");

        string path = ShopDatabase.GetDatabasePath(configuration, contentRoot);

        Assert.Equal(Path.Combine(contentRoot, "shop.db"), path);
    }

    [Fact]
    public void GetDatabasePath_KeepsARootedPath()
    {
        string rootedPath = Path.Combine(AppContext.BaseDirectory, "other.db");
        Dictionary<string, string?> settings = new Dictionary<string, string?>();
        settings["Shop:DatabasePath"] = rootedPath;
        IConfiguration configuration = MakeConfiguration(settings);
        string contentRoot = Path.Combine(AppContext.BaseDirectory, "content");

        string path = ShopDatabase.GetDatabasePath(configuration, contentRoot);

        Assert.Equal(rootedPath, path);
    }

    [Fact]
    public void GetDatabasePath_Throws_WhenSettingIsMissing()
    {
        Dictionary<string, string?> settings = new Dictionary<string, string?>();
        IConfiguration configuration = MakeConfiguration(settings);

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => ShopDatabase.GetDatabasePath(configuration, AppContext.BaseDirectory));

        Assert.Contains("Shop:DatabasePath", error.Message);
    }

    [Fact]
    public void EnsureCreatedAndSeeded_AddsTenProductsToAnEmptyDatabase()
    {
        using TestDatabase database = new TestDatabase();

        ShopDatabase.EnsureCreatedAndSeeded(database.ConnectionString);

        Assert.Equal(10, CountProducts(database.ConnectionString));
    }

    [Fact]
    public void EnsureCreatedAndSeeded_DoesNotAddProductsTwice()
    {
        using TestDatabase database = new TestDatabase();

        ShopDatabase.EnsureCreatedAndSeeded(database.ConnectionString);
        ShopDatabase.EnsureCreatedAndSeeded(database.ConnectionString);

        Assert.Equal(10, CountProducts(database.ConnectionString));
    }
}
