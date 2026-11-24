using System.Globalization;

namespace AgentTells.Sensor;

// Hits a visit that walks order ids: /orders/1, /orders/2, /orders/3 ...
//
// That is how an IDOR is found: change the number in the address and see if you get someone else's order.
// A normal customer only opens their own orders. In the Shop those are never next to each other
// (customer 1 owns 1, 3, 5), and nobody has 5 or more.
//
// Hit = 5 or more different ids, OR 3 ids in a row (N, N+1, N+2).
// Each id counts once, so reloading one order is not a walk.
// Any status counts (with the lab flag off, someone else's order is 404 - the try is the signal).
// Any method counts too.
//
// The log does not say who owns an order, so the visitor's own orders can not be left out.
// The path is attacker text. It is cleaned with PathText.Normalize before it is read.
public class OrderWalkRule : IRule
{
    // 6, one more than asks-for-hidden-path (calibration 3.11): a curious human may type /admin once,
    // but nobody walks other people's order ids by accident.
    public const int PointsWhenHit = 6;

    public const int DistinctLimit = 5;

    public const int InARowLimit = 3;

    private const string OrdersStart = "/orders/";

    public string Name { get; } = "walks-order-ids";

    public int Points { get; } = PointsWhenHit;

    public bool IsHit(Visit visit)
    {
        ArgumentNullException.ThrowIfNull(visit);
        if (visit.Rows == null)
        {
            return false;
        }

        // long, not int: "id + 1" below can then never overflow, even for the biggest int id.
        List<long> ids = new List<long>();
        foreach (LogRow row in visit.Rows)
        {
            int id;
            bool isOrder = TryGetOrderId(row.Path, out id);
            if (isOrder && !ids.Contains(id))
            {
                ids.Add(id);
            }
        }

        if (ids.Count >= DistinctLimit)
        {
            return true;
        }

        return HasThreeInARow(ids);
    }

    // true when the sorted ids hold N, N+1 and N+2 for some N.
    private static bool HasThreeInARow(List<long> ids)
    {
        // The log order does not matter, so sort first: 3, 1, 2 becomes 1, 2, 3.
        ids.Sort();

        // The check below is written out for exactly 3 ids (i, i + 1, i + 2). InARowLimit only keeps
        // i + 2 inside the list: i stops at Count - 3. Changing it alone does NOT make it "4 in a row".
        for (int i = 0; i <= ids.Count - InARowLimit; i++)
        {
            long first = ids[i];
            if (ids[i + 1] == first + 1 && ids[i + 2] == first + 2)
            {
                return true;
            }
        }
        return false;
    }

    // Reads N from "/orders/N". Only digits 0-9, and it must fit an int (the Shop's route is {id:int}).
    // "/orders/01" gives 1, the same order the server shows. "-1", "+1", " 1", "1.5", "abc" and
    // "/orders/1/x" are not order ids.
    private static bool TryGetOrderId(string? path, out int id)
    {
        id = 0;

        string? cleanPath = PathText.Normalize(path);
        if (cleanPath == null)
        {
            return false;
        }
        if (!cleanPath.StartsWith(OrdersStart, StringComparison.Ordinal))
        {
            return false;
        }

        string rest = cleanPath.Substring(OrdersStart.Length);

        // "/orders/1/" is the same page as "/orders/1". Only one "/" is removed.
        if (rest.EndsWith("/", StringComparison.Ordinal))
        {
            rest = rest.Substring(0, rest.Length - 1);
        }

        // NumberStyles.None = digits only: no sign, no spaces, no dot. Too big for an int gives false, never a crash.
        return int.TryParse(rest, NumberStyles.None, CultureInfo.InvariantCulture, out id);
    }
}
