namespace AgentTells.Shop.Data;

// One invented order. A plain class with only data, no logic.
public class Order
{
    public int Id { get; set; }

    // Who owns the order. The owner check on /orders/{id} compares this with the logged-in customer.
    public int CustomerId { get; set; }

    // Read from the Customers table with a JOIN, so pages can show who the order belongs to.
    public string CustomerName { get; set; } = "";

    public string Item { get; set; } = "";

    // Whole cents, like Product.PriceInCents.
    public int TotalInCents { get; set; }
}
