import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { BaoCaoExcelService } from './bao-cao-excel.service';

describe('BaoCaoExcelService (14.3)', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
  });

  it('gọi đúng đường dẫn báo cáo xlsx theo đợt và loại, nhận blob và tên tệp mặc định', () => {
    const service = TestBed.inject(BaoCaoExcelService);
    const http = TestBed.inject(HttpTestingController);
    let tenFile = '';

    service.taiBaoCao(4, 'lich-bao-ve').subscribe((tep) => (tenFile = tep.tenFile));
    const req = http.expectOne('/api/v1/dot-datn/4/bao-cao/lich-bao-ve/xlsx');
    expect(req.request.method).toBe('GET');
    expect(req.request.responseType).toBe('blob');
    req.flush(new Blob(['PK']));

    expect(tenFile).toBe('bao-cao-lich-bao-ve-dot-4.xlsx');
    http.verify();
  });
});
