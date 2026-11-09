using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TepDinhKemForeignKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_QuyetDinh_FileScanId",
                table: "QuyetDinh",
                column: "FileScanId");

            migrationBuilder.CreateIndex(
                name: "IX_PhieuGiaoNhiemVu_FileId",
                table: "PhieuGiaoNhiemVu",
                column: "FileId");

            migrationBuilder.CreateIndex(
                name: "IX_PhienBanQuyen_FileId",
                table: "PhienBanQuyen",
                column: "FileId");

            migrationBuilder.CreateIndex(
                name: "IX_KetQuaKiemTraDaoVan_FileBaoCaoId",
                table: "KetQuaKiemTraDaoVan",
                column: "FileBaoCaoId");

            migrationBuilder.CreateIndex(
                name: "IX_DonTu_FileMinhChungId",
                table: "DonTu",
                column: "FileMinhChungId");

            migrationBuilder.CreateIndex(
                name: "IX_BienBan_FileId",
                table: "BienBan",
                column: "FileId");

            migrationBuilder.CreateIndex(
                name: "IX_BaoCaoTienDo_FileId",
                table: "BaoCaoTienDo",
                column: "FileId");

            migrationBuilder.AddForeignKey(
                name: "FK_BaoCaoTienDo_TepDinhKem_FileId",
                table: "BaoCaoTienDo",
                column: "FileId",
                principalTable: "TepDinhKem",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BienBan_TepDinhKem_FileId",
                table: "BienBan",
                column: "FileId",
                principalTable: "TepDinhKem",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DonTu_TepDinhKem_FileMinhChungId",
                table: "DonTu",
                column: "FileMinhChungId",
                principalTable: "TepDinhKem",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_KetQuaKiemTraDaoVan_TepDinhKem_FileBaoCaoId",
                table: "KetQuaKiemTraDaoVan",
                column: "FileBaoCaoId",
                principalTable: "TepDinhKem",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PhienBanQuyen_TepDinhKem_FileId",
                table: "PhienBanQuyen",
                column: "FileId",
                principalTable: "TepDinhKem",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PhieuGiaoNhiemVu_TepDinhKem_FileId",
                table: "PhieuGiaoNhiemVu",
                column: "FileId",
                principalTable: "TepDinhKem",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_QuyetDinh_TepDinhKem_FileScanId",
                table: "QuyetDinh",
                column: "FileScanId",
                principalTable: "TepDinhKem",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BaoCaoTienDo_TepDinhKem_FileId",
                table: "BaoCaoTienDo");

            migrationBuilder.DropForeignKey(
                name: "FK_BienBan_TepDinhKem_FileId",
                table: "BienBan");

            migrationBuilder.DropForeignKey(
                name: "FK_DonTu_TepDinhKem_FileMinhChungId",
                table: "DonTu");

            migrationBuilder.DropForeignKey(
                name: "FK_KetQuaKiemTraDaoVan_TepDinhKem_FileBaoCaoId",
                table: "KetQuaKiemTraDaoVan");

            migrationBuilder.DropForeignKey(
                name: "FK_PhienBanQuyen_TepDinhKem_FileId",
                table: "PhienBanQuyen");

            migrationBuilder.DropForeignKey(
                name: "FK_PhieuGiaoNhiemVu_TepDinhKem_FileId",
                table: "PhieuGiaoNhiemVu");

            migrationBuilder.DropForeignKey(
                name: "FK_QuyetDinh_TepDinhKem_FileScanId",
                table: "QuyetDinh");

            migrationBuilder.DropIndex(
                name: "IX_QuyetDinh_FileScanId",
                table: "QuyetDinh");

            migrationBuilder.DropIndex(
                name: "IX_PhieuGiaoNhiemVu_FileId",
                table: "PhieuGiaoNhiemVu");

            migrationBuilder.DropIndex(
                name: "IX_PhienBanQuyen_FileId",
                table: "PhienBanQuyen");

            migrationBuilder.DropIndex(
                name: "IX_KetQuaKiemTraDaoVan_FileBaoCaoId",
                table: "KetQuaKiemTraDaoVan");

            migrationBuilder.DropIndex(
                name: "IX_DonTu_FileMinhChungId",
                table: "DonTu");

            migrationBuilder.DropIndex(
                name: "IX_BienBan_FileId",
                table: "BienBan");

            migrationBuilder.DropIndex(
                name: "IX_BaoCaoTienDo_FileId",
                table: "BaoCaoTienDo");
        }
    }
}
