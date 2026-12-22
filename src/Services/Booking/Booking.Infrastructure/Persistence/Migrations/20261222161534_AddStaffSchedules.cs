using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Booking.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStaffSchedules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TimeOff",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StaffId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TimeOff", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WorkingHours",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StaffId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DayOfWeek = table.Column<int>(type: "int", nullable: false),
                    StartLocal = table.Column<TimeOnly>(type: "time(0)", nullable: false),
                    EndLocal = table.Column<TimeOnly>(type: "time(0)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkingHours", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "WorkingHours",
                columns: new[] { "Id", "DayOfWeek", "EndLocal", "StaffId", "StartLocal" },
                values: new object[,]
                {
                    { new Guid("c1000000-0000-4000-8000-000000000001"), 1, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000001"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000002"), 2, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000001"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000003"), 3, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000001"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000004"), 4, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000001"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000005"), 5, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000001"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000006"), 6, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000001"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000007"), 0, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000002"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000008"), 2, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000002"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000009"), 3, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000002"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000010"), 4, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000002"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000011"), 5, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000002"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000012"), 6, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000002"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000013"), 0, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000003"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000014"), 1, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000003"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000015"), 3, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000003"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000016"), 4, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000003"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000017"), 5, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000003"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000018"), 6, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000003"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000019"), 0, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000004"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000020"), 1, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000004"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000021"), 2, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000004"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000022"), 4, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000004"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000023"), 5, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000004"), new TimeOnly(10, 0, 0) },
                    { new Guid("c1000000-0000-4000-8000-000000000024"), 6, new TimeOnly(19, 0, 0), new Guid("b1000000-0000-4000-8000-000000000004"), new TimeOnly(10, 0, 0) }
                });

            migrationBuilder.CreateIndex(
                name: "IX_TimeOff_StaffId_StartUtc",
                table: "TimeOff",
                columns: new[] { "StaffId", "StartUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkingHours_StaffId_DayOfWeek",
                table: "WorkingHours",
                columns: new[] { "StaffId", "DayOfWeek" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TimeOff");

            migrationBuilder.DropTable(
                name: "WorkingHours");
        }
    }
}
