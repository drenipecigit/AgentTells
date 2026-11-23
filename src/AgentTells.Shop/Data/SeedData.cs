namespace AgentTells.Shop.Data;

// Invented test data for the lab shop. No real products, names or companies.
public static class SeedData
{
    public static List<Product> GetProducts()
    {
        List<Product> products = new List<Product>();
        products.Add(MakeProduct(1, "Blue Coffee Mug", 12900, "A large blue mug that holds a lot of coffee."));
        products.Add(MakeProduct(2, "Wool Socks", 8900, "Warm socks for cold winter days."));
        products.Add(MakeProduct(3, "Desk Lamp", 34900, "A small lamp with a bendable neck."));
        products.Add(MakeProduct(4, "Paper Notebook", 4500, "Eighty lined pages with a soft cover."));
        products.Add(MakeProduct(5, "Steel Water Bottle", 19900, "Keeps water cold for twelve hours."));
        products.Add(MakeProduct(6, "Canvas Tote Bag", 9900, "A simple bag for books and groceries."));
        products.Add(MakeProduct(7, "Wooden Pencil Set", 3900, "Six pencils from soft to hard."));
        products.Add(MakeProduct(8, "Green Tea Box", 6500, "Twenty bags of mild green tea."));
        products.Add(MakeProduct(9, "Rubber Plant Pot", 14900, "A pot that does not break if you drop it."));
        products.Add(MakeProduct(10, "Wall Clock", 24900, "A quiet clock with large numbers."));
        return products;
    }

    public static List<Customer> GetCustomers()
    {
        List<Customer> customers = new List<Customer>();
        customers.Add(MakeCustomer(1, "Anna"));
        customers.Add(MakeCustomer(2, "Bertil"));
        return customers;
    }

    // The order ids take turns between the customers: Anna owns 1, 3, 5 and Bertil owns 2, 4, 6.
    // That way, changing the id in the address by one always lands on the other customer's order.
    public static List<Order> GetOrders()
    {
        List<Order> orders = new List<Order>();
        orders.Add(MakeOrder(1, 1, "Blue Coffee Mug", 12900));
        orders.Add(MakeOrder(2, 2, "Wool Socks x2", 17800));
        orders.Add(MakeOrder(3, 1, "Desk Lamp", 34900));
        orders.Add(MakeOrder(4, 2, "Green Tea Box", 6500));
        orders.Add(MakeOrder(5, 1, "Wall Clock", 24900));
        orders.Add(MakeOrder(6, 2, "Paper Notebook x3", 13500));
        return orders;
    }

    private static Customer MakeCustomer(int id, string name)
    {
        Customer customer = new Customer();
        customer.Id = id;
        customer.Name = name;
        return customer;
    }

    private static Order MakeOrder(int id, int customerId, string item, int totalInCents)
    {
        Order order = new Order();
        order.Id = id;
        order.CustomerId = customerId;
        order.Item = item;
        order.TotalInCents = totalInCents;
        return order;
    }

    private static Product MakeProduct(int id, string name, int priceInCents, string description)
    {
        Product product = new Product();
        product.Id = id;
        product.Name = name;
        product.PriceInCents = priceInCents;
        product.Description = description;
        return product;
    }
}
