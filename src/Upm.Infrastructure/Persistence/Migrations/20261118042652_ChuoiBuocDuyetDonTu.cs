using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ChuoiBuocDuyetDonTu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CauHinhLuongDon_LoaiDon",
                table: "CauHinhLuongDon");

            migrationBuilder.AddColumn<int>(
                name: "BuocHienTai",
                table: "DonTu",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "BuocSo",
                table: "CauHinhLuongDon",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "PhamVi",
                table: "CauHinhLuongDon",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "CoSo");

            migrationBuilder.UpdateData(
                table: "CauHinhLuongDon",
                keyColumn: "Id",
                keyValue: 1L,
                columns: new[] { "BuocSo", "PhamVi" },
                values: new object[] { 1, "CoSo" });

            migrationBuilder.CreateIndex(
                name: "IX_CauHinhLuongDon_LoaiDon_BuocSo",
                table: "CauHinhLuongDon",
                columns: new[] { "LoaiDon", "BuocSo" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CauHinhLuongDon_LoaiDon_BuocSo",
                table: "CauHinhLuongDon");

            migrationBuilder.DropColumn(
                name: "BuocHienTai",
                table: "DonTu");

            migrationBuilder.DropColumn(
                name: "BuocSo",
                table: "CauHinhLuongDon");

            migrationBuilder.DropColumn(
                name: "PhamVi",
                table: "CauHinhLuongDon");

            migrationBuilder.CreateIndex(
                name: "IX_CauHinhLuongDon_LoaiDon",
                table: "CauHinhLuongDon",
                column: "LoaiDon",
                unique: true);
        }
    }
}
