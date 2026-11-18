using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DangNhapSaiSqlServer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DangNhapSai",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Khoa = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SoLan = table.Column<int>(type: "int", nullable: false),
                    HetHanLuc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DangNhapSai", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DangNhapSai_HetHanLuc",
                table: "DangNhapSai",
                column: "HetHanLuc");

            migrationBuilder.CreateIndex(
                name: "IX_DangNhapSai_Khoa",
                table: "DangNhapSai",
                column: "Khoa",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DangNhapSai");
        }
    }
}
