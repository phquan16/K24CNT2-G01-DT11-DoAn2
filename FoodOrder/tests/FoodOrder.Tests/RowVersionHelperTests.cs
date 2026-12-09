using FoodOrder.Helpers;
using Xunit;

namespace FoodOrder.Tests;

public class RowVersionHelperTests
{
    [Fact]
    public void TryParse_AcceptsValidBase64()
    {
        var ok = RowVersionHelper.TryParse("AQID", out var value);

        Assert.True(ok);
        Assert.Equal(new byte[] { 1, 2, 3 }, value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not base64!")]
    public void TryParse_RejectsInvalidInput(string? input)
    {
        Assert.False(RowVersionHelper.TryParse(input, out _));
    }
}
