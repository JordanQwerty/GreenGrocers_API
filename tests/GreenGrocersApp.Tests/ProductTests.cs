using GreenGrocersApp.WebApi.Models;
using Xunit;

namespace GreenGrocersApp.Tests;

// Unit tests for the business rule on the Product model 
public class ProductTests
{
    [Theory]
    [InlineData(5, false, 1, true)]   
    [InlineData(5, false, 5, true)]   
    [InlineData(5, false, 6, false)]  
    [InlineData(5, false, 0, false)]  
    [InlineData(5, true, 1, false)]   
    [InlineData(0, false, 1, false)]  
    public void CanAddToCart_StockAndSoldOut(int stock, bool soldOut, int quantity, bool expected)
    {
        var product = new Product { StockQuantity = stock, IsSoldOut = soldOut };

        Assert.Equal(expected, product.CanAddToCart(quantity));
    }

    [Fact]
    public void IsNotAvailableWhenSoldOut()
    {
        var product = new Product { StockQuantity = 5, IsSoldOut = true };

        Assert.False(product.IsAvailable);
    }
}
