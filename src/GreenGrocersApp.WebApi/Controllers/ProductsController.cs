using GreenGrocersApp.Alternatives;
using GreenGrocersApp.WebApi.Data;
using GreenGrocersApp.WebApi.Dtos;
using GreenGrocersApp.WebApi.Models;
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

    [HttpGet("{id:int}/alternatives")]
    public async Task<ActionResult<List<ProductResponse>>> GetAlternatives(int id, [FromQuery] int max = 3)
    {
        if (max < 1 || max > 10)
        {
            return BadRequest("max must be between 1 and 10.");
        }

        var products = await db.Products.AsNoTracking().Include(p => p.Category).ToListAsync();
        Product? target = null;
        foreach (var p in products)
        {
            if (p.Id == id)
            {
                target = p;
            }
        }

        if (target == null)
        {
            return NotFound();
        }

        var infos = new List<ProductInfo>();
        foreach (var p in products)
        {
            infos.Add(new ProductInfo(p.Id, p.Name, p.CategoryId, p.Price, p.IsAvailable));
        }

        var found = AlternativeFinder.Find(
            new ProductInfo(target.Id, target.Name, target.CategoryId, target.Price, target.IsAvailable), infos, max);

        var result = new List<ProductResponse>();
        foreach (var info in found)
        {
            foreach (var p in products)
            {
                if (p.Id == info.Id)
                {
                    result.Add(ProductResponse.From(p));
                }
            }
        }

        return result;
    }
}
