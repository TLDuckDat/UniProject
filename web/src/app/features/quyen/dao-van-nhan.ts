/** Luật hiển thị đạo văn ở FE (chỉ để cảnh báo sớm; server quyết định và chặn bảo vệ, D11). */

/** Vượt ngưỡng khi tỉ lệ trùng LỚN HƠN ngưỡng áp dụng (cùng quy tắc với server). Chưa nhập tỉ lệ → false. */
export function tyLeVuotNguong(tyLe: number | null, nguong: number): boolean {
  return tyLe !== null && tyLe > nguong;
}

export function thongBaoVuotNguong(tyLe: number, nguong: number): string {
  return `Tỉ lệ trùng ${tyLe}% vượt ngưỡng ${nguong}%. Không được bảo vệ cho đến khi hồ sơ liêm chính được xử lý.`;
}
