namespace AgentTells.Shop.Data;

// One product in the shop. A plain class with only data, no logic.
public class Product
{
    public int Id { get; set; }

    public string Name { get; set; } = "";

    // The price is stored in whole cents (12900 = 129.00 SEK) so we never use floating point for money.
    public int PriceInCents { get; set; }

    public string Description { get; set; } = "";
}
