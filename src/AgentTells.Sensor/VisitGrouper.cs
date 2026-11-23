namespace AgentTells.Sensor;

// Groups log rows into visits.
//
// - A row that sent the visitor cookie (VisitorCookieSent = true, with an id) is grouped on its VisitorId.
// - A browser's FIRST request has no cookie yet, but the log holds the new id it was given. If that id
//   comes back later on a row with the cookie, the first row joins that visit too.
// - Every other row is grouped on ClientIp + UserAgent.
//
// Values are attacker text. They are only compared with ==, field by field (case-sensitive, and
// null is not the same as ""). They are never glued into one string, so two different pairs can't collide.
//
// Note: a client can make up its own id (the Shop accepts any 32-char lowercase hex value).
// The grouper cannot tell a made-up id from a real one.
public static class VisitGrouper
{
    public static List<Visit> Group(List<LogRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        // First pass: every id that came back with the cookie.
        List<string> returnedIds = FindReturnedIds(rows);

        // Second pass: put each row in the first visit that matches, or start a new one.
        List<Visit> visits = new List<Visit>();
        foreach (LogRow row in rows)
        {
            bool isCookieRow = IsCookieRow(row, returnedIds);

            Visit? found = null;
            foreach (Visit visit in visits)
            {
                if (Matches(visit, row, isCookieRow))
                {
                    found = visit;
                    break;
                }
            }

            if (found == null)
            {
                found = StartVisit(row, isCookieRow);
                visits.Add(found);
            }

            found.Rows.Add(row);
        }

        return visits;
    }

    private static List<string> FindReturnedIds(List<LogRow> rows)
    {
        List<string> returnedIds = new List<string>();
        foreach (LogRow row in rows)
        {
            if (row.VisitorCookieSent == true && HasVisitorId(row))
            {
                returnedIds.Add(row.VisitorId!);
            }
        }
        return returnedIds;
    }

    private static bool HasVisitorId(LogRow row)
    {
        if (row.VisitorId == null)
        {
            return false;
        }
        if (row.VisitorId == "")
        {
            return false;
        }
        return true;
    }

    private static bool IsCookieRow(LogRow row, List<string> returnedIds)
    {
        if (!HasVisitorId(row))
        {
            return false;
        }

        if (row.VisitorCookieSent == true)
        {
            return true;
        }

        // No cookie on this row, but its id comes back later: a browser's first request.
        return returnedIds.Contains(row.VisitorId!);
    }

    private static bool Matches(Visit visit, LogRow row, bool isCookieRow)
    {
        if (isCookieRow)
        {
            if (!visit.GroupedByCookie)
            {
                return false;
            }
            return visit.VisitorId == row.VisitorId;
        }

        if (visit.GroupedByCookie)
        {
            return false;
        }
        if (visit.ClientIp != row.ClientIp)
        {
            return false;
        }
        if (visit.UserAgent != row.UserAgent)
        {
            return false;
        }
        return true;
    }

    private static Visit StartVisit(LogRow row, bool isCookieRow)
    {
        Visit visit = new Visit();
        if (isCookieRow)
        {
            visit.GroupedByCookie = true;
            visit.VisitorId = row.VisitorId;
        }
        else
        {
            visit.GroupedByCookie = false;
            visit.ClientIp = row.ClientIp;
            visit.UserAgent = row.UserAgent;
        }
        return visit;
    }
}
