using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LuotDayXetTotNghiep : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LuotDayXet",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DotId = table.Column<long>(type: "bigint", nullable: false),
                    ThoiDiem = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NguoiDayId = table.Column<long>(type: "bigint", nullable: false),
                    SoSinhVien = table.Column<int>(type: "int", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    NguoiTaoId = table.Column<long>(type: "bigint", nullable: true),
                    NgaySua = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NguoiSuaId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LuotDayXet", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LuotDayXet_DotDATN_DotId",
                        column: x => x.DotId,
                        principalTable: "DotDATN",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LuotDayXet_TaiKhoan_NguoiDayId",
                        column: x => x.NguoiDayId,
                        principalTable: "TaiKhoan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LuotDayXet_TaiKhoan_NguoiSuaId",
                        column: x => x.NguoiSuaId,
                        principalTable: "TaiKhoan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LuotDayXet_TaiKhoan_NguoiTaoId",
                        column: x => x.NguoiTaoId,
                        principalTable: "TaiKhoan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LuotDayXetSV",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LuotDayXetId = table.Column<long>(type: "bigint", nullable: false),
                    SVTrongDotId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LuotDayXetSV", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LuotDayXetSV_LuotDayXet_LuotDayXetId",
                        column: x => x.LuotDayXetId,
                        principalTable: "LuotDayXet",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LuotDayXetSV_SVTrongDot_SVTrongDotId",
                        column: x => x.SVTrongDotId,
                        principalTable: "SVTrongDot",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LuotDayXet_DotId_ThoiDiem",
                table: "LuotDayXet",
                columns: new[] { "DotId", "ThoiDiem" });

            migrationBuilder.CreateIndex(
                name: "IX_LuotDayXet_NguoiDayId",
                table: "LuotDayXet",
                column: "NguoiDayId");

            migrationBuilder.CreateIndex(
                name: "IX_LuotDayXet_NguoiSuaId",
                table: "LuotDayXet",
                column: "NguoiSuaId");

            migrationBuilder.CreateIndex(
                name: "IX_LuotDayXet_NguoiTaoId",
                table: "LuotDayXet",
                column: "NguoiTaoId");

            migrationBuilder.CreateIndex(
                name: "IX_LuotDayXetSV_LuotDayXetId",
                table: "LuotDayXetSV",
                column: "LuotDayXetId");

            migrationBuilder.CreateIndex(
                name: "IX_LuotDayXetSV_SVTrongDotId",
                table: "LuotDayXetSV",
                column: "SVTrongDotId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LuotDayXetSV");

            migrationBuilder.DropTable(
                name: "LuotDayXet");
        }
    }
}
