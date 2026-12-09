using FoodOrder.Helpers;
using Xunit;

namespace FoodOrder.Tests;

public class SlugHelperTests
{
    [Theory]
    [InlineData("Phở Bò Đặc Biệt", "pho-bo-dac-biet")]
    [InlineData("  Gỏi cuốn tôm thịt (size nhỏ) ", "goi-cuon-tom-thit-size-nho")]
    [InlineData("Trà Đào Cam Sả", "tra-dao-cam-sa")]
    [InlineData("COMBO-2", "combo-2")]
    public void ToSlug_RemovesVietnameseDiacriticsAndSeparators(string input, string expected)
    {
        Assert.Equal(expected, SlugHelper.ToSlug(input));
    }
}
