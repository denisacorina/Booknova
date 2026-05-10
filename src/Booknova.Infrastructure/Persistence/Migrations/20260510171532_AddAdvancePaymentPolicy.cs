using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Booknova.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAdvancePaymentPolicy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "AdvancePaymentAmount",
                table: "Salons",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresAdvancePayment",
                table: "Salons",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "AdvancePaymentAmount",
                table: "Employees",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresAdvancePaymentOverride",
                table: "Employees",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "AdvancePaymentAmount",
                table: "Bookings",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "AdvancePaymentRequired",
                table: "Bookings",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AdvancePaymentAmount",
                table: "Salons");

            migrationBuilder.DropColumn(
                name: "RequiresAdvancePayment",
                table: "Salons");

            migrationBuilder.DropColumn(
                name: "AdvancePaymentAmount",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "RequiresAdvancePaymentOverride",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "AdvancePaymentAmount",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "AdvancePaymentRequired",
                table: "Bookings");
        }
    }
}
