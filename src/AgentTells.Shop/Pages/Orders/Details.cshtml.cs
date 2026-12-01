using AgentTells.Shop.Data;
using AgentTells.Shop.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AgentTells.Shop.Pages.Orders;

// /orders/{id}: one order. Not logged in -> sent to /login.
[Authorize]
public class DetailsModel : PageModel
{
    private readonly OrderRepository _orders;
    private readonly LabSettings _labSettings;

    public DetailsModel(OrderRepository orders, LabSettings labSettings)
    {
        _orders = orders;
        _labSettings = labSettings;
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

        // LAB HOLE (IDOR). With the flag off, someone else's order gives 404, as if it didn't exist,
        // so you can't even tell that the id is in use.
        // With the flag on, this check is skipped, so any logged-in customer can read any order
        // by changing the id in the address.
        if (belongsToSomeoneElse && !_labSettings.VulnerabilitiesEnabled)
        {
            return NotFound();
        }

        Order = order;
        return Page();
    }

    // Runs before the handler. When the request method has no handler here (for example OPTIONS,
    // since there is no OnOptions), Razor Pages does not run OnGet, so the owner check never runs.
    // Without this method the answer is 200 with an empty body (seen with curl against the real
    // server): no order data, but a different answer than for an order that does not exist.
    // So: no handler means 404, the same answer as an order that does not exist.
    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        if (context.HandlerMethod == null)
        {
            context.Result = NotFound();
        }
    }
}
