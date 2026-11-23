using AgentTells.Shop.Data;
using AgentTells.Shop.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AgentTells.Shop.Pages.Account;

// Pretend login for the lab: pick a customer, no password.
// The POST is protected by the antiforgery token that Razor Pages checks by default.
public class LoginModel : PageModel
{
    private readonly CustomerRepository _customers;

    public LoginModel(CustomerRepository customers)
    {
        _customers = customers;
    }

    public List<Customer> Customers { get; private set; } = new List<Customer>();

    // A GET only shows the page. It never logs anyone in or out.
    public void OnGet()
    {
        Customers = _customers.GetAll();
    }

    public async Task<IActionResult> OnPostAsync(int customerId)
    {
        Customer? customer = _customers.GetById(customerId);
        if (customer == null)
        {
            return BadRequest();
        }

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            CustomerClaims.MakePrincipal(customer));

        // Always go to /orders. We ignore ReturnUrl on purpose, so the login can't be used
        // to send someone to another site (open redirect).
        return Redirect("/orders");
    }
}
