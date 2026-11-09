using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GpaChinhThuc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CanhBaoGpa",
                table: "XetDieuKien",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "GpaChinhThuc",
                table: "XetDieuKien",
                type: "decimal(3,2)",
                precision: 3,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "GpaTinhLai",
                table: "XetDieuKien",
                type: "decimal(3,2)",
                precision: 3,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "GpaChinhThuc",
                table: "ThongTinTienDoSV",
                type: "decimal(3,2)",
                precision: 3,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CachLayDiemHocLai",
                table: "RuleSet",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "SoVongSuaGap",
                table: "RuleSet",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.UpdateData(
                table: "RuleSet",
                keyColumn: "Id",
                keyValue: 1L,
                columns: new[] { "CachLayDiemHocLai", "SoVongSuaGap" },
                values: new object[] { "LanGanNhat", 1 });

            migrationBuilder.UpdateData(
                table: "RuleSet",
                keyColumn: "Id",
                keyValue: 2L,
                columns: new[] { "CachLayDiemHocLai", "SoVongSuaGap" },
                values: new object[] { "LanGanNhat", 1 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CanhBaoGpa",
                table: "XetDieuKien");

            migrationBuilder.DropColumn(
                name: "GpaChinhThuc",
                table: "XetDieuKien");

            migrationBuilder.DropColumn(
                name: "GpaTinhLai",
                table: "XetDieuKien");

            migrationBuilder.DropColumn(
                name: "GpaChinhThuc",
                table: "ThongTinTienDoSV");

            migrationBuilder.DropColumn(
                name: "CachLayDiemHocLai",
                table: "RuleSet");

            migrationBuilder.DropColumn(
                name: "SoVongSuaGap",
                table: "RuleSet");
        }
    }
}
