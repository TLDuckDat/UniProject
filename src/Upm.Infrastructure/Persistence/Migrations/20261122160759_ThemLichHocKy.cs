using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ThemLichHocKy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LichHocKy",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CoSoId = table.Column<long>(type: "bigint", nullable: false),
                    NamHoc = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    HocKy = table.Column<byte>(type: "tinyint", nullable: false),
                    NgayBatDau = table.Column<DateOnly>(type: "date", nullable: false),
                    NgayKetThuc = table.Column<DateOnly>(type: "date", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    NguoiTaoId = table.Column<long>(type: "bigint", nullable: true),
                    NgaySua = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NguoiSuaId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LichHocKy", x => x.Id);
                    table.CheckConstraint("CK_LichHocKy_HocKy", "[HocKy] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_LichHocKy_Ngay", "[NgayBatDau] < [NgayKetThuc]");
                    table.ForeignKey(
                        name: "FK_LichHocKy_CoSo_CoSoId",
                        column: x => x.CoSoId,
                        principalTable: "CoSo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LichHocKy_TaiKhoan_NguoiSuaId",
                        column: x => x.NguoiSuaId,
                        principalTable: "TaiKhoan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LichHocKy_TaiKhoan_NguoiTaoId",
                        column: x => x.NguoiTaoId,
                        principalTable: "TaiKhoan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LichHocKy_CoSoId_NamHoc_HocKy",
                table: "LichHocKy",
                columns: new[] { "CoSoId", "NamHoc", "HocKy" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LichHocKy_NguoiSuaId",
                table: "LichHocKy",
                column: "NguoiSuaId");

            migrationBuilder.CreateIndex(
                name: "IX_LichHocKy_NguoiTaoId",
                table: "LichHocKy",
                column: "NguoiTaoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LichHocKy");
        }
    }
}
