using System.Security.Cryptography;

namespace Booking.Domain.Appointments;

/// <summary>
/// Customer-facing booking references such as <c>SAL-7K3Q9P</c>: the prefix plus six random characters
/// from an alphabet without look-alikes (no 0/O or 1/I/L). 31^6 ≈ 887 million combinations.
/// </summary>
public static class BookingReference
{
    public const string Prefix = "SAL-";
    public const int RandomLength = 6;
    public const int Length = 10; // Prefix + RandomLength
    public const string Alphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

    public static string Generate() =>
        Prefix + new string(RandomNumberGenerator.GetItems<char>(Alphabet, RandomLength));

    public static bool IsValid(string? reference) =>
        reference is { Length: Length }
        && reference.StartsWith(Prefix, StringComparison.Ordinal)
        && reference[Prefix.Length..].All(Alphabet.Contains);
}
