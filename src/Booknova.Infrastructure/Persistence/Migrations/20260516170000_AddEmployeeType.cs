using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Booknova.Infrastructure.Persistence.Migrations
{
    public partial class AddEmployeeType : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EmployeeType",
                table: "Employees",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Employed");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EmployeeType",
                table: "Employees");
        }
    }
}

