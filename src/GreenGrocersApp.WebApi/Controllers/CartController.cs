using System.ComponentModel.DataAnnotations;
using GreenGrocersApp.WebApi.Data;
using GreenGrocersApp.WebApi.Dtos;
using GreenGrocersApp.WebApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GreenGrocersApp.WebApi.Controllers;

[ApiController]
[Route("api/cart")]
public class CartController(GroceryDbContext db) : ControllerBase
{
    private const string NotAvailable = "Sold out, or not enough stock.";
    
    [HttpGet]
    public async Task<CartResponse> Get([FromHeader(Name = "X-Cart-Id"), Required, StringLength(64)] string cartId)
    {
        var cart = await LoadCart(cartId);
        return ToResponse(cart);
    }
    
    [HttpPost("items")]
    public async Task<ActionResult<CartResponse>> AddItem(
        [FromHeader(Name = "X-Cart-Id"), Required, StringLength(64)] string cartId, AddCartItemRequest request)
    {
        var product = await db.Products.FindAsync(request.ProductId);
        if (product == null)
        {
            return NotFound();
        }

        var cart = await LoadCart(cartId);
        if (cart == null)
        {
            cart = new Cart { SessionId = cartId };
            db.Carts.Add(cart);
        }
        
        // check if user has in cart add extra
        CartItem? item = null;
        foreach (var existing in cart.Items)
        {
            if (existing.ProductId == product.Id)
            {
                item = existing;
            }
        }

        var quantity = request.Quantity;
        if (item != null)
        {
            quantity = item.Quantity + request.Quantity;
        }

        if (!product.CanAddToCart(quantity))
        {
            return Conflict(NotAvailable);
        }

        if (item == null)
        {
            cart.Items.Add(new CartItem { Product = product, Quantity = quantity });
        }
        else
        {
            item.Quantity = quantity;
        }

        await db.SaveChangesAsync();
        return ToResponse(cart);
    }
    
    [HttpPut("items/{itemId:int}")]
    public async Task<ActionResult<CartResponse>> UpdateItem(
        [FromHeader(Name = "X-Cart-Id"), Required, StringLength(64)] string cartId, int itemId, UpdateCartItemRequest request)
    {
        var cart = await LoadCart(cartId);
        if (cart == null)
        {
            return NotFound();
        }

        var item = FindItem(cart, itemId);
        if (item == null)
        {
            return NotFound();
        }

        if (!item.Product.CanAddToCart(request.Quantity))
        {
            return Conflict(NotAvailable);
        }

        item.Quantity = request.Quantity;
        await db.SaveChangesAsync();
        return ToResponse(cart);
    }
    
    [HttpDelete("items/{itemId:int}")]
    public async Task<IActionResult> RemoveItem(
        [FromHeader(Name = "X-Cart-Id"), Required, StringLength(64)] string cartId, int itemId)
    {
        var cart = await LoadCart(cartId);
        if (cart == null)
        {
            return NotFound();
        }

        var item = FindItem(cart, itemId);
        if (item == null)
        {
            return NotFound();
        }

        db.CartItems.Remove(item);
        await db.SaveChangesAsync();
        return NoContent();
    }

    // Finds the cart for this cart ID, with its items and their products. Returns null if there is none yet.
    private async Task<Cart?> LoadCart(string cartId)
    {
        return await db.Carts
            .Include(c => c.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.SessionId == cartId);
    }

    private static CartItem? FindItem(Cart cart, int itemId)
    {
        foreach (var item in cart.Items)
        {
            if (item.Id == itemId)
            {
                return item;
            }
        }
        return null;
    }

    private static CartResponse ToResponse(Cart? cart)
    {
        var lines = new List<CartItemResponse>();
        var itemCount = 0;
        var total = 0m;

        if (cart != null)
        {
            foreach (var item in cart.Items.OrderBy(i => i.Id))
            {
                var lineTotal = item.Product.Price * item.Quantity;
                lines.Add(new CartItemResponse(
                    item.Id, item.ProductId, item.Product.Name, item.Product.ImageUrl,
                    item.Product.Price, item.Quantity, lineTotal));

                itemCount += item.Quantity;
                total += lineTotal;
            }
        }

        return new CartResponse(lines, itemCount, total);
    }
}
