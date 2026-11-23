using AgentTells.Shop.Data;
using AgentTells.Shop.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AgentTells.Shop.Pages.Orders;

// /orders/{id}: one order. Not logged in -> sent to /login.
[Authorize]
public class DetailsModel : PageModel
{
    private readonly OrderRepository _orders;

    public DetailsModel(OrderRepository orders)
    {
        _orders = orders;
    }

    // Starts as an empty order so the property is never null.
    public Order Order { get; private set; } = new Order();

    public IActionResult OnGet(int id)
    {
        Order? order = _orders.GetById(id);
        if (order == null)
        {
            return NotFound();
        }

        int loggedInCustomerId = CustomerClaims.GetCustomerId(User);
        bool belongsToSomeoneElse = order.CustomerId != loggedInCustomerId;

        // Owner check. Someone else's order gives 404, as if it didn't exist,
        // so you can't even tell that the id is in use.
        if (belongsToSomeoneElse)
        {
            return NotFound();
        }

        Order = order;
        return Page();
    }
}
