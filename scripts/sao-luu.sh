#!/usr/bin/env bash
# UPM · Sao lưu CSDL + tệp tải lên (v1.0.1). Xem docs/TRIEN-KHAI.md mục 4.
#
# Tạo thư mục <THU_MUC_RA>/<CSDL>_<yyyyMMdd-HHmmss>/ gồm:
#   <CSDL>.bak     BACKUP DATABASE … WITH COPY_ONLY, CHECKSUM (+ COMPRESSION nếu NEN=1) – đã RESTORE VERIFYONLY
#   tep.tar.gz     toàn bộ thư mục tệp tải lên (volume Docker hoặc thư mục trên máy)
#   manifest.txt   thời điểm, CSDL, số tệp, SHA-256 của hai tệp trên
#
# Biến môi trường:
#   SQL_CONTAINER      container SQL Server              (mặc định upm-sqlserver; compose prod: tên container của service sqlserver)
#   MSSQL_SA_PASSWORD  mật khẩu tài khoản sa              (bắt buộc)
#   CSDL               tên CSDL                           (mặc định Upm)
#   TEP_VOLUME         volume Docker chứa tệp (production: upm_upm-tep-prod hoặc <project>_upm-tep-prod)
#   TEP_DIR            HOẶC thư mục tệp trên máy (dev: src/Upm.Api/bin/Debug/net10.0/App_Data/tep)
#   THU_MUC_RA         nơi ghi bản sao lưu               (mặc định ./backup)
#   NEN                1 = nén (mặc định); 0 cho SQL Server Express (không hỗ trợ COMPRESSION)
# In ra dòng cuối: SAO_LUU_OK <thư mục bản sao lưu>. Thoát khác 0 nếu bất kỳ bước nào lỗi.
set -euo pipefail
export MSYS_NO_PATHCONV=1 # Git Bash trên Windows: không đổi đường dẫn /var/opt/... của container

# Đường dẫn trên máy cho docker (docker.exe trên Windows cần đường dẫn kiểu Windows; Linux giữ nguyên).
duong_may() { if command -v cygpath > /dev/null 2>&1; then cygpath -w "$1"; else echo "$1"; fi; }

SQL_CONTAINER="${SQL_CONTAINER:-upm-sqlserver}"
CSDL="${CSDL:-Upm}"
THU_MUC_RA="${THU_MUC_RA:-./backup}"
NEN="${NEN:-1}"
: "${MSSQL_SA_PASSWORD:?Đặt MSSQL_SA_PASSWORD (mật khẩu sa của SQL Server)}"
if [[ -z "${TEP_VOLUME:-}" && -z "${TEP_DIR:-}" ]]; then
  echo "Đặt TEP_VOLUME (volume Docker chứa tệp) hoặc TEP_DIR (thư mục tệp trên máy)." >&2
  exit 2
fi
if [[ ! "$CSDL" =~ ^[A-Za-z0-9_]+$ ]]; then echo "Tên CSDL không hợp lệ: $CSDL" >&2; exit 2; fi

sqlcmd() {
  docker exec "$SQL_CONTAINER" /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b -h -1 -W -Q "$1"
}

TG="$(date +%Y%m%d-%H%M%S)"
DICH="$THU_MUC_RA/${CSDL}_$TG"
mkdir -p "$DICH"
BAK_TRONG="/var/opt/mssql/backup/${CSDL}_$TG.bak"
TUY_CHON="COPY_ONLY, CHECKSUM, INIT"
[[ "$NEN" == "1" ]] && TUY_CHON="$TUY_CHON, COMPRESSION"

echo "[sao-luu] CSDL $CSDL → $DICH"
docker exec "$SQL_CONTAINER" mkdir -p /var/opt/mssql/backup
sqlcmd "BACKUP DATABASE [$CSDL] TO DISK = N'$BAK_TRONG' WITH $TUY_CHON;" > /dev/null
sqlcmd "RESTORE VERIFYONLY FROM DISK = N'$BAK_TRONG' WITH CHECKSUM;" > /dev/null
docker cp "$SQL_CONTAINER:$BAK_TRONG" "$(duong_may "$DICH")/$CSDL.bak" > /dev/null
docker exec "$SQL_CONTAINER" rm -f "$BAK_TRONG"

echo "[sao-luu] tệp tải lên"
if [[ -n "${TEP_VOLUME:-}" ]]; then
  docker run --rm -v "$TEP_VOLUME:/nguon:ro" -v "$(duong_may "$(cd "$DICH" && pwd)"):/dich" alpine:3.20 \
    sh -c 'tar czf /dich/tep.tar.gz -C /nguon . && find /nguon -type f | wc -l > /dich/so-tep.txt'
  SO_TEP="$(tr -d '[:space:]' < "$DICH/so-tep.txt")"
  rm -f "$DICH/so-tep.txt"
else
  [[ -d "$TEP_DIR" ]] || { echo "Không thấy thư mục tệp: $TEP_DIR" >&2; exit 2; }
  tar czf "$DICH/tep.tar.gz" -C "$TEP_DIR" .
  SO_TEP="$(find "$TEP_DIR" -type f | wc -l | tr -d '[:space:]')"
fi

{
  echo "thoi_diem=$TG"
  echo "csdl=$CSDL"
  echo "so_tep=$SO_TEP"
  echo "nguon_tep=${TEP_VOLUME:-$TEP_DIR}"
  (cd "$DICH" && sha256sum "$CSDL.bak" tep.tar.gz)
} > "$DICH/manifest.txt"

echo "[sao-luu] xong: $(du -sh "$DICH" | cut -f1), $SO_TEP tệp"
echo "SAO_LUU_OK $DICH"
