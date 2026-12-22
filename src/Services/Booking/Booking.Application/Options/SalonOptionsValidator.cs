using Microsoft.Extensions.Options;

namespace Booking.Application.Options;

/// <summary>
/// Checks that <see cref="SalonOptions.TimeZone"/> names a time zone that exists on this machine.
/// IANA ids work on both Windows and Linux in .NET 10.
/// </summary>
public sealed class SalonOptionsValidator : IValidateOptions<SalonOptions>
{
    public ValidateOptionsResult Validate(string? name, SalonOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.TimeZone))
        {
            return ValidateOptionsResult.Fail("Salon:TimeZone is required.");
        }

        return TimeZoneInfo.TryFindSystemTimeZoneById(options.TimeZone, out _)
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail($"Salon:TimeZone '{options.TimeZone}' is not a known time zone.");
    }
}
