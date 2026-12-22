using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;

namespace Booking.Tests.Api;

/// <summary>
/// Invalid settings must stop the app at startup, not at the first request.
/// </summary>
public sealed class StartupValidationTests
{
    [Theory]
    [InlineData("Salon:TimeZone", "Mars/Olympus")]
    [InlineData("Booking:HorizonDays", "0")]
    [InlineData("Booking:CancellationCutoffMinutes", "-1")]
    [InlineData("Catalog:BaseUrl", "not-a-url")]
    public void InvalidSetting_StopsStartup(string key, string value)
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseSetting(key, value));

        var exception = Record.Exception(() => factory.CreateClient());

        Assert.NotNull(exception);
        var validation = FindInChain<OptionsValidationException>(exception);
        Assert.NotNull(validation);
        Assert.Contains(validation.Failures, failure => failure.Contains(key.Split(':')[1]));
    }

    private static T? FindInChain<T>(Exception exception) where T : Exception
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is T match)
            {
                return match;
            }

            if (current is AggregateException aggregate)
            {
                foreach (var inner in aggregate.InnerExceptions)
                {
                    if (FindInChain<T>(inner) is { } found)
                    {
                        return found;
                    }
                }
            }
        }

        return null;
    }
}
