import { execFileSync } from 'node:child_process';

/**
 * CSDL riêng cho mỗi lần chạy E2E: tên duy nhất `UpmE2E_<yyyyMMddHHmmss>_<pid>`, API tạo bảng bằng migration và seed
 * bộ demo (Seed:Demo), xóa khi tiến trình Playwright kết thúc – kể cả khi test lỗi hoặc bị dừng (Ctrl+C).
 * Lệnh SQL chạy qua `docker exec <container> sqlcmd` (SQL Server dev của docker-compose.yml), không thêm gói npm.
 */
export const TIEN_TO = 'UpmE2E_';

const CONTAINER = process.env['UPM_E2E_SQL_CONTAINER'] ?? 'upm-sqlserver';
const MAT_KHAU_SA = process.env['UPM_E2E_SQL_PASSWORD'] ?? 'Upm@Dev12345';
const MAY_CHU = process.env['UPM_E2E_SQL_SERVER'] ?? 'localhost,1433';

/** CSDL bỏ sót (tiến trình bị giết cứng) quá số giờ này thì lần chạy sau dọn. */
const GIO_DON_CSDL_CU = 6;

export function taoTenCsdl(now = new Date()): string {
  const p = (n: number) => String(n).padStart(2, '0');
  const tg = `${now.getFullYear()}${p(now.getMonth() + 1)}${p(now.getDate())}${p(now.getHours())}${p(now.getMinutes())}${p(now.getSeconds())}`;
  return `${TIEN_TO}${tg}_${process.pid}`;
}

export function chuoiKetNoi(tenCsdl: string): string {
  return `Server=${MAY_CHU};Database=${tenCsdl};User Id=sa;Password=${MAT_KHAU_SA};TrustServerCertificate=True;MultipleActiveResultSets=False`;
}

function sqlcmd(sql: string): string {
  return execFileSync(
    'docker',
    [
      'exec',
      CONTAINER,
      '/opt/mssql-tools18/bin/sqlcmd',
      '-S',
      'localhost',
      '-U',
      'sa',
      '-P',
      MAT_KHAU_SA,
      '-C',
      '-b',
      '-h',
      '-1',
      '-W',
      '-Q',
      sql,
    ],
    { encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] },
  );
}

/** Chỉ nhận tên đúng mẫu do E2E tạo – không bao giờ xóa CSDL khác. */
function laTenE2E(ten: string): boolean {
  return /^UpmE2E_\d{14}_\d+$/.test(ten);
}

export function xoaCsdl(ten: string): void {
  if (!laTenE2E(ten)) throw new Error(`Từ chối xóa CSDL không phải của E2E: ${ten}`);
  sqlcmd(
    `IF DB_ID(N'${ten}') IS NOT NULL BEGIN ALTER DATABASE [${ten}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [${ten}]; END`,
  );
}

/** Dọn CSDL E2E bỏ sót cũ hơn GIO_DON_CSDL_CU giờ (trừ CSDL của lần chạy hiện tại). */
export function donCsdlCu(tenHienTai: string, now = new Date()): string[] {
  const ds = sqlcmd(`SET NOCOUNT ON; SELECT name FROM sys.databases WHERE name LIKE N'UpmE2E[_]%';`)
    .split(/\r?\n/)
    .map((x) => x.trim())
    .filter((x) => laTenE2E(x) && x !== tenHienTai);
  const daXoa: string[] = [];
  for (const ten of ds) {
    const m = /^UpmE2E_(\d{4})(\d{2})(\d{2})(\d{2})(\d{2})(\d{2})_/.exec(ten);
    if (!m) continue;
    const luc = new Date(+m[1], +m[2] - 1, +m[3], +m[4], +m[5], +m[6]);
    if (now.getTime() - luc.getTime() > GIO_DON_CSDL_CU * 3_600_000) {
      xoaCsdl(ten);
      daXoa.push(ten);
    }
  }
  return daXoa;
}
