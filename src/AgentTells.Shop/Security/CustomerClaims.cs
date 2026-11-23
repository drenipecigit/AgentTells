using System.Security.Claims;
using AgentTells.Shop.Data;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace AgentTells.Shop.Security;

// Turns a customer into a logged-in user, and reads the customer id back.
// The user is stored in the login cookie, which ASP.NET Core encrypts and signs.
// So the id can't be changed by hand, the way a plain "CustomerId=2" cookie could.
public static class CustomerClaims
{
    public static ClaimsPrincipal MakePrincipal(Customer customer)
    {
        List<Claim> claims = new List<Claim>();
        claims.Add(new Claim(ClaimTypes.NameIdentifier, customer.Id.ToString()));
        claims.Add(new Claim(ClaimTypes.Name, customer.Name));

        // Giving the identity an authentication type is what makes IsAuthenticated true.
        ClaimsIdentity identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }

    // Only called on pages with [Authorize], so the claim should always be there.
    // If it is missing or broken anyway, we throw instead of guessing an id.
    public static int GetCustomerId(ClaimsPrincipal user)
    {
        Claim? idClaim = user.FindFirst(ClaimTypes.NameIdentifier);
        if (idClaim == null)
        {
            throw new InvalidOperationException("The logged-in user has no customer id.");
        }

        int customerId;
        bool parsed = int.TryParse(idClaim.Value, out customerId);
        if (!parsed)
        {
            throw new InvalidOperationException("The logged-in user's customer id is not a number.");
        }

        return customerId;
    }

    // For the request log, which runs on every request, logged in or not.
    // Unlike GetCustomerId it never throws: it returns null when nobody is logged in,
    // or when the id claim is missing or broken.
    public static int? FindCustomerId(ClaimsPrincipal user)
    {
        if (user.Identity == null || !user.Identity.IsAuthenticated)
        {
            return null;
        }

        Claim? idClaim = user.FindFirst(ClaimTypes.NameIdentifier);
        if (idClaim == null)
        {
            return null;
        }

        int customerId;
        bool parsed = int.TryParse(idClaim.Value, out customerId);
        if (!parsed)
        {
            return null;
        }

        return customerId;
    }
}
