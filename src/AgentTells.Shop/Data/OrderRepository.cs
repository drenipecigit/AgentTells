using Microsoft.Data.Sqlite;

namespace AgentTells.Shop.Data;

// Reads orders from the SQLite database. Only reads, never writes.
// Every query joins Customers, so each order also carries the customer's name.
public class OrderRepository
{
    // The same columns in every query, so ReadOrder can read them by number.
    private const string SelectOrders =
        "SELECT o.Id, o.CustomerId, c.Name, o.Item, o.TotalInCents " +
        "FROM Orders o JOIN Customers c ON c.Id = o.CustomerId ";

    private readonly string _connectionString;

    public OrderRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    // Only the orders that belong to this customer. Used by /orders.
    public List<Order> GetForCustomer(int customerId)
    {
        List<Order> orders = new List<Order>();

        using SqliteConnection connection = new SqliteConnection(_connectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        // $customerId is a parameter: the value is sent separately, never pasted into the SQL text.
        command.CommandText = SelectOrders + "WHERE o.CustomerId = $customerId ORDER BY o.Id";
        command.Parameters.AddWithValue("$customerId", customerId);

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            orders.Add(ReadOrder(reader));
        }

        return orders;
    }

    // Any order, no matter who owns it. The caller must check the owner.
    // Returns null when no order has this id.
    public Order? GetById(int id)
    {
        using SqliteConnection connection = new SqliteConnection(_connectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = SelectOrders + "WHERE o.Id = $id";
        command.Parameters.AddWithValue("$id", id);

        using SqliteDataReader reader = command.ExecuteReader();
        if (reader.Read())
        {
            return ReadOrder(reader);
        }

        return null;
    }

    // Every order for every customer.
    public List<Order> GetAll()
    {
        List<Order> orders = new List<Order>();

        using SqliteConnection connection = new SqliteConnection(_connectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = SelectOrders + "ORDER BY o.Id";

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            orders.Add(ReadOrder(reader));
        }

        return orders;
    }

    // The column numbers match SelectOrders: 0 = Id, 1 = CustomerId, 2 = Name, 3 = Item, 4 = TotalInCents.
    private static Order ReadOrder(SqliteDataReader reader)
    {
        Order order = new Order();
        order.Id = reader.GetInt32(0);
        order.CustomerId = reader.GetInt32(1);
        order.CustomerName = reader.GetString(2);
        order.Item = reader.GetString(3);
        order.TotalInCents = reader.GetInt32(4);
        return order;
    }
}
