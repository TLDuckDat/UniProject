using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PhienBanFileDinhKem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "FileDinhKemId",
                table: "PhienBanQuyen",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PhienBanQuyen_FileDinhKemId",
                table: "PhienBanQuyen",
                column: "FileDinhKemId");

            migrationBuilder.AddForeignKey(
                name: "FK_PhienBanQuyen_TepDinhKem_FileDinhKemId",
                table: "PhienBanQuyen",
                column: "FileDinhKemId",
                principalTable: "TepDinhKem",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PhienBanQuyen_TepDinhKem_FileDinhKemId",
                table: "PhienBanQuyen");

            migrationBuilder.DropIndex(
                name: "IX_PhienBanQuyen_FileDinhKemId",
                table: "PhienBanQuyen");

            migrationBuilder.DropColumn(
                name: "FileDinhKemId",
                table: "PhienBanQuyen");
        }
    }
}
