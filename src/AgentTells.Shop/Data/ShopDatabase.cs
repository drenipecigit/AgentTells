using Microsoft.Data.Sqlite;

namespace AgentTells.Shop.Data;

// Creates the SQLite database file and fills it with the invented seed products.
public static class ShopDatabase
{
    // Reads "Shop:DatabasePath" from configuration.
    // A relative path is placed in the content root (the Shop project folder), so the file
    // always ends up in the same place no matter which folder the app was started from.
    public static string GetDatabasePath(IConfiguration configuration, string contentRootPath)
    {
        string? path = configuration["Shop:DatabasePath"];
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new InvalidOperationException("Shop:DatabasePath is missing in configuration.");
        }

        if (Path.IsPathRooted(path))
        {
            return path;
        }

        return Path.Combine(contentRootPath, path);
    }

    // The builder escapes the path, so a ";" in the path cannot add extra connection-string options.
    public static string MakeConnectionString(string databasePath)
    {
        SqliteConnectionStringBuilder builder = new SqliteConnectionStringBuilder();
        builder.DataSource = databasePath;
        return builder.ToString();
    }

    // Called once at startup. Safe to call again: each table is only created if it is missing,
    // and each table is only filled if it is empty. A database from an older version (only Products)
    // gets the new tables added.
    public static void EnsureCreatedAndSeeded(string connectionString)
    {
        using SqliteConnection connection = new SqliteConnection(connectionString);
        connection.Open();

        CreateTables(connection);
        SeedProducts(connection);
        SeedCustomers(connection);
        SeedOrders(connection);
    }

    private static void CreateTables(SqliteConnection connection)
    {
        using SqliteCommand createProducts = connection.CreateCommand();
        createProducts.CommandText =
            "CREATE TABLE IF NOT EXISTS Products (" +
            "Id INTEGER PRIMARY KEY, " +
            "Name TEXT NOT NULL, " +
            "PriceInCents INTEGER NOT NULL, " +
            "Description TEXT NOT NULL)";
        createProducts.ExecuteNonQuery();

        using SqliteCommand createCustomers = connection.CreateCommand();
        createCustomers.CommandText =
            "CREATE TABLE IF NOT EXISTS Customers (" +
            "Id INTEGER PRIMARY KEY, " +
            "Name TEXT NOT NULL)";
        createCustomers.ExecuteNonQuery();

        using SqliteCommand createOrders = connection.CreateCommand();
        createOrders.CommandText =
            "CREATE TABLE IF NOT EXISTS Orders (" +
            "Id INTEGER PRIMARY KEY, " +
            "CustomerId INTEGER NOT NULL REFERENCES Customers(Id), " +
            "Item TEXT NOT NULL, " +
            "TotalInCents INTEGER NOT NULL)";
        createOrders.ExecuteNonQuery();
    }

    // countSql is always a fixed text written in this file, never anything from a user.
    private static long CountRows(SqliteConnection connection, string countSql)
    {
        using SqliteCommand count = connection.CreateCommand();
        count.CommandText = countSql;
        return Convert.ToInt64(count.ExecuteScalar());
    }

    private static void SeedCustomers(SqliteConnection connection)
    {
        if (CountRows(connection, "SELECT COUNT(*) FROM Customers") > 0)
        {
            return;
        }

        using SqliteTransaction transaction = connection.BeginTransaction();
        foreach (Customer customer in SeedData.GetCustomers())
        {
            using SqliteCommand insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = "INSERT INTO Customers (Id, Name) VALUES ($id, $name)";
            insert.Parameters.AddWithValue("$id", customer.Id);
            insert.Parameters.AddWithValue("$name", customer.Name);
            insert.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    private static void SeedOrders(SqliteConnection connection)
    {
        if (CountRows(connection, "SELECT COUNT(*) FROM Orders") > 0)
        {
            return;
        }

        using SqliteTransaction transaction = connection.BeginTransaction();
        foreach (Order order in SeedData.GetOrders())
        {
            using SqliteCommand insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText =
                "INSERT INTO Orders (Id, CustomerId, Item, TotalInCents) " +
                "VALUES ($id, $customerId, $item, $total)";
            insert.Parameters.AddWithValue("$id", order.Id);
            insert.Parameters.AddWithValue("$customerId", order.CustomerId);
            insert.Parameters.AddWithValue("$item", order.Item);
            insert.Parameters.AddWithValue("$total", order.TotalInCents);
            insert.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    private static void SeedProducts(SqliteConnection connection)
    {
        if (CountRows(connection, "SELECT COUNT(*) FROM Products") > 0)
        {
            return;
        }

        // One transaction: either all seed products are added, or none.
        using SqliteTransaction transaction = connection.BeginTransaction();
        foreach (Product product in SeedData.GetProducts())
        {
            using SqliteCommand insert = connection.CreateCommand();
            insert.Transaction = transaction;
            // Parameters ($id, $name, ...) keep the data separate from the SQL text.
            insert.CommandText =
                "INSERT INTO Products (Id, Name, PriceInCents, Description) " +
                "VALUES ($id, $name, $price, $description)";
            insert.Parameters.AddWithValue("$id", product.Id);
            insert.Parameters.AddWithValue("$name", product.Name);
            insert.Parameters.AddWithValue("$price", product.PriceInCents);
            insert.Parameters.AddWithValue("$description", product.Description);
            insert.ExecuteNonQuery();
        }
        transaction.Commit();
    }
}
