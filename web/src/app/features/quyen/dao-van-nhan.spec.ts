import { thongBaoVuotNguong, tyLeVuotNguong } from './dao-van-nhan';

describe('dao-van-nhan: vượt ngưỡng đạo văn (FE)', () => {
  it('chưa nhập tỉ lệ → không vượt', () => {
    expect(tyLeVuotNguong(null, 20)).toBe(false);
  });

  it('bằng ngưỡng không vượt; lớn hơn ngưỡng mới vượt (cùng quy tắc với server)', () => {
    expect(tyLeVuotNguong(20, 20)).toBe(false);
    expect(tyLeVuotNguong(20.01, 20)).toBe(true);
  });

  it('thông báo ghi rõ tỉ lệ và ngưỡng', () => {
    expect(thongBaoVuotNguong(35, 20)).toContain('35% vượt ngưỡng 20%');
  });
});
