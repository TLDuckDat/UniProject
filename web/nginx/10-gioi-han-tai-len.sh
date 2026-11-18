#!/bin/sh
# UPM · giới hạn tải tệp cho nginx (Phần 15.4).
# Đọc Files__GioiHanToiDaMB (cùng tham số với API; mặc định 100, khớp appsettings.json) rồi sinh include:
#   client_max_body_size = trần × 1,1, làm tròn lên MB (khớp GioiHanTaiLen.TranMB của API);
#   trang 413 JSON tiếng Việt có mã UPM_TEP_VUOT_TRAN_GIOI_HAN thay cho trang HTML mặc định của nginx.
# Chạy trước 20-envsubst (template). Sai giá trị thì container không khởi động.
set -eu

MB="${Files__GioiHanToiDaMB:-100}"
case "$MB" in
  ''|*[!0-9]*)
    echo "Files__GioiHanToiDaMB phải là số nguyên MB (đang: '$MB')." >&2
    exit 1
    ;;
esac
if [ "$MB" -lt 1 ] || [ "$MB" -gt 1024 ]; then
  echo "Files__GioiHanToiDaMB phải trong khoảng 1–1024 (đang: $MB)." >&2
  exit 1
fi

TRAN=$(( (MB * 11 + 9) / 10 ))

mkdir -p /etc/nginx/upm
cat > /etc/nginx/upm/gioi-han-tai-len.inc <<EOF
client_max_body_size ${TRAN}m;
charset utf-8;
error_page 413 = @upm_tep_vuot_tran;
location @upm_tep_vuot_tran {
  default_type application/problem+json;
  return 413 '{"type":"about:blank","title":"Tệp quá lớn","status":413,"code":"UPM_TEP_VUOT_TRAN_GIOI_HAN","detail":"Tệp vượt giới hạn tải lên ${TRAN} MB của hệ thống. Hãy nén tệp hoặc tách nhỏ rồi tải lại."}';
}
EOF

echo "UPM: giới hạn tải tệp nginx = ${TRAN} MB (trần ${MB} MB)."
