import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { NzAlertModule } from 'ng-zorro-antd/alert';

import type { XetGiaoBoQuaItem } from '../../api/models/xet-giao-bo-qua-item';
import type { XetGiaoLoiItem } from '../../api/models/xet-giao-loi-item';

/**
 * Kết quả lượt xét giao cho PĐT: hồ sơ không được xét, luôn kèm lý do (nguyên tắc «lô không bỏ qua im lặng»).
 * «Lỗi» cần bổ sung dữ liệu rồi chạy lại; «Bỏ qua» là có chủ đích (ví dụ đã có kết quả, chờ đề tài và QĐ).
 */
@Component({
  selector: 'app-ho-so-khong-xet',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [NzAlertModule],
  template: `
    @if (loi().length > 0) {
      <nz-alert
        class="khoi"
        nzType="warning"
        nzShowIcon
        nzMessage="Hồ sơ chưa xét được – bổ sung dữ liệu rồi chạy lại (chỉ xét hồ sơ còn thiếu)"
        [nzDescription]="dsLoi"
      />
      <ng-template #dsLoi>
        <ul class="ds-loi">
          @for (e of loi(); track e.svTrongDotId) {
            <li>{{ e.maSV }}: {{ e.message }}</li>
          }
        </ul>
      </ng-template>
    }
    @if (boQua().length > 0) {
      <nz-alert
        class="khoi"
        nzType="info"
        nzShowIcon
        [nzMessage]="'Hồ sơ không xét trong lượt này (' + boQua().length + '), kèm lý do'"
        [nzDescription]="dsBoQua"
      />
      <ng-template #dsBoQua>
        <ul class="ds-bo-qua">
          @for (b of boQua(); track b.svTrongDotId) {
            <li>{{ b.maSV }}: {{ b.lyDo }}</li>
          }
        </ul>
      </ng-template>
    }
  `,
  styles: `
    .khoi {
      display: block;
      margin-top: 8px;
    }
  `,
})
export class HoSoKhongXetComponent {
  readonly loi = input<readonly XetGiaoLoiItem[]>([]);
  readonly boQua = input<readonly XetGiaoBoQuaItem[]>([]);
}
