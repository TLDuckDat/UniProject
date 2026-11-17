using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CauHinhLuongDonAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "NgaySua",
                table: "CauHinhLuongDon",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "NgayTao",
                table: "CauHinhLuongDon",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AddColumn<long>(
                name: "NguoiSuaId",
                table: "CauHinhLuongDon",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "NguoiTaoId",
                table: "CauHinhLuongDon",
                type: "bigint",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "CauHinhLuongDon",
                keyColumn: "Id",
                keyValue: 1L,
                columns: new[] { "NgaySua", "NgayTao", "NguoiSuaId", "NguoiTaoId" },
                values: new object[] { null, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null });

            migrationBuilder.CreateIndex(
                name: "IX_CauHinhLuongDon_NguoiSuaId",
                table: "CauHinhLuongDon",
                column: "NguoiSuaId");

            migrationBuilder.CreateIndex(
                name: "IX_CauHinhLuongDon_NguoiTaoId",
                table: "CauHinhLuongDon",
                column: "NguoiTaoId");

            migrationBuilder.AddForeignKey(
                name: "FK_CauHinhLuongDon_TaiKhoan_NguoiSuaId",
                table: "CauHinhLuongDon",
                column: "NguoiSuaId",
                principalTable: "TaiKhoan",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CauHinhLuongDon_TaiKhoan_NguoiTaoId",
                table: "CauHinhLuongDon",
                column: "NguoiTaoId",
                principalTable: "TaiKhoan",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CauHinhLuongDon_TaiKhoan_NguoiSuaId",
                table: "CauHinhLuongDon");

            migrationBuilder.DropForeignKey(
                name: "FK_CauHinhLuongDon_TaiKhoan_NguoiTaoId",
                table: "CauHinhLuongDon");

            migrationBuilder.DropIndex(
                name: "IX_CauHinhLuongDon_NguoiSuaId",
                table: "CauHinhLuongDon");

            migrationBuilder.DropIndex(
                name: "IX_CauHinhLuongDon_NguoiTaoId",
                table: "CauHinhLuongDon");

            migrationBuilder.DropColumn(
                name: "NgaySua",
                table: "CauHinhLuongDon");

            migrationBuilder.DropColumn(
                name: "NgayTao",
                table: "CauHinhLuongDon");

            migrationBuilder.DropColumn(
                name: "NguoiSuaId",
                table: "CauHinhLuongDon");

            migrationBuilder.DropColumn(
                name: "NguoiTaoId",
                table: "CauHinhLuongDon");
        }
    }
}
