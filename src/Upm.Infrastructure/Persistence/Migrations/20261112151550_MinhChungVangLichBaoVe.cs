using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MinhChungVangLichBaoVe : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LyDoVang",
                table: "LichBaoVe",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "MinhChungVangFileId",
                table: "LichBaoVe",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "NgayNopMinhChung",
                table: "LichBaoVe",
                type: "date",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_LichBaoVe_MinhChungVangFileId",
                table: "LichBaoVe",
                column: "MinhChungVangFileId");

            migrationBuilder.AddForeignKey(
                name: "FK_LichBaoVe_TepDinhKem_MinhChungVangFileId",
                table: "LichBaoVe",
                column: "MinhChungVangFileId",
                principalTable: "TepDinhKem",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Chuyển dữ liệu dev cũ: E06 trước đây ghi "Vắng có lý do: {LyDo} (minh chứng #{id})" vào GhiChu.
            // (1) Gắn MinhChungVangFileId khi id đó tồn tại trong TepDinhKem (FK không cho id mồ côi).
            migrationBuilder.Sql(@"
UPDATE l SET l.MinhChungVangFileId = t.Id
FROM LichBaoVe l
INNER JOIN (
    SELECT Id, CHARINDEX(N'(minh chứng #', GhiChu) AS Pos
    FROM LichBaoVe
    WHERE TrangThai = 'VangCoLyDo'
      AND CHARINDEX(N'(minh chứng #', GhiChu) > 0
      AND CHARINDEX(N')', GhiChu, CHARINDEX(N'(minh chứng #', GhiChu)) > 0) p ON p.Id = l.Id
INNER JOIN TepDinhKem t ON t.Id = TRY_CAST(SUBSTRING(l.GhiChu, p.Pos + 13, CHARINDEX(N')', l.GhiChu, p.Pos) - p.Pos - 13) AS bigint);");

            // (2) Lý do vắng sang LyDoVang; xóa phần ghi chú cũ khỏi GhiChu.
            migrationBuilder.Sql(@"
UPDATE LichBaoVe
SET LyDoVang = LEFT(SUBSTRING(GhiChu, 16, CHARINDEX(N'(minh chứng #', GhiChu) - 17), 500),
    GhiChu = NULL
WHERE TrangThai = 'VangCoLyDo'
  AND LEFT(GhiChu, 15) = N'Vắng có lý do: '
  AND CHARINDEX(N'(minh chứng #', GhiChu) > 17;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LichBaoVe_TepDinhKem_MinhChungVangFileId",
                table: "LichBaoVe");

            migrationBuilder.DropIndex(
                name: "IX_LichBaoVe_MinhChungVangFileId",
                table: "LichBaoVe");

            migrationBuilder.DropColumn(
                name: "LyDoVang",
                table: "LichBaoVe");

            migrationBuilder.DropColumn(
                name: "MinhChungVangFileId",
                table: "LichBaoVe");

            migrationBuilder.DropColumn(
                name: "NgayNopMinhChung",
                table: "LichBaoVe");
        }
    }
}
