import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzDrawerModule } from 'ng-zorro-antd/drawer';
import { NzSwitchModule } from 'ng-zorro-antd/switch';
import { NzTabsModule } from 'ng-zorro-antd/tabs';
import { NzTagModule } from 'ng-zorro-antd/tag';

import { ActorKey, HUONG_DAN_ACTORS } from './huong-dan-du-lieu';
import { HuongDanService } from './huong-dan.service';

/**
 * Ngăn kéo Sổ tay hướng dẫn sử dụng toàn hệ thống theo từng Actor.
 * Mở bằng nút «Hướng dẫn» trên Header hoặc liên kết từ khung note trên từng màn hình.
 */
@Component({
  selector: 'app-huong-dan-drawer',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    NzAlertModule,
    NzButtonModule,
    NzDrawerModule,
    NzSwitchModule,
    NzTabsModule,
    NzTagModule,
  ],
  template: `
    <nz-drawer
      [nzVisible]="huongDan.drawerMo()"
      nzTitle="Hướng dẫn sử dụng hệ thống UPM"
      [nzWidth]="720"
      (nzOnClose)="huongDan.dongSoTay()"
    >
      <ng-container *nzDrawerContent>
        <div class="top-bar">
          <div class="toggle-box">
            <span>Hiện ghi chú hướng dẫn trực tiếp trên các trang:</span>
            <nz-switch
              [ngModel]="huongDan.hienHuongDan()"
              (ngModelChange)="huongDan.datHienHuongDan($event)"
            />
          </div>
          <span class="hint">Bạn cũng có thể thay đổi mục này trong «Tài khoản của tôi».</span>
        </div>

        <nz-tabs [nzSelectedIndex]="selectedIndex()" (nzSelectedIndexChange)="chonTab($event)">
          @for (a of actors; track a.key) {
            <nz-tab [nzTitle]="a.ten">
              <p class="mo-ta">{{ a.moTaNgan }}</p>

              <h4>Quy trình chuẩn theo vai trò {{ a.ten }}</h4>
              <ul class="quy-trinh">
                @for (b of a.loTrinhTongQuat; track $index) {
                  <li>{{ b }}</li>
                }
              </ul>

              <h4>Lối tắt các màn hình chính</h4>
              <div class="ds-man-hinh">
                @for (m of a.manHinh; track m.duongDan + m.nhan) {
                  <div class="man-hinh-item">
                    <div>
                      <strong>{{ m.nhan }}</strong>
                      <p class="phu">{{ m.ghiChu }}</p>
                    </div>
                    <button nz-button nzSize="small" type="button" (click)="diToi(m.duongDan)">
                      Mở trang
                    </button>
                  </div>
                }
              </div>

              @if (a.luuY.length > 0) {
                <nz-alert
                  nzType="info"
                  nzShowIcon
                  class="mt"
                  nzMessage="Lưu ý quan trọng"
                  [nzDescription]="a.luuY.join(' · ')"
                />
              }
            </nz-tab>
          }
        </nz-tabs>

        <div class="tips-ui mt">
          <strong>Mẹo thao tác giao diện:</strong>
          <ul>
            <li>
              <strong>Mã tự động tăng:</strong> Bỏ trống ô Mã đợt, Mã HĐ hoặc Số QĐ khi tạo mới để
              hệ thống tự sinh mã tăng dần (<code>DOT001</code>, <code>HD001</code>,
              <code>QD001</code>…).
            </li>
            <li>
              <strong>Kéo thay đổi kích thước:</strong> Rê chuột vào mép phải tiêu đề cột bảng, viền
              trái ngăn kéo, góc hộp thoại hoặc thanh điều hướng để kéo rộng/hẹp theo ý muốn (nhấn
              đúp vào đường phân cách để đặt lại mặc định).
            </li>
          </ul>
        </div>
      </ng-container>
    </nz-drawer>
  `,
  styles: `
    .top-bar {
      display: flex;
      flex-direction: column;
      gap: 4px;
      padding: 10px 12px;
      border-radius: 8px;
      background: #fafafa;
      border: 1px solid #f0f0f0;
      margin-bottom: 12px;
    }
    .toggle-box {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      font-weight: 500;
    }
    .hint,
    .phu {
      font-size: 12px;
      color: rgba(0, 0, 0, 0.55);
      margin: 2px 0 0;
    }
    .mo-ta {
      color: rgba(0, 0, 0, 0.75);
      margin-bottom: 12px;
    }
    .quy-trinh {
      list-style: none;
      padding-left: 0;
      margin: 0 0 12px;
      line-height: 1.6;
    }
    .quy-trinh li + li {
      margin-top: 4px;
    }
    .ds-man-hinh {
      display: grid;
      gap: 8px;
      margin-top: 8px;
    }
    .man-hinh-item {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      padding: 8px 12px;
      border: 1px solid #f0f0f0;
      border-radius: 8px;
    }
    .mt {
      margin-top: 14px;
      display: block;
    }
    .tips-ui {
      padding: 10px 12px;
      border-radius: 8px;
      background: #fff9f5;
      border: 1px solid #ffd8bf;
      font-size: 13px;
    }
    .tips-ui ul {
      margin: 6px 0 0;
      padding-left: 18px;
    }
  `,
})
export class HuongDanDrawerComponent {
  protected readonly huongDan = inject(HuongDanService);
  private readonly router = inject(Router);
  protected readonly actors = HUONG_DAN_ACTORS;

  protected readonly selectedIndex = computed(() => {
    const key = this.huongDan.actorDangXem();
    const idx = this.actors.findIndex((a) => a.key === key);
    return idx >= 0 ? idx : 0;
  });

  protected chonTab(idx: number): void {
    const a = this.actors[idx];
    if (a) {
      this.huongDan.actorDangXem.set(a.key as ActorKey);
    }
  }

  protected diToi(duongDan: string): void {
    this.huongDan.dongSoTay();
    void this.router.navigateByUrl(duongDan);
  }
}
