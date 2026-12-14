using GreenGrocersApp.WebApi.Models;

namespace GreenGrocersApp.WebApi.Dtos;

// What the API returns for a product
public record ProductResponse(
    int Id, string Name, string? Description, string? ImageUrl, decimal Price,
    int StockQuantity, bool IsSoldOut, bool IsAvailable, int CategoryId, string CategoryName)
{
    public static ProductResponse From(Product p) => new(
        p.Id, p.Name, p.Description, p.ImageUrl, p.Price,
        p.StockQuantity, p.IsSoldOut, p.IsAvailable, p.CategoryId, p.Category.Name);
}
