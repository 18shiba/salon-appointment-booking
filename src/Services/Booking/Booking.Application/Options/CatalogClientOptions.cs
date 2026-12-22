using System.ComponentModel.DataAnnotations;

namespace Booking.Application.Options;

/// <summary>
/// Where the Catalog API lives, bound from the "Catalog" configuration section.
/// Override per environment with <c>Catalog__BaseUrl</c>.
/// </summary>
public sealed class CatalogClientOptions : IValidatableObject
{
    public const string SectionName = "Catalog";

    /// <summary>Absolute http(s) URL of the Catalog API, e.g. "http://localhost:5101".</summary>
    [Required]
    public string BaseUrl { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(BaseUrl)
            && !(Uri.TryCreate(BaseUrl, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)))
        {
            yield return new ValidationResult(
                $"Catalog:BaseUrl '{BaseUrl}' must be an absolute http or https URL.",
                [nameof(BaseUrl)]);
        }
    }
}
