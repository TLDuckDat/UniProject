using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class KhungDonTuTongQuat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "HanXuLy",
                table: "DonTu",
                type: "date",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CauHinhLuongDon",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LoaiDon = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    VaiTroDuyet = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SoNgayXuLy = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CauHinhLuongDon", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "CauHinhLuongDon",
                columns: new[] { "Id", "LoaiDon", "SoNgayXuLy", "VaiTroDuyet" },
                values: new object[] { 1L, "TamDung", 7, "PhongDaoTao" });

            migrationBuilder.CreateIndex(
                name: "IX_CauHinhLuongDon_LoaiDon",
                table: "CauHinhLuongDon",
                column: "LoaiDon",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CauHinhLuongDon");

            migrationBuilder.DropColumn(
                name: "HanXuLy",
                table: "DonTu");
        }
    }
}
