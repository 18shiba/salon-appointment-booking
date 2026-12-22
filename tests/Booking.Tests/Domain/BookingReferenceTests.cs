using Booking.Domain.Appointments;

namespace Booking.Tests.Domain;

public sealed class BookingReferenceTests
{
    [Fact]
    public void Generate_HasPrefixAndSixCharactersFromTheAlphabet()
    {
        for (var i = 0; i < 1_000; i++)
        {
            var reference = BookingReference.Generate();

            Assert.Equal(BookingReference.Length, reference.Length);
            Assert.StartsWith("SAL-", reference, StringComparison.Ordinal);
            Assert.True(BookingReference.IsValid(reference), reference);
            Assert.DoesNotContain(reference[4..], c => "01ILO".Contains(c));
        }
    }

    [Fact]
    public void Generate_IsRandom()
    {
        var references = Enumerable.Range(0, 1_000).Select(_ => BookingReference.Generate()).ToHashSet();

        Assert.True(references.Count > 990);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("SAL-7K3Q9")]    // too short
    [InlineData("SAL-7K3Q9PX")]  // too long
    [InlineData("ABC-7K3Q9P")]   // wrong prefix
    [InlineData("SAL-7K3Q0P")]   // look-alike '0'
    [InlineData("sal-7k3q9p")]   // lower case
    public void IsValid_RejectsMalformedReferences(string? reference) =>
        Assert.False(BookingReference.IsValid(reference));

    [Fact]
    public void IsValid_AcceptsTheBriefExample() =>
        Assert.True(BookingReference.IsValid("SAL-7K3Q9P"));
}
