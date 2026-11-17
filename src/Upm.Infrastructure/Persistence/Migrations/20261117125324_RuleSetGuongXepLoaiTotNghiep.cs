using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RuleSetGuongXepLoaiTotNghiep : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "NguongXepLoaiGioi",
                table: "RuleSet",
                type: "decimal(3,2)",
                precision: 3,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "NguongXepLoaiKha",
                table: "RuleSet",
                type: "decimal(3,2)",
                precision: 3,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "NguongXepLoaiXuatSac",
                table: "RuleSet",
                type: "decimal(3,2)",
                precision: 3,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.UpdateData(
                table: "RuleSet",
                keyColumn: "Id",
                keyValue: 1L,
                columns: new[] { "NguongXepLoaiGioi", "NguongXepLoaiKha", "NguongXepLoaiXuatSac" },
                values: new object[] { 3.20m, 2.50m, 3.60m });

            migrationBuilder.UpdateData(
                table: "RuleSet",
                keyColumn: "Id",
                keyValue: 2L,
                columns: new[] { "NguongXepLoaiGioi", "NguongXepLoaiKha", "NguongXepLoaiXuatSac" },
                values: new object[] { 3.20m, 2.50m, 3.60m });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NguongXepLoaiGioi",
                table: "RuleSet");

            migrationBuilder.DropColumn(
                name: "NguongXepLoaiKha",
                table: "RuleSet");

            migrationBuilder.DropColumn(
                name: "NguongXepLoaiXuatSac",
                table: "RuleSet");
        }
    }
}
