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
