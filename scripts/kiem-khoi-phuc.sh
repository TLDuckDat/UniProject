#!/usr/bin/env bash
# UPM · Diễn tập sao lưu – khôi phục (v1.0.1). Sao lưu CSDL nguồn (mặc định Upm) + tệp, khôi phục sang CSDL TẠM tên riêng
# và thư mục TẠM, so số bản ghi các bảng chính và số tệp, rồi XÓA bản tạm (kể cả khi lỗi). Không đụng CSDL/tệp nguồn.
#
# Biến môi trường: SQL_CONTAINER, MSSQL_SA_PASSWORD (bắt buộc), CSDL (mặc định Upm), TEP_VOLUME hoặc TEP_DIR (như sao-luu.sh).
# Thoát 0 và in DIEN_TAP_OK khi mọi số khớp.
set -euo pipefail
export MSYS_NO_PATHCONV=1
THU_MUC_SCRIPT="$(cd "$(dirname "$0")" && pwd)"

SQL_CONTAINER="${SQL_CONTAINER:-upm-sqlserver}"
CSDL="${CSDL:-Upm}"
: "${MSSQL_SA_PASSWORD:?Đặt MSSQL_SA_PASSWORD}"
export SQL_CONTAINER CSDL MSSQL_SA_PASSWORD

CSDL_TAM="UpmKhoiPhuc_$(date +%Y%m%d%H%M%S)"
BAN_TAM="$(mktemp -d)"
TEP_TAM="$(mktemp -d)"

sqlcmd() {
  docker exec "$SQL_CONTAINER" /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b -h -1 -W "$@"
}

don_dep() {
  # Chỉ xóa CSDL đúng mẫu tạm của script này.
  if [[ "$CSDL_TAM" =~ ^UpmKhoiPhuc_[0-9]{14}$ ]]; then
    sqlcmd -Q "IF DB_ID(N'$CSDL_TAM') IS NOT NULL BEGIN ALTER DATABASE [$CSDL_TAM] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$CSDL_TAM]; END" > /dev/null || true
  fi
  rm -rf "$BAN_TAM" "$TEP_TAM"
  echo "[dien-tap] đã xóa bản tạm: CSDL $CSDL_TAM, thư mục $BAN_TAM, $TEP_TAM"
}
trap don_dep EXIT

# 1. Sao lưu
DONG_CUOI="$(THU_MUC_RA="$BAN_TAM" "$THU_MUC_SCRIPT/sao-luu.sh" | tee /dev/stderr | tail -n 1)"
BAN="${DONG_CUOI#SAO_LUU_OK }"
[[ -f "$BAN/manifest.txt" ]] || { echo "Sao lưu không tạo manifest." >&2; exit 1; }

# 2. Khôi phục sang CSDL tạm + thư mục tạm
CSDL_DICH="$CSDL_TAM" TEP_DIR_DICH="$TEP_TAM" "$THU_MUC_SCRIPT/khoi-phuc.sh" "$BAN"

# 3. So sánh
BANG=(CoSo Khoa BoMon TaiKhoan SinhVien GiangVien BangDiem DotDATN SVTrongDot DeTai PhanCong XetDieuKien LichSuTrangThai
  PhienBanQuyen HoiDong ThanhVienHoiDong LichBaoVe PhieuDiem DiemDATN QuyetDinh DonTu TepDinhKem LichHocKy AuditLog)
dem() {
  local csdl="$1" sql="SET NOCOUNT ON;"
  for b in "${BANG[@]}"; do sql="$sql SELECT N'$b', COUNT_BIG(*) FROM [$csdl].dbo.[$b];"; done
  sqlcmd -s '|' -Q "$sql" | tr -d '\r' | grep '|'
}
NGUON_DEM="$(dem "$CSDL")"
TAM_DEM="$(dem "$CSDL_TAM")"
LECH=0
printf '%-20s %12s %12s\n' "Bảng" "$CSDL" "Khôi phục"
while IFS='|' read -r ten so; do
  so_tam="$(echo "$TAM_DEM" | awk -F'|' -v t="$ten" '$1==t{print $2}')"
  dau="  "; [[ "$so" != "$so_tam" ]] && { dau="≠ "; LECH=1; }
  printf '%s%-18s %12s %12s\n' "$dau" "$ten" "$so" "$so_tam"
done <<< "$NGUON_DEM"

SO_TEP_SAO_LUU="$(sed -n 's/^so_tep=//p' "$BAN/manifest.txt")"
SO_TEP_KHOI_PHUC="$(find "$TEP_TAM" -type f | wc -l | tr -d '[:space:]')"
printf '%-20s %12s %12s\n' "Tệp tải lên" "$SO_TEP_SAO_LUU" "$SO_TEP_KHOI_PHUC"
[[ "$SO_TEP_SAO_LUU" == "$SO_TEP_KHOI_PHUC" ]] || LECH=1

if [[ "$LECH" != "0" ]]; then echo "DIEN_TAP_LECH: số bản ghi hoặc số tệp không khớp." >&2; exit 1; fi
echo "DIEN_TAP_OK $CSDL → $CSDL_TAM: ${#BANG[@]} bảng và $SO_TEP_KHOI_PHUC tệp khớp"
