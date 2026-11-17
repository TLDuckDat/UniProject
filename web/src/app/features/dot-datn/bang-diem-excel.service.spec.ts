import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { BangDiemExcelService, tenFileTuHeader } from './bang-diem-excel.service';

describe('tenFileTuHeader', () => {
  it('đọc tên tệp dạng filename thường', () => {
    expect(tenFileTuHeader('attachment; filename=bang-diem-DT1.xlsx')).toBe('bang-diem-DT1.xlsx');
  });

  it('đọc tên tệp dạng filename* UTF-8 (giải mã ký tự)', () => {
    expect(tenFileTuHeader("attachment; filename*=UTF-8''bang%20diem.xlsx")).toBe('bang diem.xlsx');
  });

  it('không có header thì trả null', () => {
    expect(tenFileTuHeader(null)).toBeNull();
    expect(tenFileTuHeader('attachment')).toBeNull();
  });
});

describe('BangDiemExcelService', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
  });

  it('gọi đúng đường dẫn xlsx dạng blob và lấy tên tệp từ header', () => {
    const service = TestBed.inject(BangDiemExcelService);
    const http = TestBed.inject(HttpTestingController);
    let ketQua: { tenFile: string; size: number } | undefined;

    service
      .taiBangDiemDot(7)
      .subscribe((tep) => (ketQua = { tenFile: tep.tenFile, size: tep.blob.size }));

    const req = http.expectOne('/api/v1/dot-datn/7/bang-diem/xlsx');
    expect(req.request.method).toBe('GET');
    expect(req.request.responseType).toBe('blob');
    req.flush(new Blob(['PK']), {
      headers: { 'content-disposition': 'attachment; filename=bang-diem-DT1.xlsx' },
    });

    expect(ketQua).toEqual({ tenFile: 'bang-diem-DT1.xlsx', size: 2 });
    http.verify();
  });

  it('thiếu header tên tệp thì dùng tên mặc định theo đợt', () => {
    const service = TestBed.inject(BangDiemExcelService);
    const http = TestBed.inject(HttpTestingController);
    let tenFile = '';

    service.taiBangDiemDot(9).subscribe((tep) => (tenFile = tep.tenFile));
    http.expectOne('/api/v1/dot-datn/9/bang-diem/xlsx').flush(new Blob(['PK']));

    expect(tenFile).toBe('bang-diem-dot-9.xlsx');
    http.verify();
  });
});
