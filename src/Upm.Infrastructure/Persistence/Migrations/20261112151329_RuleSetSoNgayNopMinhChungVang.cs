using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RuleSetSoNgayNopMinhChungVang : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SoNgayNopMinhChungVang",
                table: "RuleSet",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.UpdateData(
                table: "RuleSet",
                keyColumn: "Id",
                keyValue: 1L,
                column: "SoNgayNopMinhChungVang",
                value: 5);

            migrationBuilder.UpdateData(
                table: "RuleSet",
                keyColumn: "Id",
                keyValue: 2L,
                column: "SoNgayNopMinhChungVang",
                value: 5);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SoNgayNopMinhChungVang",
                table: "RuleSet");
        }
    }
}
