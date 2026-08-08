using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Booknova.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SyncWhiteLabelLocalizationModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DefaultCountryCode",
                table: "WhiteLabelSettings",
                type: "character varying(8)",
                maxLength: 8,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "DefaultCurrencyCode",
                table: "WhiteLabelSettings",
                type: "character varying(8)",
                maxLength: 8,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SupportedLanguagesCsv",
                table: "WhiteLabelSettings",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DefaultCountryCode",
                table: "WhiteLabelSettings");

            migrationBuilder.DropColumn(
                name: "DefaultCurrencyCode",
                table: "WhiteLabelSettings");

            migrationBuilder.DropColumn(
                name: "SupportedLanguagesCsv",
                table: "WhiteLabelSettings");
        }
    }
}
