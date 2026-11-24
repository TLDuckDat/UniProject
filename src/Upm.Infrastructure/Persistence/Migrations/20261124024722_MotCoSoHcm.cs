using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MotCoSoHcm : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Bỏ phân chia HN/HCM (24/11/2026): chỉ còn cơ sở HCM. CSDL mới: xóa dòng HN. CSDL đang chạy còn dữ liệu tham chiếu HN
            // (khoa, SV, đợt…): KHÔNG xóa dây chuyền – chỉ ngừng hoạt động (ConHoatDong = 0), người dùng không còn thấy/chọn được.
            migrationBuilder.Sql("""
                BEGIN TRY
                    DELETE FROM [CoSo] WHERE [Id] = 1;
                END TRY
                BEGIN CATCH
                    UPDATE [CoSo] SET [ConHoatDong] = 0 WHERE [Id] = 1;
                END CATCH
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [CoSo] WHERE [Id] = 1)
                    UPDATE [CoSo] SET [ConHoatDong] = 1 WHERE [Id] = 1;
                ELSE
                BEGIN
                    SET IDENTITY_INSERT [CoSo] ON;
                    INSERT INTO [CoSo] ([Id], [ConHoatDong], [MaCoSo], [NgayTao], [TenCoSo])
                    VALUES (1, 1, N'HN', '2026-01-01T00:00:00', N'Trường ĐH Giao thông Vận tải (UTC) – Hà Nội');
                    SET IDENTITY_INSERT [CoSo] OFF;
                END
                """);
        }
    }
}
