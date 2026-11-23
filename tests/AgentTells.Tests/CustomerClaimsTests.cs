using System.Security.Claims;
using AgentTells.Shop.Data;
using AgentTells.Shop.Security;

namespace AgentTells.Tests;

public class CustomerClaimsTests
{
    [Fact]
    public void MakePrincipal_ThenGetCustomerId_GivesTheSameId()
    {
        Customer customer = new Customer();
        customer.Id = 2;
        customer.Name = "Bertil";

        ClaimsPrincipal principal = CustomerClaims.MakePrincipal(customer);

        Assert.Equal(2, CustomerClaims.GetCustomerId(principal));
    }

    [Fact]
    public void MakePrincipal_SetsTheNameAndIsAuthenticated()
    {
        Customer customer = new Customer();
        customer.Id = 1;
        customer.Name = "Anna";

        ClaimsPrincipal principal = CustomerClaims.MakePrincipal(customer);

        Assert.Equal("Anna", principal.Identity?.Name);
        Assert.True(principal.Identity?.IsAuthenticated);
    }

    [Fact]
    public void GetCustomerId_Throws_WhenTheClaimIsMissing()
    {
        ClaimsPrincipal principal = new ClaimsPrincipal(new ClaimsIdentity());

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => CustomerClaims.GetCustomerId(principal));

        Assert.Equal("The logged-in user has no customer id.", error.Message);
    }

    [Fact]
    public void GetCustomerId_Throws_WhenTheClaimIsNotANumber()
    {
        List<Claim> claims = new List<Claim>();
        claims.Add(new Claim(ClaimTypes.NameIdentifier, "abc"));
        ClaimsPrincipal principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => CustomerClaims.GetCustomerId(principal));

        Assert.Equal("The logged-in user's customer id is not a number.", error.Message);
    }
}
