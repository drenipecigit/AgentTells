using AgentTells.Shop.Data;
using AgentTells.Shop.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AgentTells.Shop.Pages;

// LAB HOLE: a hidden admin page with NO access check. No link anywhere leads here.
// Flag off: 404, exactly like a page that doesn't exist.
// Flag on: anyone, logged in or not, sees every order for every customer.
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
