using Catalog.Domain.Services;
using Catalog.Domain.Staff;

namespace Catalog.Infrastructure.Persistence.Seed;

/// <summary>
/// Fictional seed data, applied through EF Core HasData (part of the InitialCatalog migration).
/// Ids are fixed so that migrations stay stable. Prices are in INR.
/// </summary>
public static class CatalogSeedData
{
    public static class ServiceIds
    {
        public static readonly Guid WomensCutAndFinish = new("a1000000-0000-4000-8000-000000000001");
        public static readonly Guid MensCut = new("a1000000-0000-4000-8000-000000000002");
        public static readonly Guid BlowDry = new("a1000000-0000-4000-8000-000000000003");
        public static readonly Guid FullColour = new("a1000000-0000-4000-8000-000000000004");
        public static readonly Guid Highlights = new("a1000000-0000-4000-8000-000000000005");
        public static readonly Guid BeardTrim = new("a1000000-0000-4000-8000-000000000006");
        public static readonly Guid Manicure = new("a1000000-0000-4000-8000-000000000007");
        public static readonly Guid Facial = new("a1000000-0000-4000-8000-000000000008");
    }

    public static class StaffIds
    {
        public static readonly Guid AveryLane = new("b1000000-0000-4000-8000-000000000001");
        public static readonly Guid RowanHale = new("b1000000-0000-4000-8000-000000000002");
        public static readonly Guid NilaFerris = new("b1000000-0000-4000-8000-000000000003");
        public static readonly Guid KaiMonroe = new("b1000000-0000-4000-8000-000000000004");
    }

    public static IReadOnlyList<SalonService> Services { get; } =
    [
        SalonService.Create(ServiceIds.WomensCutAndFinish, "Women's Cut & Finish", "Consultation, wash, precision cut and blow-dry finish.", 60, 1200m),
        SalonService.Create(ServiceIds.MensCut, "Men's Cut", "Classic or modern cut with a wash and style.", 30, 500m),
        SalonService.Create(ServiceIds.BlowDry, "Blow Dry", "Wash and blow-dry for any hair length.", 30, 600m),
        SalonService.Create(ServiceIds.FullColour, "Full Colour", "Single-process colour from roots to ends, including finish.", 120, 3500m),
        SalonService.Create(ServiceIds.Highlights, "Highlights", "Foil highlights with toner and finish.", 90, 2800m),
        SalonService.Create(ServiceIds.BeardTrim, "Beard Trim", "Beard shaping and tidy-up with a hot towel.", 30, 300m),
        SalonService.Create(ServiceIds.Manicure, "Manicure", "Nail shaping, cuticle care and polish.", 60, 900m),
        SalonService.Create(ServiceIds.Facial, "Facial", "Cleanse, exfoliation, mask and moisturiser.", 60, 1500m),
    ];

    public static IReadOnlyList<StaffMember> Staff { get; } =
    [
        StaffMember.Create(StaffIds.AveryLane, "Avery Lane", "Senior stylist who loves colour work and precision cuts."),
        StaffMember.Create(StaffIds.RowanHale, "Rowan Hale", "Barber specialising in short cuts and beard styling."),
        StaffMember.Create(StaffIds.NilaFerris, "Nila Ferris", "Beauty therapist for nails and skin care."),
        StaffMember.Create(StaffIds.KaiMonroe, "Kai Monroe", "Versatile stylist comfortable with every hair type."),
    ];

    /// <summary>Rows for the StaffServices join table.</summary>
    public static IReadOnlyList<object> StaffServices { get; } =
    [
        Skill(StaffIds.AveryLane, ServiceIds.WomensCutAndFinish),
        Skill(StaffIds.AveryLane, ServiceIds.BlowDry),
        Skill(StaffIds.AveryLane, ServiceIds.FullColour),
        Skill(StaffIds.AveryLane, ServiceIds.Highlights),

        Skill(StaffIds.RowanHale, ServiceIds.MensCut),
        Skill(StaffIds.RowanHale, ServiceIds.BeardTrim),
        Skill(StaffIds.RowanHale, ServiceIds.WomensCutAndFinish),

        Skill(StaffIds.NilaFerris, ServiceIds.Manicure),
        Skill(StaffIds.NilaFerris, ServiceIds.Facial),
        Skill(StaffIds.NilaFerris, ServiceIds.BlowDry),

        Skill(StaffIds.KaiMonroe, ServiceIds.WomensCutAndFinish),
        Skill(StaffIds.KaiMonroe, ServiceIds.MensCut),
        Skill(StaffIds.KaiMonroe, ServiceIds.BlowDry),
        Skill(StaffIds.KaiMonroe, ServiceIds.FullColour),
        Skill(StaffIds.KaiMonroe, ServiceIds.Highlights),
    ];

    private static Dictionary<string, object> Skill(Guid staffId, Guid serviceId) =>
        new() { ["StaffId"] = staffId, ["ServiceId"] = serviceId };
}
