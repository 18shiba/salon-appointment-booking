using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Catalog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Services",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Services", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Staff",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Bio = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Staff", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StaffServices",
                columns: table => new
                {
                    StaffId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffServices", x => new { x.StaffId, x.ServiceId });
                    table.ForeignKey(
                        name: "FK_StaffServices_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StaffServices_Staff_StaffId",
                        column: x => x.StaffId,
                        principalTable: "Staff",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Services",
                columns: new[] { "Id", "Description", "DurationMinutes", "IsActive", "Name", "Price" },
                values: new object[,]
                {
                    { new Guid("a1000000-0000-4000-8000-000000000001"), "Consultation, wash, precision cut and blow-dry finish.", 60, true, "Women's Cut & Finish", 1200m },
                    { new Guid("a1000000-0000-4000-8000-000000000002"), "Classic or modern cut with a wash and style.", 30, true, "Men's Cut", 500m },
                    { new Guid("a1000000-0000-4000-8000-000000000003"), "Wash and blow-dry for any hair length.", 30, true, "Blow Dry", 600m },
                    { new Guid("a1000000-0000-4000-8000-000000000004"), "Single-process colour from roots to ends, including finish.", 120, true, "Full Colour", 3500m },
                    { new Guid("a1000000-0000-4000-8000-000000000005"), "Foil highlights with toner and finish.", 90, true, "Highlights", 2800m },
                    { new Guid("a1000000-0000-4000-8000-000000000006"), "Beard shaping and tidy-up with a hot towel.", 30, true, "Beard Trim", 300m },
                    { new Guid("a1000000-0000-4000-8000-000000000007"), "Nail shaping, cuticle care and polish.", 60, true, "Manicure", 900m },
                    { new Guid("a1000000-0000-4000-8000-000000000008"), "Cleanse, exfoliation, mask and moisturiser.", 60, true, "Facial", 1500m }
                });

            migrationBuilder.InsertData(
                table: "Staff",
                columns: new[] { "Id", "Bio", "DisplayName", "IsActive" },
                values: new object[,]
                {
                    { new Guid("b1000000-0000-4000-8000-000000000001"), "Senior stylist who loves colour work and precision cuts.", "Avery Lane", true },
                    { new Guid("b1000000-0000-4000-8000-000000000002"), "Barber specialising in short cuts and beard styling.", "Rowan Hale", true },
                    { new Guid("b1000000-0000-4000-8000-000000000003"), "Beauty therapist for nails and skin care.", "Nila Ferris", true },
                    { new Guid("b1000000-0000-4000-8000-000000000004"), "Versatile stylist comfortable with every hair type.", "Kai Monroe", true }
                });

            migrationBuilder.InsertData(
                table: "StaffServices",
                columns: new[] { "ServiceId", "StaffId" },
                values: new object[,]
                {
                    { new Guid("a1000000-0000-4000-8000-000000000001"), new Guid("b1000000-0000-4000-8000-000000000001") },
                    { new Guid("a1000000-0000-4000-8000-000000000003"), new Guid("b1000000-0000-4000-8000-000000000001") },
                    { new Guid("a1000000-0000-4000-8000-000000000004"), new Guid("b1000000-0000-4000-8000-000000000001") },
                    { new Guid("a1000000-0000-4000-8000-000000000005"), new Guid("b1000000-0000-4000-8000-000000000001") },
                    { new Guid("a1000000-0000-4000-8000-000000000001"), new Guid("b1000000-0000-4000-8000-000000000002") },
                    { new Guid("a1000000-0000-4000-8000-000000000002"), new Guid("b1000000-0000-4000-8000-000000000002") },
                    { new Guid("a1000000-0000-4000-8000-000000000006"), new Guid("b1000000-0000-4000-8000-000000000002") },
                    { new Guid("a1000000-0000-4000-8000-000000000003"), new Guid("b1000000-0000-4000-8000-000000000003") },
                    { new Guid("a1000000-0000-4000-8000-000000000007"), new Guid("b1000000-0000-4000-8000-000000000003") },
                    { new Guid("a1000000-0000-4000-8000-000000000008"), new Guid("b1000000-0000-4000-8000-000000000003") },
                    { new Guid("a1000000-0000-4000-8000-000000000001"), new Guid("b1000000-0000-4000-8000-000000000004") },
                    { new Guid("a1000000-0000-4000-8000-000000000002"), new Guid("b1000000-0000-4000-8000-000000000004") },
                    { new Guid("a1000000-0000-4000-8000-000000000003"), new Guid("b1000000-0000-4000-8000-000000000004") },
                    { new Guid("a1000000-0000-4000-8000-000000000004"), new Guid("b1000000-0000-4000-8000-000000000004") },
                    { new Guid("a1000000-0000-4000-8000-000000000005"), new Guid("b1000000-0000-4000-8000-000000000004") }
                });

            migrationBuilder.CreateIndex(
                name: "IX_StaffServices_ServiceId",
                table: "StaffServices",
                column: "ServiceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StaffServices");

            migrationBuilder.DropTable(
                name: "Services");

            migrationBuilder.DropTable(
                name: "Staff");
        }
    }
}
