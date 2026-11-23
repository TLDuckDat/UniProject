#!/usr/bin/env bash
# UPM · Khôi phục CSDL + tệp tải lên từ một bản do scripts/sao-luu.sh tạo (v1.0.1). Xem docs/TRIEN-KHAI.md mục 4.
#
#   scripts/khoi-phuc.sh <thư mục bản sao lưu>
#
# Biến môi trường:
#   SQL_CONTAINER      container SQL Server               (mặc định upm-sqlserver)
#   MSSQL_SA_PASSWORD  mật khẩu sa                         (bắt buộc)
#   CSDL_DICH          tên CSDL khôi phục vào              (bắt buộc – nên khôi phục sang tên MỚI rồi đổi chuỗi kết nối)
#   TEP_VOLUME_DICH    volume Docker nhận tệp, HOẶC
#   TEP_DIR_DICH       thư mục trên máy nhận tệp           (một trong hai, bắt buộc)
#   GHI_DE             1 = cho phép ghi đè CSDL/thư mục đích đã có dữ liệu (mặc định 0: từ chối)
# Kiểm SHA-256 theo manifest trước khi khôi phục. In ra dòng cuối: KHOI_PHUC_OK <CSDL_DICH>.
set -euo pipefail
export MSYS_NO_PATHCONV=1

# Đường dẫn trên máy cho docker (docker.exe trên Windows cần đường dẫn kiểu Windows; Linux giữ nguyên).
duong_may() { if command -v cygpath > /dev/null 2>&1; then cygpath -w "$1"; else echo "$1"; fi; }

NGUON="${1:?Truyền thư mục bản sao lưu (có manifest.txt)}"
SQL_CONTAINER="${SQL_CONTAINER:-upm-sqlserver}"
: "${MSSQL_SA_PASSWORD:?Đặt MSSQL_SA_PASSWORD}"
: "${CSDL_DICH:?Đặt CSDL_DICH (tên CSDL khôi phục vào)}"
GHI_DE="${GHI_DE:-0}"
if [[ -z "${TEP_VOLUME_DICH:-}" && -z "${TEP_DIR_DICH:-}" ]]; then
  echo "Đặt TEP_VOLUME_DICH hoặc TEP_DIR_DICH (nơi nhận tệp tải lên)." >&2
  exit 2
fi
if [[ ! "$CSDL_DICH" =~ ^[A-Za-z0-9_]+$ ]]; then echo "Tên CSDL không hợp lệ: $CSDL_DICH" >&2; exit 2; fi
[[ -f "$NGUON/manifest.txt" ]] || { echo "Không thấy $NGUON/manifest.txt" >&2; exit 2; }

CSDL_NGUON="$(sed -n 's/^csdl=//p' "$NGUON/manifest.txt")"
echo "[khoi-phuc] kiểm SHA-256 theo manifest"
(cd "$NGUON" && grep -E '^[0-9a-f]{64} ' manifest.txt | sha256sum -c --quiet -)

sqlcmd() {
  docker exec "$SQL_CONTAINER" /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b -h -1 -W "$@"
}

DA_CO="$(sqlcmd -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM sys.databases WHERE name = N'$CSDL_DICH';" | tr -d '[:space:]')"
if [[ "$DA_CO" != "0" && "$GHI_DE" != "1" ]]; then
  echo "CSDL $CSDL_DICH đã tồn tại. Khôi phục sang tên mới, hoặc đặt GHI_DE=1 nếu chắc chắn ghi đè." >&2
  exit 3
fi

BAK_TRONG="/var/opt/mssql/backup/khoi-phuc_${CSDL_DICH}_$$.bak"
docker exec "$SQL_CONTAINER" mkdir -p /var/opt/mssql/backup
docker cp "$(duong_may "$NGUON")/$CSDL_NGUON.bak" "$SQL_CONTAINER:$BAK_TRONG" > /dev/null
trap 'docker exec "$SQL_CONTAINER" rm -f "$BAK_TRONG" >/dev/null 2>&1 || true' EXIT

# Tên logic của tệp dữ liệu (D) và nhật ký (L) trong bản sao lưu → đổi sang tệp vật lý theo tên CSDL đích.
DS_TEP="$(sqlcmd -s '|' -Q "SET NOCOUNT ON; RESTORE FILELISTONLY FROM DISK = N'$BAK_TRONG';")"
TEN_D="$(echo "$DS_TEP" | awk -F'|' '$3=="D"{print $1; exit}')"
TEN_L="$(echo "$DS_TEP" | awk -F'|' '$3=="L"{print $1; exit}')"
[[ -n "$TEN_D" && -n "$TEN_L" ]] || { echo "Không đọc được danh sách tệp của bản sao lưu." >&2; exit 4; }

echo "[khoi-phuc] CSDL $CSDL_NGUON → $CSDL_DICH"
THAY=""
[[ "$DA_CO" != "0" ]] && THAY=", REPLACE" && sqlcmd -Q "ALTER DATABASE [$CSDL_DICH] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;" > /dev/null
sqlcmd -Q "RESTORE DATABASE [$CSDL_DICH] FROM DISK = N'$BAK_TRONG' WITH CHECKSUM, RECOVERY$THAY,
  MOVE N'$TEN_D' TO N'/var/opt/mssql/data/$CSDL_DICH.mdf',
  MOVE N'$TEN_L' TO N'/var/opt/mssql/data/${CSDL_DICH}_log.ldf';" > /dev/null
sqlcmd -Q "ALTER DATABASE [$CSDL_DICH] SET MULTI_USER;" > /dev/null

echo "[khoi-phuc] tệp tải lên"
if [[ -n "${TEP_VOLUME_DICH:-}" ]]; then
  docker run --rm -v "$TEP_VOLUME_DICH:/dich" -v "$(duong_may "$(cd "$NGUON" && pwd)"):/nguon:ro" alpine:3.20 sh -c \
    "if [ \"\$(ls -A /dich)\" ] && [ '$GHI_DE' != '1' ]; then echo 'Volume đích đã có tệp; đặt GHI_DE=1 để ghi đè.' >&2; exit 3; fi; tar xzf /nguon/tep.tar.gz -C /dich"
else
  mkdir -p "$TEP_DIR_DICH"
  if [[ -n "$(ls -A "$TEP_DIR_DICH")" && "$GHI_DE" != "1" ]]; then
    echo "Thư mục đích $TEP_DIR_DICH đã có tệp; đặt GHI_DE=1 để ghi đè." >&2
    exit 3
  fi
  tar xzf "$NGUON/tep.tar.gz" -C "$TEP_DIR_DICH"
fi

echo "KHOI_PHUC_OK $CSDL_DICH"
