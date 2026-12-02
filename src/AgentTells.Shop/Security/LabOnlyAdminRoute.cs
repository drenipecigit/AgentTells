using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AgentTells.Shop.Security;

// Makes the hidden admin page (Pages/Admin.cshtml) exist ONLY in lab mode.
// With the flag off, the page gets no address at all, so /admin answers exactly like a page that
// does not exist, for every method (GET, OPTIONS, POST, ...) and every spelling (/Admin, /admin/, ...).
// Without this, OPTIONS /admin answered 200 (Razor Pages answers when no handler matches the method,
// and the flag check in OnGet never runs), while a page that does not exist answers 405.
//
// How it works: Razor Pages asks every "route model convention" about every page at startup.
// A page's "selectors" are its addresses. A page with no selectors gets no endpoint, so the
// router never sends a request to it.
public class LabOnlyAdminRoute : IPageRouteModelConvention
{
    // The admin page's path inside the Pages folder, without ".cshtml".
    private const string AdminPagePath = "/Admin";

    private readonly LabSettings _labSettings;

    public LabOnlyAdminRoute(LabSettings labSettings)
    {
        _labSettings = labSettings;
    }

    // Called once for every page when the app starts.
    public void Apply(PageRouteModel model)
    {
        // Lab mode: the admin page keeps its address, so the experiments can run again.
        if (_labSettings.VulnerabilitiesEnabled)
        {
            return;
        }

        if (model.ViewEnginePath == AdminPagePath)
        {
            model.Selectors.Clear();
        }
    }

    // Program.cs passes this method to AddRazorPages (a named method instead of a lambda).
    public void AddTo(RazorPagesOptions options)
    {
        options.Conventions.Add(this);
    }
}
