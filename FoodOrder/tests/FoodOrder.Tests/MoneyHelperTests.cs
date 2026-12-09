using FoodOrder.Helpers;
using Xunit;

namespace FoodOrder.Tests;

public class MoneyHelperTests
{
    [Theory]
    [InlineData(0, "0 đ")]
    [InlineData(1000, "1.000 đ")]
    [InlineData(1234567, "1.234.567 đ")]
    [InlineData(50000, "50.000 đ")]
    public void ToVnd_UsesVietnameseGrouping(decimal value, string expected)
    {
        Assert.Equal(expected, value.ToVnd());
    }
}
