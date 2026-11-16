using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CaBaoVe : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CaBaoVe",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DotId = table.Column<long>(type: "bigint", nullable: false),
                    Ca = table.Column<byte>(type: "tinyint", nullable: false),
                    GioBatDau = table.Column<TimeOnly>(type: "time(0)", nullable: false),
                    GioKetThuc = table.Column<TimeOnly>(type: "time(0)", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    NguoiTaoId = table.Column<long>(type: "bigint", nullable: true),
                    NgaySua = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NguoiSuaId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CaBaoVe", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CaBaoVe_DotDATN_DotId",
                        column: x => x.DotId,
                        principalTable: "DotDATN",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CaBaoVe_TaiKhoan_NguoiSuaId",
                        column: x => x.NguoiSuaId,
                        principalTable: "TaiKhoan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CaBaoVe_TaiKhoan_NguoiTaoId",
                        column: x => x.NguoiTaoId,
                        principalTable: "TaiKhoan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CaBaoVe_DotId_Ca",
                table: "CaBaoVe",
                columns: new[] { "DotId", "Ca" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CaBaoVe_NguoiSuaId",
                table: "CaBaoVe",
                column: "NguoiSuaId");

            migrationBuilder.CreateIndex(
                name: "IX_CaBaoVe_NguoiTaoId",
                table: "CaBaoVe",
                column: "NguoiTaoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CaBaoVe");
        }
    }
}
