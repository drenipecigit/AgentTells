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
