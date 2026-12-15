using System.ComponentModel.DataAnnotations;

namespace GreenGrocersApp.WebApi.Dtos;

public class AddCartItemRequest
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Range(1, 100)]
    public int Quantity { get; set; } = 1;
}

public class UpdateCartItemRequest
{
    [Range(1, 100)]
    public int Quantity { get; set; }
}

public record CartItemResponse(
    int Id, int ProductId, string Name, string? ImageUrl,
    decimal UnitPrice, int Quantity, decimal LineTotal);

public record CartResponse(List<CartItemResponse> Items, int ItemCount, decimal Total);
