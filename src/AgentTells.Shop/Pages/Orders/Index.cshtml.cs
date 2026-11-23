using AgentTells.Shop.Data;
using AgentTells.Shop.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AgentTells.Shop.Pages.Orders;

// /orders: the logged-in customer's own orders. Not logged in -> sent to /login.
[Authorize]
public class IndexModel : PageModel
{
    private readonly OrderRepository _orders;

    public IndexModel(OrderRepository orders)
    {
        _orders = orders;
    }

    public List<Order> Orders { get; private set; } = new List<Order>();

    public void OnGet()
    {
        int customerId = CustomerClaims.GetCustomerId(User);
        // The database only returns this customer's orders (WHERE CustomerId = ...).
        Orders = _orders.GetForCustomer(customerId);
    }
}
