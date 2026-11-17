using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BanCuoiGVHD : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SoNgayNopBanCuoi",
                table: "RuleSet",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "GVHDDongYBanCuoi",
                table: "PhienBanQuyen",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "NgayGVHDBanCuoi",
                table: "PhienBanQuyen",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NhanXetGVHDBanCuoi",
                table: "PhienBanQuyen",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "RuleSet",
                keyColumn: "Id",
                keyValue: 1L,
                column: "SoNgayNopBanCuoi",
                value: 14);

            migrationBuilder.UpdateData(
                table: "RuleSet",
                keyColumn: "Id",
                keyValue: 2L,
                column: "SoNgayNopBanCuoi",
                value: 14);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SoNgayNopBanCuoi",
                table: "RuleSet");

            migrationBuilder.DropColumn(
                name: "GVHDDongYBanCuoi",
                table: "PhienBanQuyen");

            migrationBuilder.DropColumn(
                name: "NgayGVHDBanCuoi",
                table: "PhienBanQuyen");

            migrationBuilder.DropColumn(
                name: "NhanXetGVHDBanCuoi",
                table: "PhienBanQuyen");
        }
    }
}
