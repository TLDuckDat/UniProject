using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ChungChiThongTinTienDoSV : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ChungChiGDQP",
                table: "ThongTinTienDoSV",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ChungChiGDTC",
                table: "ThongTinTienDoSV",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ChungChiNgoaiNgu",
                table: "ThongTinTienDoSV",
                type: "bit",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ChungChiGDQP",
                table: "ThongTinTienDoSV");

            migrationBuilder.DropColumn(
                name: "ChungChiGDTC",
                table: "ThongTinTienDoSV");

            migrationBuilder.DropColumn(
                name: "ChungChiNgoaiNgu",
                table: "ThongTinTienDoSV");
        }
    }
}
