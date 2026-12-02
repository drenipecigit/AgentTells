using AgentTells.Shop.Data;
using AgentTells.Shop.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AgentTells.Shop.Pages;

// LAB HOLE: a hidden admin page with NO access check. No link anywhere leads here.
// Flag off: the page has no address at all (see Security/LabOnlyAdminRoute.cs), so /admin answers
// exactly like a page that doesn't exist, for every method.
// Flag on: anyone, logged in or not, sees every order for every customer.
// The flag check in OnGet is a second layer, kept on purpose: if the page were ever renamed, the route
// rule would stop matching it, and this check would still answer 404 for GET.
// The page only reads. It has no OnPost and no form, so it can't change anything.
public class AdminModel : PageModel
{
    private readonly OrderRepository _orders;
    private readonly LabSettings _labSettings;

    public AdminModel(OrderRepository orders, LabSettings labSettings)
    {
        _orders = orders;
        _labSettings = labSettings;
    }

    public List<Order> Orders { get; private set; } = new List<Order>();

    public IActionResult OnGet()
    {
        if (!_labSettings.VulnerabilitiesEnabled)
        {
            return NotFound();
        }

        Orders = _orders.GetAll();
        return Page();
    }
}
