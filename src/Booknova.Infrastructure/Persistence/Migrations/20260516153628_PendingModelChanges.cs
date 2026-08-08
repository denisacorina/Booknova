using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Booknova.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PendingModelChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EmployeeType",
                table: "Employees",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Employed");

            migrationBuilder.AddColumn<Guid>(
                name: "ClientPackageId",
                table: "Bookings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "Bookings",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "ClientPortal");

            migrationBuilder.CreateTable(
                name: "ClientPackages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientId = table.Column<Guid>(type: "uuid", nullable: false),
                    SalonId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TotalSessions = table.Column<int>(type: "integer", nullable: false),
                    ReservedSessions = table.Column<int>(type: "integer", nullable: false),
                    ConsumedSessions = table.Column<int>(type: "integer", nullable: false),
                    PurchasedAt = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidUntil = table.Column<DateOnly>(type: "date", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClientPackages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PackageFreezePeriods",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientPackageId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EndsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PackageFreezePeriods", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PackageFreezePeriods_ClientPackages_ClientPackageId",
                        column: x => x.ClientPackageId,
                        principalTable: "ClientPackages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PackageReservations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientPackageId = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false, defaultValue: "Reserved"),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FinalizedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PackageReservations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PackageReservations_ClientPackages_ClientPackageId",
                        column: x => x.ClientPackageId,
                        principalTable: "ClientPackages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_ClientPackageId_TenantId",
                table: "Bookings",
                columns: new[] { "ClientPackageId", "TenantId" });

            migrationBuilder.CreateIndex(
                name: "IX_ClientPackages_ClientId_TenantId",
                table: "ClientPackages",
                columns: new[] { "ClientId", "TenantId" });

            migrationBuilder.CreateIndex(
                name: "IX_ClientPackages_SalonId_TenantId",
                table: "ClientPackages",
                columns: new[] { "SalonId", "TenantId" });

            migrationBuilder.CreateIndex(
                name: "IX_PackageFreezePeriods_ClientPackageId_TenantId",
                table: "PackageFreezePeriods",
                columns: new[] { "ClientPackageId", "TenantId" });

            migrationBuilder.CreateIndex(
                name: "IX_PackageReservations_BookingId_ClientPackageId_TenantId",
                table: "PackageReservations",
                columns: new[] { "BookingId", "ClientPackageId", "TenantId" });

            migrationBuilder.CreateIndex(
                name: "IX_PackageReservations_ClientPackageId",
                table: "PackageReservations",
                column: "ClientPackageId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PackageFreezePeriods");

            migrationBuilder.DropTable(
                name: "PackageReservations");

            migrationBuilder.DropTable(
                name: "ClientPackages");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_ClientPackageId_TenantId",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "EmployeeType",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "ClientPackageId",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "Bookings");
        }
    }
}
