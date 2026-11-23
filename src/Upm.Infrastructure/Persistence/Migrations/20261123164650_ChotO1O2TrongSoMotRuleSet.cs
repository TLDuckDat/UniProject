using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Upm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ChotO1O2TrongSoMotRuleSet : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "RuleSetKhoaHoc",
                keyColumn: "Id",
                keyValue: 2L);

            migrationBuilder.DeleteData(
                table: "RuleSetKhoaHoc",
                keyColumn: "Id",
                keyValue: 3L);

            migrationBuilder.DropColumn(
                name: "TrongSoHD",
                table: "ThamSoBoMon");

            migrationBuilder.DropColumn(
                name: "TrongSoQT",
                table: "ThamSoBoMon");

            migrationBuilder.DropColumn(
                name: "CanXacNhan",
                table: "RuleSetKhoaHoc");

            migrationBuilder.AddColumn<bool>(
                name: "DaVoHieu",
                table: "RuleSet",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.UpdateData(
                table: "RuleSet",
                keyColumn: "Id",
                keyValue: 1L,
                columns: new[] { "DaVoHieu", "TrongSoQT" },
                values: new object[] { false, 0.40m });

            migrationBuilder.UpdateData(
                table: "RuleSet",
                keyColumn: "Id",
                keyValue: 2L,
                columns: new[] { "DaVoHieu", "TrongSoQT" },
                values: new object[] { true, 0.40m });

            migrationBuilder.UpdateData(
                table: "RuleSetKhoaHoc",
                keyColumn: "Id",
                keyValue: 1L,
                column: "KhoaHocDen",
                value: null);

            // O2: CSDL đã chạy có thể đã đổi ánh xạ khóa qua API (dòng Id 1 bị thay bằng Id khác) – đưa về đúng
            // MỘT dòng: mọi khóa (K1 trở đi) áp UTC-2021 (Id 1). Snapshot đã lưu (XetDieuKien, DiemDATN) giữ nguyên.
            // O1: cột trọng số của ThamSoBoMon đã bị xóa ở trên (dọn dữ liệu ghi đè cũ).
            migrationBuilder.Sql("""
                DELETE FROM [RuleSetKhoaHoc] WHERE [Id] <> 1;
                IF EXISTS (SELECT 1 FROM [RuleSetKhoaHoc] WHERE [Id] = 1)
                    UPDATE [RuleSetKhoaHoc] SET [RuleSetId] = 1, [KhoaHocTu] = 1, [KhoaHocDen] = NULL WHERE [Id] = 1;
                ELSE
                BEGIN
                    SET IDENTITY_INSERT [RuleSetKhoaHoc] ON;
                    INSERT INTO [RuleSetKhoaHoc] ([Id], [RuleSetId], [KhoaHocTu], [KhoaHocDen], [NgayTao])
                    VALUES (1, 1, 1, NULL, '2026-01-01T00:00:00');
                    SET IDENTITY_INSERT [RuleSetKhoaHoc] OFF;
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DaVoHieu",
                table: "RuleSet");

            migrationBuilder.AddColumn<decimal>(
                name: "TrongSoHD",
                table: "ThamSoBoMon",
                type: "decimal(3,2)",
                precision: 3,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TrongSoQT",
                table: "ThamSoBoMon",
                type: "decimal(3,2)",
                precision: 3,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "CanXacNhan",
                table: "RuleSetKhoaHoc",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.UpdateData(
                table: "RuleSet",
                keyColumn: "Id",
                keyValue: 1L,
                column: "TrongSoQT",
                value: 0.30m);

            migrationBuilder.UpdateData(
                table: "RuleSet",
                keyColumn: "Id",
                keyValue: 2L,
                column: "TrongSoQT",
                value: 0.30m);

            migrationBuilder.UpdateData(
                table: "RuleSetKhoaHoc",
                keyColumn: "Id",
                keyValue: 1L,
                columns: new[] { "CanXacNhan", "KhoaHocDen" },
                values: new object[] { false, 65 });

            migrationBuilder.InsertData(
                table: "RuleSetKhoaHoc",
                columns: new[] { "Id", "CanXacNhan", "KhoaHocDen", "KhoaHocTu", "NgaySua", "NgayTao", "NguoiSuaId", "NguoiTaoId", "RuleSetId" },
                values: new object[,]
                {
                    { 2L, true, 66, 66, null, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, 1L },
                    { 3L, false, null, 67, null, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, 2L }
                });
        }
    }
}
