using System.Security.Cryptography;

namespace AgentTells.Shop.RequestLogging;

// The visitor cookie: a random id, so a later sensor can follow one visitor through the request log.
// It holds nothing personal and protects nothing (it is not a login). A client that never sends it
// back gets a new id on every request, which is itself a signal.
public static class VisitorId
{
    public const string CookieName = "AgentTells.Visitor";

    // 32 random lowercase hex characters = 128 random bits, from the operating system's secure random source.
    public static string CreateNew()
    {
        return RandomNumberGenerator.GetHexString(32, true);
    }

    // The cookie value comes from the client, so we only trust a value that we could have made:
    // exactly 32 characters, each one 0-9 or a-f. Anything else is treated as "no cookie".
    public static bool IsValid(string? value)
    {
        if (value == null)
        {
            return false;
        }

        if (value.Length != 32)
        {
            return false;
        }

        foreach (char character in value)
        {
            bool isDigit = character >= '0' && character <= '9';
            bool isHexLetter = character >= 'a' && character <= 'f';
            if (!isDigit && !isHexLetter)
            {
                return false;
            }
        }

        return true;
    }

    public static CookieOptions MakeCookieOptions(bool isHttps)
    {
        CookieOptions options = new CookieOptions();
        // JavaScript on the page can't read it.
        options.HttpOnly = true;
        // Lax, not Strict: Strict would leave the cookie out when someone follows a link from another site,
        // and the log would wrongly say "did not send the cookie". The cookie protects nothing, so Lax is enough.
        options.SameSite = SameSiteMode.Lax;
        // Only over https when the request itself was https. The lab runs on http://127.0.0.1.
        options.Secure = isHttps;
        options.Path = "/";
        // No Expires and no MaxAge: a session cookie, forgotten when the browser closes.
        return options;
    }
}
