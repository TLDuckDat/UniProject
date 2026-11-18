using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Upm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CauHinhGiaHanXinDung : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "CauHinhLuongDon",
                columns: new[] { "Id", "BuocSo", "LoaiDon", "NgaySua", "NgayTao", "NguoiSuaId", "NguoiTaoId", "PhamVi", "SoNgayXuLy", "VaiTroDuyet" },
                values: new object[,]
                {
                    { 2L, 1, "GiaHan", null, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "HoSoGVHD", 7, "GVHD" },
                    { 3L, 1, "XinDung", null, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "BoMon", 7, "TruongBoMon" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "CauHinhLuongDon",
                keyColumn: "Id",
                keyValue: 2L);

            migrationBuilder.DeleteData(
                table: "CauHinhLuongDon",
                keyColumn: "Id",
                keyValue: 3L);
        }
    }
}
