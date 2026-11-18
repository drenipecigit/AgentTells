using AgentTells.Shop.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AgentTells.Shop.Pages.Products;

// The page for one product, at /products/{id}.
public class DetailsModel : PageModel
{
    private readonly ProductRepository _repository;

    public DetailsModel(ProductRepository repository)
    {
        _repository = repository;
    }

    // Starts as an empty product so the property is never null.
    public Product Product { get; private set; } = new Product();

    public IActionResult OnGet(int id)
    {
        Product? product = _repository.GetById(id);
        if (product == null)
        {
            // Unknown id: a plain 404, no error page with details.
            return NotFound();
        }

        Product = product;
        return Page();
    }
}
