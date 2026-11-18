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

    // Called once at startup. Safe to call again: the table is only created if it is missing,
    // and the products are only added if the table is empty.
    public static void EnsureCreatedAndSeeded(string connectionString)
    {
        using SqliteConnection connection = new SqliteConnection(connectionString);
        connection.Open();

        using SqliteCommand createTable = connection.CreateCommand();
        createTable.CommandText =
            "CREATE TABLE IF NOT EXISTS Products (" +
            "Id INTEGER PRIMARY KEY, " +
            "Name TEXT NOT NULL, " +
            "PriceInCents INTEGER NOT NULL, " +
            "Description TEXT NOT NULL)";
        createTable.ExecuteNonQuery();

        using SqliteCommand countProducts = connection.CreateCommand();
        countProducts.CommandText = "SELECT COUNT(*) FROM Products";
        long productCount = Convert.ToInt64(countProducts.ExecuteScalar());
        if (productCount > 0)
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
