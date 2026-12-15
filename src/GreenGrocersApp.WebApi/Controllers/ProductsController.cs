using GreenGrocersApp.WebApi.Data;
using GreenGrocersApp.WebApi.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GreenGrocersApp.WebApi.Controllers;

// Read-only: shoppers browse products. The catalogue is loaded by the database seeder.
[ApiController]
[Route("api/products")]
public class ProductsController(GroceryDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ProductResponse>>> GetAll([FromQuery] int? categoryId)
    {
        var query = db.Products.AsNoTracking().Include(p => p.Category).AsQueryable();
        if (categoryId != null)
        {
            query = query.Where(p => p.CategoryId == categoryId);
        }

        var products = await query.OrderBy(p => p.Name).ToListAsync();
        return products.Select(ProductResponse.From).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductResponse>> GetById(int id)
    {
        var product = await db.Products.AsNoTracking().Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (product == null)
        {
            return NotFound();
        }

        return ProductResponse.From(product);
    }
}
