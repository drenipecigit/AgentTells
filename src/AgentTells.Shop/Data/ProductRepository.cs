using Microsoft.Data.Sqlite;

namespace AgentTells.Shop.Data;

// Reads products from the SQLite database. Only reads, never writes.
public class ProductRepository
{
    private readonly string _connectionString;

    public ProductRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public List<Product> GetAll()
    {
        List<Product> products = new List<Product>();

        using SqliteConnection connection = new SqliteConnection(_connectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Name, PriceInCents, Description FROM Products ORDER BY Id";

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            products.Add(ReadProduct(reader));
        }

        return products;
    }

    // Returns null when no product has this id.
    public Product? GetById(int id)
    {
        using SqliteConnection connection = new SqliteConnection(_connectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        // $id is a parameter: the value is sent separately, never pasted into the SQL text.
        command.CommandText = "SELECT Id, Name, PriceInCents, Description FROM Products WHERE Id = $id";
        command.Parameters.AddWithValue("$id", id);

        using SqliteDataReader reader = command.ExecuteReader();
        if (reader.Read())
        {
            return ReadProduct(reader);
        }

        return null;
    }

    // The column numbers match the order in the SELECT: 0 = Id, 1 = Name, 2 = PriceInCents, 3 = Description.
    private static Product ReadProduct(SqliteDataReader reader)
    {
        Product product = new Product();
        product.Id = reader.GetInt32(0);
        product.Name = reader.GetString(1);
        product.PriceInCents = reader.GetInt32(2);
        product.Description = reader.GetString(3);
        return product;
    }
}
