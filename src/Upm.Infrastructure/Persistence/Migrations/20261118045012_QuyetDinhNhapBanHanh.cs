using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class QuyetDinhNhapBanHanh : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "QuyetDinhGocId",
                table: "QuyetDinh",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TrangThai",
                table: "QuyetDinh",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "BanHanh");

            migrationBuilder.CreateIndex(
                name: "IX_QuyetDinh_QuyetDinhGocId",
                table: "QuyetDinh",
                column: "QuyetDinhGocId");

            migrationBuilder.AddForeignKey(
                name: "FK_QuyetDinh_QuyetDinh_QuyetDinhGocId",
                table: "QuyetDinh",
                column: "QuyetDinhGocId",
                principalTable: "QuyetDinh",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_QuyetDinh_QuyetDinh_QuyetDinhGocId",
                table: "QuyetDinh");

            migrationBuilder.DropIndex(
                name: "IX_QuyetDinh_QuyetDinhGocId",
                table: "QuyetDinh");

            migrationBuilder.DropColumn(
                name: "QuyetDinhGocId",
                table: "QuyetDinh");

            migrationBuilder.DropColumn(
                name: "TrangThai",
                table: "QuyetDinh");
        }
    }
}
