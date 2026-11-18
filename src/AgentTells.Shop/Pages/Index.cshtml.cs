using AgentTells.Shop.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AgentTells.Shop.Pages;

// The start page: lists every product.
public class IndexModel : PageModel
{
    private readonly ProductRepository _repository;

    public IndexModel(ProductRepository repository)
    {
        _repository = repository;
    }

    public List<Product> Products { get; private set; } = new List<Product>();

    public void OnGet()
    {
        Products = _repository.GetAll();
    }
}
