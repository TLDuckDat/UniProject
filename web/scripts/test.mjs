// Chạy Angular unit test với ổ đĩa chuẩn hóa thành chữ HOA (C:\...).
// Lý do (xem docs/PROGRESS.md, "Vitest failed to find the runner"): khi cwd có ổ đĩa viết thường (c:\...)
// nhưng đường dẫn module nạp qua chữ HOA (C:/...), Vitest nạp hai bản module 'vitest' và báo
// "failed to find the runner" trong setup angular:test-bed-init. Chuẩn hóa cwd, PWD và INIT_CWD để tránh.
import { spawnSync } from 'node:child_process';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const chuanO = (p) => (/^[a-zA-Z]:/.test(p) ? p[0].toUpperCase() + p.slice(1) : p);
const webDir = chuanO(path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'));

process.chdir(webDir);
const env = { ...process.env, PWD: webDir.replace(/\\/g, '/'), INIT_CWD: webDir };
const ngBin = path.join(webDir, 'node_modules', '@angular', 'cli', 'bin', 'ng.js');
const ket = spawnSync(
  process.execPath,
  [ngBin, 'test', '--watch=false', ...process.argv.slice(2)],
  {
    cwd: webDir,
    env,
    stdio: 'inherit',
  },
);
process.exit(ket.status ?? 1);
