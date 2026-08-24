using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Booknova.BookingService.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingAutomation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "client_projections",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "booking_automation_markers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_booking_automation_markers", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_booking_automation_markers_BookingId_Kind",
                table: "booking_automation_markers",
                columns: new[] { "BookingId", "Kind" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "booking_automation_markers");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "client_projections");
        }
    }
}
