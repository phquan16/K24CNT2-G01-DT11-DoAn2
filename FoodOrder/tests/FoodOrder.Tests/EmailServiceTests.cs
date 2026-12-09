using FoodOrder.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FoodOrder.Tests;

public class EmailServiceTests
{
    private static EmailService Create(Dictionary<string, string?> settings) =>
        new(null!, new ConfigurationBuilder().AddInMemoryCollection(settings).Build(),
            NullLogger<EmailService>.Instance);

    [Fact]
    public void IsEnabled_FalseWhenSmtpNotConfigured()
    {
        Assert.False(Create(new()).IsEnabled);
    }

    [Fact]
    public void IsEnabled_FalseWhenOnlyHostConfigured()
    {
        var svc = Create(new() { ["Email:SmtpHost"] = "smtp.example.com" });
        Assert.False(svc.IsEnabled);
    }

    [Fact]
    public void IsEnabled_TrueWhenHostAndFromAddressConfigured()
    {
        var svc = Create(new()
        {
            ["Email:SmtpHost"] = "smtp.example.com",
            ["Email:FromAddress"] = "no-reply@example.com"
        });
        Assert.True(svc.IsEnabled);
    }

    [Fact]
    public async Task TrySendPasswordReset_ReturnsFalseWhenDisabled()
    {
        var result = await Create(new()).TrySendPasswordResetAsync("a@b.c", "A", "http://x");
        Assert.False(result);
    }
}
