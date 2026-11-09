using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EmailChoRetry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LoiCuoi",
                table: "LichNhacViec",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SoLanThu",
                table: "LichNhacViec",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "EmailCho",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LichNhacViecId = table.Column<long>(type: "bigint", nullable: false),
                    DiaChi = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TieuDe = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    NoiDung = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    DaGui = table.Column<bool>(type: "bit", nullable: false),
                    SoLanThu = table.Column<int>(type: "int", nullable: false),
                    LoiCuoi = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    GuiLuc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    NguoiTaoId = table.Column<long>(type: "bigint", nullable: true),
                    NgaySua = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NguoiSuaId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailCho", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmailCho_LichNhacViec_LichNhacViecId",
                        column: x => x.LichNhacViecId,
                        principalTable: "LichNhacViec",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmailCho_TaiKhoan_NguoiSuaId",
                        column: x => x.NguoiSuaId,
                        principalTable: "TaiKhoan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmailCho_TaiKhoan_NguoiTaoId",
                        column: x => x.NguoiTaoId,
                        principalTable: "TaiKhoan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmailCho_LichNhacViecId_DaGui",
                table: "EmailCho",
                columns: new[] { "LichNhacViecId", "DaGui" });

            migrationBuilder.CreateIndex(
                name: "IX_EmailCho_NguoiSuaId",
                table: "EmailCho",
                column: "NguoiSuaId");

            migrationBuilder.CreateIndex(
                name: "IX_EmailCho_NguoiTaoId",
                table: "EmailCho",
                column: "NguoiTaoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmailCho");

            migrationBuilder.DropColumn(
                name: "LoiCuoi",
                table: "LichNhacViec");

            migrationBuilder.DropColumn(
                name: "SoLanThu",
                table: "LichNhacViec");
        }
    }
}
