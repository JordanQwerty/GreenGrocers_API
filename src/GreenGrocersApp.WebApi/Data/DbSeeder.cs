using System.Text.Json;
using System.Text.Json.Serialization;
using GreenGrocersApp.WebApi.Models;

namespace GreenGrocersApp.WebApi.Data;

public static class DbSeeder
{
    private static readonly (string File, string Category)[] Sources =
    [
        ("milks.json", "Milk"),
        ("cheeses.json", "Cheese"),
        ("breakfast-cereals.json", "Cereals"),
    ];

    public static void Seed(GroceryDbContext db)
    {
        if (db.Products.Any()) return; 

        var rng = new Random(42); 
        var count = 0;

        foreach (var (file, categoryName) in Sources)
        {
            var category = new Category { Name = categoryName };
            var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "Seed", file));

            var items = JsonSerializer.Deserialize<OffResponse>(json)!.Products;
            
            foreach (var item in items)
            {
                count++;
                var soldOut = count % 6 == 0; // every sixth product is sold out

                db.Products.Add(new Product
                {
                    Name = item.Name!.Trim(),
                    ImageUrl = item.Image,
                    Category = category,
                    Price = Math.Round((decimal)(0.5 + rng.NextDouble() * 6), 2),
                    StockQuantity = soldOut ? 0 : rng.Next(1, 51),
                    IsSoldOut = soldOut,
                });
            }
        }

        db.SaveChanges();
    }

    // Only the fields being used from the Open Food Facts response
    private record OffResponse([property: JsonPropertyName("products")] List<OffProduct> Products);

    private record OffProduct(
        [property: JsonPropertyName("product_name")] string? Name,
        [property: JsonPropertyName("image_front_small_url")] string? Image);
}
