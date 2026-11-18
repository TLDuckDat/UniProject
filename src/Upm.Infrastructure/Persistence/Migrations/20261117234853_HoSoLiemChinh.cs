using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class HoSoLiemChinh : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HoSoLiemChinh",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SVTrongDotId = table.Column<long>(type: "bigint", nullable: false),
                    KetQuaKiemTraDaoVanId = table.Column<long>(type: "bigint", nullable: true),
                    TrangThai = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    HauKiemSauTotNghiep = table.Column<bool>(type: "bit", nullable: false),
                    NgayMo = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LyDoMo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    GhiNhan = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CoViPham = table.Column<bool>(type: "bit", nullable: true),
                    KetLuan = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NgayKetLuan = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NguoiKetLuanId = table.Column<long>(type: "bigint", nullable: true),
                    FileDinhKemId = table.Column<long>(type: "bigint", nullable: true),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    NguoiTaoId = table.Column<long>(type: "bigint", nullable: true),
                    NgaySua = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NguoiSuaId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HoSoLiemChinh", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HoSoLiemChinh_KetQuaKiemTraDaoVan_KetQuaKiemTraDaoVanId",
                        column: x => x.KetQuaKiemTraDaoVanId,
                        principalTable: "KetQuaKiemTraDaoVan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HoSoLiemChinh_SVTrongDot_SVTrongDotId",
                        column: x => x.SVTrongDotId,
                        principalTable: "SVTrongDot",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HoSoLiemChinh_TaiKhoan_NguoiKetLuanId",
                        column: x => x.NguoiKetLuanId,
                        principalTable: "TaiKhoan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HoSoLiemChinh_TaiKhoan_NguoiSuaId",
                        column: x => x.NguoiSuaId,
                        principalTable: "TaiKhoan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HoSoLiemChinh_TaiKhoan_NguoiTaoId",
                        column: x => x.NguoiTaoId,
                        principalTable: "TaiKhoan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HoSoLiemChinh_KetQuaKiemTraDaoVanId",
                table: "HoSoLiemChinh",
                column: "KetQuaKiemTraDaoVanId");

            migrationBuilder.CreateIndex(
                name: "IX_HoSoLiemChinh_NguoiKetLuanId",
                table: "HoSoLiemChinh",
                column: "NguoiKetLuanId");

            migrationBuilder.CreateIndex(
                name: "IX_HoSoLiemChinh_NguoiSuaId",
                table: "HoSoLiemChinh",
                column: "NguoiSuaId");

            migrationBuilder.CreateIndex(
                name: "IX_HoSoLiemChinh_NguoiTaoId",
                table: "HoSoLiemChinh",
                column: "NguoiTaoId");

            migrationBuilder.CreateIndex(
                name: "IX_HoSoLiemChinh_SVTrongDotId_TrangThai",
                table: "HoSoLiemChinh",
                columns: new[] { "SVTrongDotId", "TrangThai" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HoSoLiemChinh");
        }
    }
}
