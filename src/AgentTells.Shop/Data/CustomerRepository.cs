using Microsoft.Data.Sqlite;

namespace AgentTells.Shop.Data;

// Reads customers from the SQLite database. Only reads, never writes.
public class CustomerRepository
{
    private readonly string _connectionString;

    public CustomerRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public List<Customer> GetAll()
    {
        List<Customer> customers = new List<Customer>();

        using SqliteConnection connection = new SqliteConnection(_connectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Name FROM Customers ORDER BY Id";

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            customers.Add(ReadCustomer(reader));
        }

        return customers;
    }

    // Returns null when no customer has this id.
    public Customer? GetById(int id)
    {
        using SqliteConnection connection = new SqliteConnection(_connectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        // $id is a parameter: the value is sent separately, never pasted into the SQL text.
        command.CommandText = "SELECT Id, Name FROM Customers WHERE Id = $id";
        command.Parameters.AddWithValue("$id", id);

        using SqliteDataReader reader = command.ExecuteReader();
        if (reader.Read())
        {
            return ReadCustomer(reader);
        }

        return null;
    }

    // The column numbers match the order in the SELECT: 0 = Id, 1 = Name.
    private static Customer ReadCustomer(SqliteDataReader reader)
    {
        Customer customer = new Customer();
        customer.Id = reader.GetInt32(0);
        customer.Name = reader.GetString(1);
        return customer;
    }
}
