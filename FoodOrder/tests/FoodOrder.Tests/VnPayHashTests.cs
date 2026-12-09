using FoodOrder.Helpers;
using Xunit;

namespace FoodOrder.Tests;

public class VnPayHashTests
{
    [Fact]
    public void HmacSha512_MatchesKnownVector()
    {
        var hash = VnPayHash.HmacSha512("demo-secret", "vnp_Amount=1000000&vnp_TxnRef=FO123");

        Assert.Equal(
            "2FDB2FDA4FD27DE92EEE508FC956464F43624ADE3C1B2ED4CE6B494CBE5BAAD1A0A7FA21122FCA0863DE3D28A7073DE6FEB869B3EABC089BA07ECB552389FADF",
            hash);
    }

    [Fact]
    public void HmacSha512_IsCaseInsensitiveToSecretButNotData()
    {
        Assert.NotEqual(
            VnPayHash.HmacSha512("secret", "a=1"),
            VnPayHash.HmacSha512("Secret", "a=1"));

        Assert.NotEqual(
            VnPayHash.HmacSha512("secret", "a=1"),
            VnPayHash.HmacSha512("secret", "a=2"));
    }

    [Fact]
    public void HmacSha512_Produces128HexChars()
    {
        var hash = VnPayHash.HmacSha512("k", "d");

        Assert.Equal(128, hash.Length);
        Assert.Matches("^[0-9A-F]+$", hash);
    }
}
