using System.ComponentModel.DataAnnotations;
using Booking.Application.Options;

namespace Booking.Tests.Options;

public sealed class OptionsValidationTests
{
    private readonly SalonOptionsValidator _salonValidator = new();

    [Fact]
    public void SalonOptions_DefaultTimeZone_IsValid()
    {
        var result = _salonValidator.Validate(null, new SalonOptions { TimeZone = "Asia/Kolkata" });

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("Mars/Olympus")]
    [InlineData("")]
    [InlineData("   ")]
    public void SalonOptions_UnknownOrBlankTimeZone_Fails(string timeZone)
    {
        var result = _salonValidator.Validate(null, new SalonOptions { TimeZone = timeZone });

        Assert.True(result.Failed);
        Assert.Contains("Salon:TimeZone", result.FailureMessage);
    }

    [Fact]
    public void BookingOptions_Defaults_AreValid()
    {
        Assert.True(IsValid(new BookingOptions { HorizonDays = 60, CancellationCutoffMinutes = 120 }));
    }

    [Theory]
    [InlineData(0, 120)]
    [InlineData(366, 120)]
    [InlineData(60, -1)]
    [InlineData(60, 1441)]
    public void BookingOptions_OutOfRange_Fails(int horizonDays, int cutoffMinutes)
    {
        Assert.False(IsValid(new BookingOptions { HorizonDays = horizonDays, CancellationCutoffMinutes = cutoffMinutes }));
    }

    [Theory]
    [InlineData("http://localhost:5101")]
    [InlineData("https://catalog.example.test/")]
    public void CatalogClientOptions_AbsoluteHttpUrl_IsValid(string baseUrl)
    {
        Assert.True(IsValid(new CatalogClientOptions { BaseUrl = baseUrl }));
    }

    [Theory]
    [InlineData("")]
    [InlineData("/api")]
    [InlineData("localhost:5101")]
    [InlineData("ftp://catalog.example.test")]
    public void CatalogClientOptions_MissingRelativeOrNonHttpUrl_Fails(string baseUrl)
    {
        Assert.False(IsValid(new CatalogClientOptions { BaseUrl = baseUrl }));
    }

    private static bool IsValid(object options) =>
        Validator.TryValidateObject(options, new ValidationContext(options), validationResults: null, validateAllProperties: true);
}
