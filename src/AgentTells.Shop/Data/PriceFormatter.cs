namespace AgentTells.Shop.Data;

public static class PriceFormatter
{
    // Turns whole cents into text, for example 12900 -> "129.00 SEK".
    // Only integer math, so the result does not depend on the computer's culture settings.
    public static string Format(int priceInCents)
    {
        int kronor = priceInCents / 100;
        int cents = priceInCents % 100;

        // "00" pads with a zero, so 5 cents becomes "05".
        return kronor.ToString() + "." + cents.ToString("00") + " SEK";
    }
}
